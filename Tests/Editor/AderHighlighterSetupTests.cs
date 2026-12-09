using AderHighlightingSystem.Unity;
using NUnit.Framework;
using StarCooperation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace StarCooperation.Tests
{
    public class AderHighlighterSetupTests
    {
        private const string Id1 = "11111111-1111-1111-1111-111111111111_AA";
        private const string Id2 = "22222222-2222-2222-2222-222222222222_AA";
        private const string Id3 = "33333333-3333-3333-3333-333333333333_AA";
        private const string Id4 = "44444444-4444-4444-4444-444444444444_AA";
        private const string Id5 = "55555555-5555-5555-5555-555555555555_AA";
        private const string Folder = "Assets/_STAR/Materials/Highlight/HighlighterAderColors";
        private const string Header = "Ader ID;Pfad ID;Name Komponente VON;Von Komponente;Von Stecker;Von PIN;Trennstelle;Trennstelle Pin;Zu Stecker;ZU PIN;Zu Komponente;Name Komponente ZU;Signal;Querschnitt;Farbe;Terminal\n";
        private Scene scene;
        private GameObject parent;
        private GameObject pathGeometry;
        private GameObject secondGeometry;
        private TextAsset csv;
        private Object previousSelection;

        [SetUp]
        public void SetUp()
        {
            previousSelection = Selection.activeObject;
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            parent = new GameObject("Highlighters_Komponenten");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(parent, scene);
            var managerObject = new GameObject("Manager");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(managerObject, scene);
            var model = new GameObject("[Model]");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(model, scene);
            var models = new GameObject("Models");
            models.transform.SetParent(model.transform);
            var paths = new GameObject("Pfade");
            paths.transform.SetParent(models.transform);
            pathGeometry = new GameObject("AA");
            pathGeometry.transform.SetParent(paths.transform);
            pathGeometry.AddComponent<MeshRenderer>();
            var nestedSamePath = new GameObject("AA");
            nestedSamePath.transform.SetParent(pathGeometry.transform);
            nestedSamePath.AddComponent<MeshRenderer>();
            secondGeometry = new GameObject("aa");
            secondGeometry.transform.SetParent(paths.transform);
            secondGeometry.AddComponent<MeshRenderer>();
            secondGeometry.SetActive(false);
            var unrelated = new GameObject("AA");
            unrelated.transform.SetParent(model.transform);
            unrelated.AddComponent<MeshRenderer>();
            var manager = managerObject.AddComponent<AderHighlightingManager>();
            csv = new TextAsset(Header + Row(Id1, " vt ") + Row(Id2, "") +
                Row(Id3, "UNKNOWN") + Row(Id4, "BNWH") + Row(Id5, "../VT"));
            var serialized = new SerializedObject(manager);
            serialized.FindProperty("csvDatei").objectReferenceValue = csv;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Selection.activeGameObject = parent;
        }

        [TearDown]
        public void TearDown()
        {
            Selection.activeObject = previousSelection;
            EditorSceneManager.CloseScene(scene, true);
            Object.DestroyImmediate(csv);
        }

        [Test]
        public void SetupAssignsMaterialsWithoutOverwritingAndCanBeRepeatedAndUndone()
        {
            var vt = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Aderfarbe_VT.mat");
            var existingMaterial = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Aderfarbe_RD.mat");
            Assert.IsNotNull(vt);
            Assert.IsNotNull(existingMaterial);
            var existing = new GameObject("Highlighter_" + Id1).AddComponent<ModelHighlighter>();
            existing.transform.SetParent(parent.transform);
            var manual = new GameObject("Manual");
            manual.transform.SetParent(existing.transform);
            existing.modelParts = new System.Collections.Generic.List<GameObject> { manual, pathGeometry };
            var conflict = new GameObject("Highlighter_" + Id4).AddComponent<ModelHighlighter>();
            conflict.transform.SetParent(parent.transform);
            conflict.highlightMat = existingMaterial;

            ExpectWarnings();
            Assert.IsTrue(EditorApplication.ExecuteMenuItem("Tools/STAR/Ader-Highlighter erzeugen"));
            var manager = scene.GetRootGameObjects();
            var managerObject = System.Array.Find(manager, item => item.name == "Manager");
            var managerSerialized = new SerializedObject(managerObject.GetComponent<AderHighlightingManager>());
            Assert.AreSame(pathGeometry.transform.parent, managerSerialized.FindProperty("pfadeContainer").objectReferenceValue);
            Assert.AreSame(vt, existing.highlightMat);
            Assert.AreSame(existingMaterial, conflict.highlightMat);
            Assert.IsNull(parent.transform.Find("Highlighter_" + Id2).GetComponent<ModelHighlighter>().highlightMat);
            Assert.IsNull(parent.transform.Find("Highlighter_" + Id3).GetComponent<ModelHighlighter>().highlightMat);
            Assert.IsNull(parent.transform.Find("Highlighter_" + Id5).GetComponent<ModelHighlighter>().highlightMat);
            Assert.AreEqual(5, parent.transform.childCount);
            Assert.AreEqual(3, existing.modelParts.Count);
            CollectionAssert.AreEquivalent(new[] { manual, pathGeometry, secondGeometry }, existing.modelParts);
            var other = parent.transform.Find("Highlighter_" + Id2).GetComponent<ModelHighlighter>();
            CollectionAssert.AreEquivalent(new[] { pathGeometry, secondGeometry }, other.modelParts);

            Undo.FlushUndoRecordObjects();
            Undo.PerformUndo();
            Assert.IsNull(existing.highlightMat);
            Assert.AreSame(existingMaterial, conflict.highlightMat);
            Assert.AreEqual(2, parent.transform.childCount);
            CollectionAssert.AreEqual(new[] { manual, pathGeometry }, existing.modelParts);
            managerSerialized.Update();
            Assert.IsNull(managerSerialized.FindProperty("pfadeContainer").objectReferenceValue);

            ExpectWarnings();
            Assert.IsTrue(EditorApplication.ExecuteMenuItem("Tools/STAR/Ader-Highlighter erzeugen"));
            ExpectWarnings();
            Assert.IsTrue(EditorApplication.ExecuteMenuItem("Tools/STAR/Ader-Highlighter erzeugen"));
            Assert.AreSame(vt, existing.highlightMat);
            Assert.AreSame(existingMaterial, conflict.highlightMat);
            Assert.AreEqual(5, parent.transform.childCount);
            CollectionAssert.AreEquivalent(new[] { manual, pathGeometry, secondGeometry }, existing.modelParts);
        }

        [Test]
        public void MissingGeometryIsReportedAndExistingPartsArePreserved()
        {
            Object.DestroyImmediate(pathGeometry);
            Object.DestroyImmediate(secondGeometry);
            var existing = new GameObject("Highlighter_" + Id1).AddComponent<ModelHighlighter>();
            existing.transform.SetParent(parent.transform);
            var manual = new GameObject("Manual");
            manual.transform.SetParent(existing.transform);
            existing.modelParts = new System.Collections.Generic.List<GameObject> { manual };

            LogAssert.Expect(LogType.Warning, "[AderHighlighterSetup] Keine Geometrie mit MeshRenderer für Pfad 'AA' unter [Model] > Models > Pfade gefunden.");
            ExpectWarningsWithoutConflict();
            Assert.IsTrue(EditorApplication.ExecuteMenuItem("Tools/STAR/Ader-Highlighter erzeugen"));
            CollectionAssert.AreEqual(new[] { manual }, existing.modelParts);
        }

        [Test]
        public void MultiplePathContainersAbortWithoutChanges()
        {
            var duplicate = new GameObject("[Model]");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(duplicate, scene);
            var models = new GameObject("Models");
            models.transform.SetParent(duplicate.transform);
            var paths = new GameObject("Pfade");
            paths.transform.SetParent(models.transform);
            LogAssert.Expect(LogType.Error, "[AderHighlighterSetup] Mehrere Container [Model] > Models > Pfade gefunden; bitte die Hierarchie eindeutig machen. Keine Änderungen durchgeführt.");
            Assert.IsTrue(EditorApplication.ExecuteMenuItem("Tools/STAR/Ader-Highlighter erzeugen"));
            Assert.AreEqual(0, parent.transform.childCount);
        }

        [Test]
        public void MissingPathContainerWarnsAndStillCreatesHighlighters()
        {
            Object.DestroyImmediate(pathGeometry.transform.parent.gameObject);
            LogAssert.Expect(LogType.Warning, "[AderHighlighterSetup] Container [Model] > Models > Pfade nicht gefunden; Geometriezuordnungen bleiben unverändert.");
            ExpectWarningsWithoutConflict();
            Assert.IsTrue(EditorApplication.ExecuteMenuItem("Tools/STAR/Ader-Highlighter erzeugen"));
            Assert.AreEqual(5, parent.transform.childCount);
            Assert.IsEmpty(parent.transform.Find("Highlighter_" + Id1).GetComponent<ModelHighlighter>().modelParts);
        }

        private static string Row(string id, string color)
        {
            return id + ";AA;Alpha;A1;A1.X1;1;;;A2.X1;2;A2;Beta;Signal;0,5;" + color + ";\n";
        }

        private static void ExpectWarnings()
        {
            LogAssert.Expect(LogType.Warning, $"[AderHighlighterSetup] Für Ader '{Id2}' ist keine Farbe in der CSV angegeben; das Material bleibt unverändert.");
            LogAssert.Expect(LogType.Warning, $"[AderHighlighterSetup] Kein Material für Farbcode 'UNKNOWN' der Ader '{Id3}' unter '{Folder}/Aderfarbe_UNKNOWN.mat' gefunden; das Material bleibt unverändert.");
            LogAssert.Expect(LogType.Warning, $"[AderHighlighterSetup] Ader '{Id4}' hat bereits ein anderes Highlight-Material; es wird nicht überschrieben.");
            LogAssert.Expect(LogType.Warning, $"[AderHighlighterSetup] Ungültiger Farbcode '../VT' für Ader '{Id5}'; das Material bleibt unverändert.");
        }

        private static void ExpectWarningsWithoutConflict()
        {
            LogAssert.Expect(LogType.Warning, $"[AderHighlighterSetup] Für Ader '{Id2}' ist keine Farbe in der CSV angegeben; das Material bleibt unverändert.");
            LogAssert.Expect(LogType.Warning, $"[AderHighlighterSetup] Kein Material für Farbcode 'UNKNOWN' der Ader '{Id3}' unter '{Folder}/Aderfarbe_UNKNOWN.mat' gefunden; das Material bleibt unverändert.");
            LogAssert.Expect(LogType.Warning, $"[AderHighlighterSetup] Ungültiger Farbcode '../VT' für Ader '{Id5}'; das Material bleibt unverändert.");
        }
    }
}
