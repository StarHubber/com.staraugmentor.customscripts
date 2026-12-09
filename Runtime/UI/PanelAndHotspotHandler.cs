using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace StarCooperation
{
	public class PanelAndHotspotHandler : MonoBehaviour
	{
		public static PanelAndHotspotHandler instance;

		private bool initialized = false;
        private int _tooltipRequestId;

        private void Awake()
		{
			instance = this;
		}

		private void Start()
		{
			HideAllPanels();
			Task hide = HideAllTooltips();
            initialized = true;
        }

		public void HideAllPanels()
		{
			foreach (var panelGroup in PanelGroupMember.allPanelGroupMembers)
			{
				panelGroup.gameObject.SetActive(false);
			}
		}

		public Task HideAllTooltips()
		{
            int requestId = ++_tooltipRequestId;
            SetTooltipGroups(null, requestId);
            return Task.CompletedTask;
		}

		/// <summary>
		/// Go to new panel and switch all toggles off.
		/// </summary>
		/// <param name="panel"></param>
		public void GotoPanel(PanelGroupMember panel)
		{
			HideAllPanels();
			if (panel != null)
			{
				panel.gameObject.SetActive(true);
				if (panel.transform.parent.GetComponent<PanelGroupMember>())
				{
					panel.transform.parent.gameObject.SetActive(true);
				}

				// Switch toggles off when entering new panel (could be on from previous selection).
				// Don't switch toggles off when panel goes inactive, as this could deactivate particles etc. that should stay on when e.g. clicking a Lupe.
				foreach (var toggle in panel.GetComponentsInChildren<Toggle>())
				{
					toggle.isOn = false;
				}
			}
		}

		public void ShowTooltips(TooltipGroupMember tooltips)
		{
            if (!initialized || tooltips == null)
                return;

            int requestId = ++_tooltipRequestId;
            SetTooltipGroups(tooltips, requestId);
		}

        private void SetTooltipGroups(TooltipGroupMember selected, int requestId)
        {
            var groupsToShow = new HashSet<TooltipGroupMember>();
            for (Transform current = selected != null ? selected.transform : null;
                 current != null; current = current.parent)
            {
                var group = current.GetComponent<TooltipGroupMember>();
                if (group != null)
                    groupsToShow.Add(group);
            }

            var groups = FindObjectsOfType<TooltipGroupMember>(true);
            foreach (var group in groups)
            {
                if (requestId != _tooltipRequestId)
                    return;
                if (group != null && !groupsToShow.Contains(group) && group.gameObject.activeSelf)
                    group.gameObject.SetActive(false);
            }

            if (selected == null || requestId != _tooltipRequestId)
                return;

            var parents = new Stack<GameObject>();
            for (Transform current = selected.transform; current != null; current = current.parent)
            {
                if (current.GetComponent<TooltipGroupMember>() != null)
                    parents.Push(current.gameObject);
            }

            while (parents.Count > 0 && requestId == _tooltipRequestId)
            {
                var parent = parents.Pop();
                if (parent != null && !parent.activeSelf)
                    parent.SetActive(true);
            }
        }
	}
}
