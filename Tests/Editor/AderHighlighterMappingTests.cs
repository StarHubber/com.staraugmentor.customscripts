using System;
using System.Reflection;
using AderHighlightingSystem.Unity;
using NUnit.Framework;
using StarCooperation;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace StarCooperation.Tests
{
    public class AderHighlighterMappingTests
    {
        private const string Id1 = "11111111-1111-1111-1111-111111111111_AA";
        private const string Id2 = "22222222-2222-2222-2222-222222222222_AA";
        private const string Header = "Ader ID;Pfad ID;Name Komponente VON;Von Komponente;Von Stecker;Von PIN;Trennstelle;Trennstelle Pin;Zu Stecker;ZU PIN;Zu Komponente;Name Komponente ZU;Signal;Querschnitt;Farbe;Terminal\n";
        private GameObject root;
        private Material material;
        private TextAsset csv;
        private AderHighlightingManager manager;
        private ModelHighlighter first;
        private ModelHighlighter second;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("AderHighlighterMappingTests");
            manager = root.AddComponent<AderHighlightingManager>();
            material = new Material(Shader.Find("Standard"));
            first = CreateHighlighter("First");
            second = CreateHighlighter("Second");
            csv = new TextAsset(Header +
                Id1 + ";AA;Alpha;A1;A1.X1;1;;;A2.X1;2;A2;Beta;Signal1;0,5;VT;\n" +
                Id2 + ";AA;Alpha;A1;A1.X1;3;;;A2.X1;4;A2;Beta;Signal2;;BNWH;\n");
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(material);
            UnityEngine.Object.DestroyImmediate(csv);
        }

        [Test]
        public void SelectionSwitchesOneHighlighterAndDeselectRestoresIt()
        {
            Configure((Id1, first), (Id2, second));
            manager.LoadAeraData();
            manager.SelectAder(Id1);
            Assert.IsTrue(first.isHighlighted);
            Assert.IsFalse(second.isHighlighted);
            manager.SelectAder(Id2);
            Assert.IsFalse(first.isHighlighted);
            Assert.IsTrue(second.isHighlighted);
            manager.DeselectAeder();
            Assert.IsFalse(second.isHighlighted);
        }

        [Test]
        public void ExistingExternalHighlightIsNotTakenOver()
        {
            Configure((Id1, first));
            manager.LoadAeraData();
            first.Highlight(true);
            LogAssert.Expect(LogType.Warning, $"[AderHighlighting] Highlighter für '{Id1}' ist bereits anderweitig aktiviert und wird nicht übernommen.");
            manager.SelectAder(Id1);
            manager.DeselectAeder();
            Assert.IsTrue(first.isHighlighted);
            first.Highlight(false);
        }

        [Test]
        public void DuplicateIdsAreRejectedInsteadOfChoosingOne()
        {
            Configure((Id1, first), (Id1, second));
            LogAssert.Expect(LogType.Error, $"[AderHighlighting] Ader-ID '{Id1}' ist mehrfach zugeordnet; alle Zuordnungen dieser ID werden ignoriert.");
            manager.LoadAeraData();
            LogAssert.Expect(LogType.Warning, $"[AderHighlighting] Kein Highlighter für Ader '{Id1}' zugeordnet.");
            manager.SelectAder(Id1);
            Assert.IsFalse(first.isHighlighted);
            Assert.IsFalse(second.isHighlighted);
        }

        [Test]
        public void DisablingManagerReleasesOwnedHighlighter()
        {
            Configure((Id1, first));
            manager.LoadAeraData();
            manager.SelectAder(Id1);
            manager.enabled = false;
            Assert.IsFalse(first.isHighlighted);
        }

        [Test]
        public void UnknownIdIsReportedAndNotAssigned()
        {
            const string unknown = "33333333-3333-3333-3333-333333333333_AA";
            Configure((unknown, first));
            LogAssert.Expect(LogType.Error, $"[AderHighlighting] Zugeordnete Ader-ID '{unknown}' existiert nicht in der CSV.");
            manager.LoadAeraData();
            LogAssert.Expect(LogType.Warning, $"[AderHighlighting] Kein Highlighter für Ader '{Id1}' zugeordnet.");
            manager.SelectAder(Id1);
            Assert.IsFalse(first.isHighlighted);
        }

        [Test]
        public void UninitializedHighlighterIsNotActivated()
        {
            typeof(ModelHighlighter).GetField("<IsInitialized>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(first, false);
            Configure((Id1, first));
            manager.LoadAeraData();
            LogAssert.Expect(LogType.Warning, $"[AderHighlighting] Highlighter für '{Id1}' ist nicht aktiv oder noch nicht initialisiert.");
            manager.SelectAder(Id1);
            Assert.IsFalse(first.isHighlighted);
        }

        [Test]
        public void OverviewShowsAllPathsAndMultiSelectionOnlyShowsTheSelectedRow()
        {
            var container = new GameObject("Pfade");
            container.transform.SetParent(root.transform);
            var a = new GameObject("AA");
            var b = new GameObject("AB");
            a.transform.SetParent(container.transform);
            b.transform.SetParent(container.transform);
            container.SetActive(false);
            first.modelParts = new System.Collections.Generic.List<GameObject> { a };
            second.modelParts = new System.Collections.Generic.List<GameObject> { b };
            Configure((Id1, first), (Id2, second));
            var serialized = new SerializedObject(manager);
            serialized.FindProperty("pfadeContainer").objectReferenceValue = container.transform;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            manager.LoadAeraData();

            manager.SetDiagramMode(true, false);
            Assert.IsTrue(a.activeInHierarchy && b.activeInHierarchy);
            manager.SetDiagramMode(true, true);
            Assert.IsFalse(container.activeSelf);
            manager.SelectAder(Id1);
            Assert.IsTrue(a.activeInHierarchy);
            Assert.IsFalse(b.activeInHierarchy);
            manager.DeselectAeder();
            Assert.IsFalse(container.activeSelf);
            manager.SetDiagramMode(true, false);
            Assert.IsTrue(a.activeInHierarchy && b.activeInHierarchy);
            manager.SetDiagramMode(false, false);
            Assert.IsFalse(container.activeSelf);
        }

        [Test]
        public void SelectionIsolatesPathsAndRestoresOriginalStatesOnSwitchAndDisable()
        {
            var container = new GameObject("Pfade");
            container.transform.SetParent(root.transform);
            var group = new GameObject("Gruppe");
            group.transform.SetParent(container.transform);
            var a = new GameObject("AA");
            a.transform.SetParent(group.transform);
            var hiddenChild = new GameObject("InitiallyHidden");
            hiddenChild.transform.SetParent(a.transform);
            hiddenChild.SetActive(false);
            var b = new GameObject("AB");
            b.transform.SetParent(group.transform);
            b.SetActive(false);
            var outside = new GameObject("OtherModel");
            outside.transform.SetParent(root.transform);
            first.modelParts = new System.Collections.Generic.List<GameObject> { a };
            second.modelParts = new System.Collections.Generic.List<GameObject> { b };
            Configure((Id1, first), (Id2, second));
            var serialized = new SerializedObject(manager);
            serialized.FindProperty("pfadeContainer").objectReferenceValue = container.transform;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            manager.LoadAeraData();

            manager.SelectAder(Id1);
            Assert.IsTrue(a.activeInHierarchy);
            Assert.IsTrue(hiddenChild.activeSelf);
            Assert.IsFalse(b.activeSelf);
            Assert.IsTrue(outside.activeSelf);
            manager.SelectAder(Id2);
            Assert.IsFalse(a.activeSelf);
            Assert.IsTrue(b.activeInHierarchy);
            Assert.IsFalse(hiddenChild.activeSelf);
            manager.enabled = false;
            Assert.IsTrue(a.activeSelf);
            Assert.IsFalse(b.activeSelf);
            Assert.IsFalse(hiddenChild.activeSelf);
            Assert.IsTrue(outside.activeSelf);
        }

        [Test]
        public void PartsOutsideContainerWarnAndDoNotIsolate()
        {
            var container = new GameObject("Pfade");
            container.transform.SetParent(root.transform);
            var other = new GameObject("AA");
            other.transform.SetParent(container.transform);
            Configure((Id1, first));
            var serialized = new SerializedObject(manager);
            serialized.FindProperty("pfadeContainer").objectReferenceValue = container.transform;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            manager.LoadAeraData();
            LogAssert.Expect(LogType.Warning, "[AderHighlighting] Model Parts müssen innerhalb des Pfade-Containers liegen; Pfade werden nicht isoliert.");
            manager.SelectAder(Id1);
            Assert.IsTrue(other.activeSelf);
            Assert.IsTrue(first.isHighlighted);
            manager.DeselectAeder();
        }

        private ModelHighlighter CreateHighlighter(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform);
            var highlighter = go.AddComponent<ModelHighlighter>();
            highlighter.modelParts = new System.Collections.Generic.List<GameObject> { go };
            highlighter.highlightMat = material;
            typeof(ModelHighlighter).GetField("<IsInitialized>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(highlighter, true);
            return highlighter;
        }

        private void Configure(params (string id, ModelHighlighter highlighter)[] mappings)
        {
            var serialized = new SerializedObject(manager);
            serialized.FindProperty("csvDatei").objectReferenceValue = csv;
            var entries = serialized.FindProperty("highlighterZuordnungen");
            entries.arraySize = mappings.Length;
            for (int i = 0; i < mappings.Length; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("aderId").stringValue = mappings[i].id;
                entry.FindPropertyRelative("highlighter").objectReferenceValue = mappings[i].highlighter;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
