using System;
using System.Collections;
using System.Collections.Generic;
using AderHighlightingSystem.Models;
using AderHighlightingSystem.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StarCooperation
{
    public class DiagramAderTable : MonoBehaviour
    {
        [Serializable]
        private class ComponentMapping
        {
            public Toggle diagramToggle;
            public string csvComponentName;
        }

        [SerializeField] private DiagramComponentSelection selection;
        [SerializeField] private AderHighlightingManager manager;
        [SerializeField] private List<ComponentMapping> components = new List<ComponentMapping>();
        [SerializeField] private GameObject tablePanel;
        [SerializeField] private Transform rowContainer;
        [SerializeField] private AderTableRow rowTemplate;
        [SerializeField] private TMP_InputField search;
        [SerializeField] private TMP_Text status;
        [SerializeField] private GameObject collapsibleContent;
        [SerializeField] private Toggle expanded;
        [SerializeField] private AderTableColumn sortColumn = AderTableColumn.Pfad;
        [SerializeField] private bool slidePanelOnCollapse;
        [SerializeField, Min(0f)] private float slideDuration = 0.25f;

        private readonly Dictionary<Toggle, string> componentNames = new Dictionary<Toggle, string>();
        private readonly List<AderModel> wires = new List<AderModel>();
        private readonly Dictionary<string, AderTableRow> rows = new Dictionary<string, AderTableRow>(StringComparer.OrdinalIgnoreCase);
        private string selectedId;
        private Toggle currentFirst;
        private Toggle currentSecond;
        private bool subscribed;
        private bool descending;
        private RectTransform panelRect;
        private Vector2 expandedPosition;
        private Coroutine slide;

        private void OnEnable()
        {
            if (selection == null || manager == null || tablePanel == null || rowContainer == null ||
                rowTemplate == null || search == null || status == null || expanded == null ||
                collapsibleContent == null || !rowTemplate.IsConfigured ||
                tablePanel == gameObject || transform.IsChildOf(tablePanel.transform) ||
                expanded.transform.IsChildOf(collapsibleContent.transform) ||
                (slidePanelOnCollapse && !(tablePanel.transform is RectTransform)))
            {
                Debug.LogError("[DiagramAderTable] Referenzen/Zeilenvorlage fehlen oder Steuerung liegt innerhalb des auszublendenden Panels.", this);
                enabled = false;
                return;
            }
            panelRect = tablePanel.transform as RectTransform;
            if (panelRect != null) expandedPosition = panelRect.anchoredPosition;
            componentNames.Clear();
            foreach (var item in components)
            {
                if (item == null || item.diagramToggle == null || string.IsNullOrWhiteSpace(item.csvComponentName) ||
                    componentNames.ContainsKey(item.diagramToggle))
                {
                    Debug.LogError("[DiagramAderTable] Jede Komponente benötigt einen eindeutigen Toggle und CSV-Komponentennamen.", this);
                    enabled = false;
                    return;
                }
                componentNames.Add(item.diagramToggle, item.csvComponentName.Trim());
            }
            rowTemplate.gameObject.SetActive(false);
            selection.SelectionChanged += OnSelectionChanged;
            selection.DiagramSelectionChanged += OnDiagramSelection;
            selection.DiagramVisibilityChanged += RefreshDiagram;
            manager.AeraLoaded += OnDataLoaded;
            search.onValueChanged.AddListener(OnSearchChanged);
            expanded.onValueChanged.AddListener(OnExpandedChanged);
            subscribed = true;
            OnExpandedChanged(expanded.isOn);
            RefreshSelection(selection.FirstSelected, selection.SecondSelected);
        }

        private void OnDataLoaded(int count) => RefreshDiagram();

        private void RefreshDiagram() => RefreshSelection(selection.FirstSelected, selection.SecondSelected);

        private void OnDiagramSelection(Toggle toggle)
        {
            if (selection.MultiSelectionEnabled) return;
            manager.PreviewComponent(toggle != null && TryGetComponentName(toggle, out var name) ? name : null);
        }

        private void OnSelectionChanged(Toggle first, Toggle second)
        {
            if (first != null && first == currentFirst && second == currentSecond) return;
            RefreshSelection(first, second);
        }

        private void RefreshSelection(Toggle first, Toggle second)
        {
            currentFirst = first;
            currentSecond = second;
            ClearSelection();
            manager.SetDiagramMode(selection.DiagramVisible, selection.MultiSelectionEnabled);
            wires.Clear();
            ClearRows();
            if (!selection.DiagramVisible || first == null || second == null)
            {
                tablePanel.SetActive(false);
                if (!selection.MultiSelectionEnabled) OnDiagramSelection(selection.DiagramSelection);
                return;
            }
            tablePanel.SetActive(true);
            if (!manager.IsLoaded)
            {
                status.text = "Aderdaten nicht geladen.";
                return;
            }
            if (!TryGetComponentName(first, out string firstName) ||
                !TryGetComponentName(second, out string secondName))
            {
                status.text = "Komponentenname fehlt.";
                Debug.LogError("[DiagramAderTable] Ein Toggle benötigt den Namen 'Diagram_<CSV-Komponentenname>' oder eine explizite Zuordnung.", this);
                return;
            }
            try
            {
                wires.AddRange(manager.GetAdernZwischenKomponenten(firstName, secondName));
            }
            catch (ArgumentException ex)
            {
                status.text = "Komponentenfilter fehlgeschlagen.";
                Debug.LogError("[DiagramAderTable] " + ex.Message, this);
                return;
            }
            catch (InvalidOperationException ex)
            {
                status.text = "Aderdaten fehlerhaft.";
                Debug.LogError("[DiagramAderTable] " + ex.Message, this);
                return;
            }
            Render();
        }

        private bool TryGetComponentName(Toggle toggle, out string name)
        {
            if (componentNames.TryGetValue(toggle, out name))
                return true;
            return TryGetNameFromToggle(toggle.name, out name);
        }

        public static bool TryGetNameFromToggle(string toggleName, out string name)
        {
            const string prefix = "Diagram_";
            name = null;
            if (string.IsNullOrWhiteSpace(toggleName) ||
                !toggleName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return false;
            string candidate = toggleName.Substring(prefix.Length).Trim();
            if (candidate.Length == 0) return false;
            name = candidate;
            return true;
        }

        private void OnSearchChanged(string value) => Render();
        private void OnExpandedChanged(bool value)
        {
            if (!slidePanelOnCollapse)
            {
                collapsibleContent.SetActive(value);
                return;
            }
            if (slide != null) StopCoroutine(slide);
            Vector2 target = expandedPosition;
            if (!value) target.y -= Mathf.Max(0, panelRect.rect.height - 42f);
            if (value) collapsibleContent.SetActive(true);
            if (!tablePanel.activeInHierarchy || slideDuration <= 0f)
            {
                panelRect.anchoredPosition = target;
                collapsibleContent.SetActive(value);
                slide = null;
                return;
            }
            slide = StartCoroutine(SlideTo(target, value));
        }

        private IEnumerator SlideTo(Vector2 target, bool isExpanded)
        {
            Vector2 start = panelRect.anchoredPosition;
            float elapsed = 0f;
            while (elapsed < slideDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                panelRect.anchoredPosition = Vector2.Lerp(start, target, Mathf.Clamp01(elapsed / slideDuration));
                yield return null;
            }
            panelRect.anchoredPosition = target;
            collapsibleContent.SetActive(isExpanded);
            slide = null;
        }

        public void SortBy(int column)
        {
            if (!Enum.IsDefined(typeof(AderTableColumn), column))
            {
                Debug.LogError("[DiagramAderTable] Ungültige Sortierspalte: " + column, this);
                return;
            }
            var next = (AderTableColumn)column;
            descending = next == sortColumn && !descending;
            sortColumn = next;
            Render();
        }

        private void Render()
        {
            ClearRows();
            string query = search.text.Trim();
            var visible = new List<AderModel>();
            foreach (var wire in wires)
            {
                bool matches = query.Length == 0;
                foreach (AderTableColumn column in Enum.GetValues(typeof(AderTableColumn)))
                    if (AderTableRow.GetValue(wire, column).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        matches = true;
                        break;
                    }
                if (matches) visible.Add(wire);
            }
            visible.Sort((a, b) =>
            {
                int comparison = StringComparer.OrdinalIgnoreCase.Compare(
                    AderTableRow.GetValue(a, sortColumn), AderTableRow.GetValue(b, sortColumn));
                if (descending) comparison = -comparison;
                return comparison != 0 ? comparison : StringComparer.OrdinalIgnoreCase.Compare(a.AderId, b.AderId);
            });
            foreach (var wire in visible)
            {
                var row = Instantiate(rowTemplate, rowContainer);
                string id = wire.AderId;
                row.Bind(wire, string.Equals(id, selectedId, StringComparison.OrdinalIgnoreCase),
                    value => OnRowChanged(id, value));
                rows.Add(id, row);
                row.gameObject.SetActive(true);
            }
            status.text = visible.Count + " / " + wires.Count + " Adern";
        }

        private void OnRowChanged(string id, bool value)
        {
            if (!value)
            {
                if (string.Equals(selectedId, id, StringComparison.OrdinalIgnoreCase)) ClearSelection();
                return;
            }
            if (selectedId != null && rows.TryGetValue(selectedId, out var previous))
                previous.SetSelected(false);
            if (selectedId != null) manager.DeselectAeder();
            selectedId = id;
            manager.SelectAder(id);
        }

        private void ClearSelection()
        {
            if (selectedId == null) return;
            manager.DeselectAeder();
            selectedId = null;
        }

        private void ClearRows()
        {
            foreach (var row in rows.Values)
            {
                row.gameObject.SetActive(false);
                Destroy(row.gameObject);
            }
            rows.Clear();
        }

        private void OnDisable()
        {
            if (!subscribed) return;
            if (slide != null)
            {
                StopCoroutine(slide);
                slide = null;
            }
            if (slidePanelOnCollapse && panelRect != null)
                panelRect.anchoredPosition = expandedPosition;
            selection.SelectionChanged -= OnSelectionChanged;
            selection.DiagramSelectionChanged -= OnDiagramSelection;
            selection.DiagramVisibilityChanged -= RefreshDiagram;
            manager.AeraLoaded -= OnDataLoaded;
            search.onValueChanged.RemoveListener(OnSearchChanged);
            expanded.onValueChanged.RemoveListener(OnExpandedChanged);
            subscribed = false;
            ClearSelection();
            if (manager != null) manager.SetDiagramMode(false, false);
            ClearRows();
            wires.Clear();
            tablePanel.SetActive(false);
            currentFirst = null;
            currentSecond = null;
        }
    }
}
