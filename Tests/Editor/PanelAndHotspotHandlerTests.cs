using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace StarCooperation.Tests
{
    public class PanelAndHotspotHandlerTests
    {
        private GameObject root;
        private PanelAndHotspotHandler handler;
        private TooltipGroupMember first;
        private TooltipGroupMember second;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("TooltipGroupTests");
            handler = root.AddComponent<PanelAndHotspotHandler>();
            first = CreateGroup("First", root.transform);
            second = CreateGroup("Second", root.transform);
            typeof(PanelAndHotspotHandler).GetField("initialized", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(handler, true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
        }

        [Test]
        public void SelectingTabsRepeatedlyKeepsOnlyTheSelectedGroupVisible()
        {
            handler.ShowTooltips(first);
            handler.ShowTooltips(first);
            Assert.IsTrue(first.gameObject.activeSelf);
            Assert.IsFalse(second.gameObject.activeSelf);

            handler.ShowTooltips(second);
            handler.ShowTooltips(first);
            handler.ShowTooltips(second);
            Assert.IsFalse(first.gameObject.activeSelf);
            Assert.IsTrue(second.gameObject.activeSelf);
        }

        [Test]
        public void InactiveNestedGroupsAreHiddenBeforeTheirParentIsShown()
        {
            first.gameObject.SetActive(false);
            var selected = CreateGroup("Selected", first.transform);
            var sibling = CreateGroup("Sibling", first.transform);
            selected.gameObject.SetActive(false);

            handler.ShowTooltips(selected);

            Assert.IsTrue(first.gameObject.activeInHierarchy);
            Assert.IsTrue(selected.gameObject.activeInHierarchy);
            Assert.IsFalse(sibling.gameObject.activeSelf);
            Assert.IsFalse(second.gameObject.activeSelf);
        }

        [Test]
        public void HideAllCompletesBeforeNextSelection()
        {
            handler.ShowTooltips(first);
            var hide = handler.HideAllTooltips();
            Assert.IsTrue(hide.IsCompleted);
            handler.ShowTooltips(second);
            Assert.IsFalse(first.gameObject.activeSelf);
            Assert.IsTrue(second.gameObject.activeSelf);
        }

        [Test]
        public void ToggleGroupSwitchAndRepeatedClickKeepTheSelectedTooltips()
        {
            var group = root.AddComponent<ToggleGroup>();
            var firstToggle = CreateToggle("FirstTab", group);
            var secondToggle = CreateToggle("SecondTab", group);
            firstToggle.onValueChanged.AddListener(_ => handler.ShowTooltips(first));
            secondToggle.onValueChanged.AddListener(_ => handler.ShowTooltips(second));

            firstToggle.isOn = true;
            secondToggle.isOn = true;
            secondToggle.onValueChanged.Invoke(true);

            Assert.IsFalse(first.gameObject.activeSelf);
            Assert.IsTrue(second.gameObject.activeSelf);
        }

        private TooltipGroupMember CreateGroup(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            return go.AddComponent<TooltipGroupMember>();
        }

        private Toggle CreateToggle(string name, ToggleGroup group)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Toggle));
            go.transform.SetParent(root.transform);
            var toggle = go.GetComponent<Toggle>();
            toggle.SetIsOnWithoutNotify(false);
            toggle.group = group;
            return toggle;
        }
    }
}
