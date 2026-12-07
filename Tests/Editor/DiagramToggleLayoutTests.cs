using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using StarCooperation;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace StarCooperation.Tests
{
    public class DiagramToggleLayoutTests
    {
        private GameObject root;
        private Image image;
        private Toggle first, second;
        private DiagramToggleLayout controller;
        private Texture2D texture;
        private Sprite sprite, missing;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            var imageObject = new GameObject("Image", typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(root.transform, false);
            image = imageObject.GetComponent<Image>();
            image.rectTransform.sizeDelta = new Vector2(400, 200);
            texture = new Texture2D(8, 8);
            sprite = Sprite.Create(texture, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f));
            sprite.name = "LayoutA";
            missing = Sprite.Create(texture, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f));
            missing.name = "Missing";
            image.sprite = sprite;
            var panel = new GameObject("Toggles", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);
            first = CreateToggle(panel.transform, "First", new Vector2(-60, 10));
            second = CreateToggle(panel.transform, "Second", new Vector2(60, 10));
            controller = root.AddComponent<DiagramToggleLayout>();
            SetField("diagramImage", image);
            SetField("togglePanel", panel);
            Canvas.ForceUpdateCanvases();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(missing);
            Object.DestroyImmediate(texture);
        }

        [Test]
        public void ApplyHidesOtherTogglesWithoutChangingSelectionAndRestoresLayout()
        {
            var firstRect = (RectTransform)first.transform;
            var originalPosition = firstRect.anchoredPosition3D;
            var originalSize = firstRect.sizeDelta;
            first.isOn = true;
            second.isOn = true;
            int calls = 0;
            first.onValueChanged.AddListener(_ => calls++);
            second.onValueChanged.AddListener(_ => calls++);
            SetField("layouts", new List<DiagramToggleLayout.Layout>
            {
                new DiagramToggleLayout.Layout
                {
                    sprite = sprite,
                    placements = new List<DiagramToggleLayout.Placement>
                    {
                        new DiagramToggleLayout.Placement { toggle = first, normalizedRect = new Rect(0.25f, 0.25f, 0.2f, 0.2f) }
                    }
                }
            });
            controller.Apply(sprite);
            Assert.IsTrue(first.isOn);
            Assert.IsTrue(second.isOn);
            Assert.IsTrue(second.gameObject.activeSelf);
            Assert.AreEqual(0, calls);
            Assert.AreEqual(0, second.GetComponent<CanvasGroup>().alpha);
            Assert.IsFalse(second.GetComponent<CanvasGroup>().blocksRaycasts);
            Assert.That(firstRect.rect.width, Is.EqualTo(80f).Within(0.01f));
            Assert.That(firstRect.rect.height, Is.EqualTo(40f).Within(0.01f));

            controller.Restore();
            Assert.AreEqual(originalPosition, firstRect.anchoredPosition3D);
            Assert.AreEqual(originalSize, firstRect.sizeDelta);
            Assert.IsNull(first.GetComponent<CanvasGroup>());
            Assert.IsNull(second.GetComponent<CanvasGroup>());
            Assert.AreEqual(0, calls);
        }

        [Test]
        public void MissingLayoutRestoresOriginalAndWarns()
        {
            SetField("layouts", new List<DiagramToggleLayout.Layout>
            {
                new DiagramToggleLayout.Layout
                {
                    sprite = sprite,
                    placements = new List<DiagramToggleLayout.Placement>
                    {
                        new DiagramToggleLayout.Placement { toggle = first, normalizedRect = new Rect(0, 0, 0.2f, 0.2f) }
                    }
                }
            });
            controller.Apply(sprite);
            LogAssert.Expect(LogType.Warning, "[DiagramToggleLayout] Kein Layout für Sprite 'Missing' gespeichert; ursprüngliche Toggle-Positionen bleiben erhalten.");
            controller.Apply(missing);
            Assert.IsNull(second.GetComponent<CanvasGroup>());
            Assert.IsTrue(second.gameObject.activeSelf);
        }

        [Test]
        public void SwitchingLayoutsPreservesSelectionAndRestoresOriginalAfterwards()
        {
            var firstRect = (RectTransform)first.transform;
            var secondRect = (RectTransform)second.transform;
            var firstPosition = firstRect.anchoredPosition3D;
            var secondPosition = secondRect.anchoredPosition3D;
            first.isOn = true;
            second.isOn = true;
            SetField("layouts", new List<DiagramToggleLayout.Layout>
            {
                new DiagramToggleLayout.Layout
                {
                    sprite = sprite,
                    placements = new List<DiagramToggleLayout.Placement>
                    {
                        new DiagramToggleLayout.Placement { toggle = first, normalizedRect = new Rect(0, 0, 0.2f, 0.2f) }
                    }
                },
                new DiagramToggleLayout.Layout
                {
                    sprite = missing,
                    placements = new List<DiagramToggleLayout.Placement>
                    {
                        new DiagramToggleLayout.Placement { toggle = second, normalizedRect = new Rect(0.7f, 0.7f, 0.2f, 0.2f) }
                    }
                }
            });
            controller.Apply(sprite);
            image.sprite = missing;
            controller.Apply(missing);
            Assert.AreEqual(0, first.GetComponent<CanvasGroup>().alpha);
            Assert.AreEqual(1, second.GetComponent<CanvasGroup>().alpha);
            Assert.IsTrue(first.isOn);
            Assert.IsTrue(second.isOn);
            controller.Restore();
            Assert.AreEqual(firstPosition, firstRect.anchoredPosition3D);
            Assert.AreEqual(secondPosition, secondRect.anchoredPosition3D);
        }

        [Test]
        public void PreserveAspectUsesVisibleSpriteArea()
        {
            image.preserveAspect = true;
            Assert.IsTrue(DiagramToggleLayout.TryImageRect(image, out var rect));
            Assert.That(rect.width, Is.EqualTo(200f).Within(0.01f));
            Assert.That(rect.height, Is.EqualTo(200f).Within(0.01f));
        }

        private Toggle CreateToggle(Transform parent, string name, Vector2 position)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Toggle));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = new Vector2(40, 20);
            rect.anchoredPosition = position;
            return go.GetComponent<Toggle>();
        }

        private void SetField(string name, object value)
        {
            typeof(DiagramToggleLayout).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(controller, value);
        }
    }
}
