using System;
using System.Reflection;
using NUnit.Framework;
using StarCooperation;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace StarCooperation.Tests
{
    public class DiagramSingleSelectionTests
    {
        private GameObject root;
        private Toggle[] imageToggles, legendToggles;
        private Toggle mode;
        private DiagramComponentSelection selection;
        private DiagramSelectionSprite view;
        private GameObject imagePanel;
        private Image image;
        private Texture2D texture;
        private Sprite original, firstSprite, secondSprite;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("DiagramTests");
            imagePanel = new GameObject("ImagePanel");
            var legendPanel = new GameObject("LegendPanel");
            imagePanel.transform.SetParent(root.transform);
            legendPanel.transform.SetParent(root.transform);
            var imageGroup = imagePanel.AddComponent<ToggleGroup>();
            var legendGroup = legendPanel.AddComponent<ToggleGroup>();
            imageGroup.allowSwitchOff = legendGroup.allowSwitchOff = true;
            imageToggles = CreateToggles(imagePanel.transform, imageGroup);
            legendToggles = CreateToggles(legendPanel.transform, legendGroup);
            mode = new GameObject("Mode", typeof(RectTransform), typeof(Toggle)).GetComponent<Toggle>();
            mode.transform.SetParent(root.transform);
            mode.SetIsOnWithoutNotify(false);
            var handler = imagePanel.AddComponent<ToggleHandlerSchaltbild>();
            handler.imagePanel = imagePanel;
            handler.legendePanel = legendPanel;
            selection = root.AddComponent<DiagramComponentSelection>();
            SetObject(selection, "diagram", handler);
            SetObject(selection, "multiSelectionSwitch", mode);
            Invoke(selection, "Awake");
            Invoke(handler, "Start");
            Invoke(selection, "Start");

            var imageObject = new GameObject("DiagramImage", typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(root.transform);
            image = imageObject.GetComponent<Image>();
            texture = new Texture2D(8, 8);
            original = CreateSprite("Original");
            firstSprite = CreateSprite("First");
            secondSprite = CreateSprite("Second");
            image.sprite = original;
            var tip1 = new GameObject("Tip1").AddComponent<Tooltip>();
            var tip2 = new GameObject("Tip2").AddComponent<Tooltip>();
            tip1.transform.SetParent(root.transform);
            tip2.transform.SetParent(root.transform);
            tip1.blockDiagramSprite = firstSprite;
            tip2.blockDiagramSprite = secondSprite;
            var viewObject = new GameObject("View");
            viewObject.transform.SetParent(root.transform);
            viewObject.SetActive(false);
            view = viewObject.AddComponent<DiagramSelectionSprite>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("selection").objectReferenceValue = selection;
            serialized.FindProperty("diagramImage").objectReferenceValue = image;
            var mappings = serialized.FindProperty("componentTooltips");
            mappings.arraySize = 2;
            for (int i = 0; i < 2; i++)
            {
                var mapping = mappings.GetArrayElementAtIndex(i);
                mapping.FindPropertyRelative("diagramToggle").objectReferenceValue = imageToggles[i];
                mapping.FindPropertyRelative("tooltip").objectReferenceValue = i == 0 ? tip1 : tip2;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            viewObject.SetActive(true);
            Invoke(view, "OnEnable");
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(original);
            UnityEngine.Object.DestroyImmediate(firstSprite);
            UnityEngine.Object.DestroyImmediate(secondSprite);
            UnityEngine.Object.DestroyImmediate(texture);
        }

        [Test]
        public void MultiSelectionKeepsTooltipListeners()
        {
            var model = root.AddComponent<ModelHighlighter>();
            model.modelParts = new System.Collections.Generic.List<GameObject>();
            int highlights = 0, unhighlights = 0;
            model.OnModelHighlighted.AddListener(_ => highlights++);
            model.OnModelUnhighlighted.AddListener(_ => unhighlights++);
            mode.isOn = true;
            model.Highlight(true);
            model.Highlight(false);
            Assert.AreEqual(2, highlights);
            Assert.AreEqual(2, unhighlights);
            mode.isOn = false;
        }

        [Test]
        public void SingleImageAndLegendSelectionsUpdateSpriteWithoutOpeningTable()
        {
            int tableEvents = 0;
            selection.SelectionChanged += (_, __) => tableEvents++;
            imageToggles[0].isOn = true;
            Assert.AreSame(firstSprite, image.sprite);
            legendToggles[1].isOn = true;
            Assert.AreSame(secondSprite, image.sprite);
            Assert.IsFalse(imageToggles[0].isOn);
            Assert.IsTrue(imageToggles[1].isOn);
            Assert.AreEqual(0, tableEvents);
            legendToggles[1].isOn = false;
            Assert.AreSame(original, image.sprite);
        }

        [Test]
        public void ModeSwitchAndFirstDeselectionKeepMultiSelectionBehaviour()
        {
            imageToggles[0].isOn = true;
            mode.isOn = true;
            Assert.AreSame(original, image.sprite);
            imageToggles[0].isOn = true;
            Assert.AreSame(firstSprite, image.sprite);
            LogAssert.Expect(LogType.Warning, "[DiagramComponentSelection] Default Block Multi Cam Transform ist nicht zugewiesen.");
            legendToggles[1].isOn = true;
            Assert.AreSame(firstSprite, image.sprite);
            imageToggles[0].isOn = false;
            Assert.AreSame(secondSprite, image.sprite);
            mode.isOn = false;
            Assert.AreSame(original, image.sprite);
            legendToggles[0].isOn = true;
            Assert.AreSame(firstSprite, image.sprite);
        }

        [Test]
        public void ViewEnabledAfterSelectionUsesCurrentSingleSelection()
        {
            imageToggles[1].isOn = true;
            Invoke(view, "OnDisable");
            Assert.AreSame(original, image.sprite);
            Invoke(view, "OnEnable");
            Assert.AreSame(secondSprite, image.sprite);
        }

        [Test]
        public void MultiSelectionButtonFollowsDiagramVisibilityWithoutChangingMode()
        {
            Assert.IsTrue(mode.gameObject.activeSelf);
            mode.isOn = true;
            imagePanel.SetActive(false);
            Assert.IsFalse(mode.gameObject.activeSelf);
            Assert.IsTrue(mode.isOn);
            imagePanel.SetActive(true);
            Assert.IsTrue(mode.gameObject.activeSelf);
            Assert.IsTrue(mode.isOn);
            Assert.IsNull(selection.FirstSelected);
            imageToggles[0].isOn = true;
            Assert.AreSame(imageToggles[0], selection.FirstSelected);
        }

        private static Toggle[] CreateToggles(Transform parent, ToggleGroup group)
        {
            var toggles = new Toggle[2];
            for (int i = 0; i < toggles.Length; i++)
            {
                var go = new GameObject("Toggle" + i, typeof(RectTransform), typeof(Toggle));
                go.transform.SetParent(parent);
                toggles[i] = go.GetComponent<Toggle>();
                toggles[i].SetIsOnWithoutNotify(false);
                toggles[i].group = group;
            }
            return toggles;
        }

        private Sprite CreateSprite(string name)
        {
            var result = Sprite.Create(texture, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f));
            result.name = name;
            return result;
        }

        private static void SetObject(UnityEngine.Object target, string field, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Invoke(object target, string method)
        {
            target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, null);
        }
    }
}
