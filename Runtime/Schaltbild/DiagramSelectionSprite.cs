using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StarCooperation
{
    /// <summary>Shows the selected component's diagram sprite in single or multi-selection mode.</summary>
    public class DiagramSelectionSprite : MonoBehaviour
    {
        [Serializable]
        private class ComponentTooltip
        {
            public Toggle diagramToggle;
            public Tooltip tooltip;
        }

        [SerializeField] private DiagramComponentSelection selection;
        [SerializeField] private Image diagramImage;
        [SerializeField] private List<ComponentTooltip> componentTooltips = new List<ComponentTooltip>();
        [SerializeField] private DiagramToggleLayout toggleLayout;

        private readonly Dictionary<Toggle, Tooltip> tooltips = new Dictionary<Toggle, Tooltip>();
        private Toggle displayedComponent;
        private Sprite originalSprite;
        private bool hasOriginalSprite;
        private bool subscribed;

        private void OnEnable()
        {
            if (selection == null || diagramImage == null)
            {
                Debug.LogError("[DiagramSelectionSprite] Auswahl und Diagramm-Bild müssen zugewiesen sein.", this);
                enabled = false;
                return;
            }

            tooltips.Clear();
            foreach (var mapping in componentTooltips)
            {
                if (mapping == null || mapping.diagramToggle == null || mapping.tooltip == null)
                {
                    Debug.LogError("[DiagramSelectionSprite] Jede Zuordnung benötigt einen Diagramm-Toggle und einen Tooltip.", this);
                    enabled = false;
                    return;
                }
                if (tooltips.ContainsKey(mapping.diagramToggle))
                {
                    Debug.LogError("[DiagramSelectionSprite] Ein Diagramm-Toggle ist mehrfach zugeordnet: " + mapping.diagramToggle.name, this);
                    enabled = false;
                    return;
                }
                tooltips.Add(mapping.diagramToggle, mapping.tooltip);
            }

            selection.DiagramSelectionChanged += UpdateDiagram;
            subscribed = true;
            UpdateDiagram(selection.DiagramSelection);
        }

        internal bool TryGetTooltip(Toggle toggle, out Tooltip tooltip) => tooltips.TryGetValue(toggle, out tooltip);

        private void UpdateDiagram(Toggle first)
        {
            if (first == displayedComponent)
                return;

            if (first == null)
            {
                RestoreDiagram();
                return;
            }

            if (!hasOriginalSprite)
            {
                originalSprite = diagramImage.sprite;
                hasOriginalSprite = true;
            }

            displayedComponent = first;
            if (!tooltips.TryGetValue(first, out var tooltip) || tooltip == null)
            {
                diagramImage.sprite = originalSprite;
                if (toggleLayout != null) toggleLayout.Restore();
                Debug.LogWarning("[DiagramSelectionSprite] Kein Tooltip für Diagramm-Toggle '" + first.name + "' zugeordnet.", this);
                return;
            }
            if (tooltip.blockDiagramSprite == null)
            {
                diagramImage.sprite = originalSprite;
                if (toggleLayout != null) toggleLayout.Restore();
                Debug.LogWarning("[DiagramSelectionSprite] Kein Blockdiagramm-Sprite für Tooltip '" + tooltip.name + "' zugewiesen.", tooltip);
                return;
            }

            diagramImage.sprite = tooltip.blockDiagramSprite;
            if (toggleLayout != null)
                toggleLayout.Apply(diagramImage.sprite);
        }

        private void RestoreDiagram()
        {
            if (hasOriginalSprite && diagramImage != null)
                diagramImage.sprite = originalSprite;
            if (toggleLayout != null)
                toggleLayout.Restore();
            displayedComponent = null;
            originalSprite = null;
            hasOriginalSprite = false;
        }

        private void OnDisable()
        {
            if (subscribed)
            {
                if (selection != null)
                    selection.DiagramSelectionChanged -= UpdateDiagram;
                subscribed = false;
            }
            RestoreDiagram();
        }
    }
}
