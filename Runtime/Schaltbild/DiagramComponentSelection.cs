using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace StarCooperation
{
    /// <summary>
    /// Optional two-component selection for the diagram and its mirrored legend.
    /// The original single-selection behavior is retained while the mode is off.
    /// </summary>
    public class DiagramComponentSelection : MonoBehaviour
    {
        [SerializeField] private ToggleHandlerSchaltbild diagram;
        [SerializeField] private Toggle multiSelectionSwitch;
        [SerializeField] private Transform defaultBlockMultiCamTransform;
        [SerializeField] private MoveCamera cameraController;
        [SerializeField] private GameObject tooltipsKomponentenBlock;

        private Toggle[] imageToggles;
        private Toggle[] legendToggles;
        private List<Toggle> allMenuToggles = new List<Toggle>();
        private HashSet<Toggle> diagramToggleSet = new HashSet<Toggle>();
        private Dictionary<Tooltip, TooltipState> savedTooltipStates = new Dictionary<Tooltip, TooltipState>();
        private ToggleGroup[] imageGroups;
        private ToggleGroup[] legendGroups;
        private UnityAction<bool>[] imageListeners;
        private UnityAction<bool>[] legendListeners;
        private readonly List<int> selected = new List<int>(2);
        private bool updating;
        private bool multiSelectionEnabled;
        public bool MultiSelectionEnabled => multiSelectionEnabled;
        public bool DiagramVisible => initialized && isActiveAndEnabled && diagram != null && diagram.isActiveAndEnabled;
        public event Action DiagramVisibilityChanged;
        private DiagramSelectionSprite diagramView;
        private bool initialized;
        private Toggle displayedSelection;
        private bool startCalled;
        private bool visibilityLinked;

        public event Action<Toggle, Toggle> SelectionChanged;
        public event Action<Toggle> DiagramSelectionChanged;

        public Toggle DiagramSelection => initialized && isActiveAndEnabled ? displayedSelection : null;

        public Toggle FirstSelected => initialized && multiSelectionEnabled && selected.Count > 0
            ? imageToggles[selected[0]] : null;

        public Toggle SecondSelected => initialized && multiSelectionEnabled && selected.Count > 1
            ? imageToggles[selected[1]] : null;

        private void Awake()
        {
            if (diagram == null || multiSelectionSwitch == null) return;
            if (diagram.transform.IsChildOf(multiSelectionSwitch.transform) ||
                transform.IsChildOf(multiSelectionSwitch.transform))
            {
                Debug.LogError("[DiagramComponentSelection] Der Mehrfachauswahl-Button darf weder den Controller noch das Diagramm enthalten.", this);
                enabled = false;
                return;
            }
            diagram.VisibilityChanged += OnDiagramVisibilityChanged;
            visibilityLinked = true;
            UpdateButtonVisibility();
        }

        private void Start()
        {
            startCalled = true;
            InitializeIfVisible();
        }

        private void InitializeIfVisible()
        {
            if (initialized || !isActiveAndEnabled) return;
            if (diagram == null || diagram.imagePanel == null || diagram.legendePanel == null || multiSelectionSwitch == null)
            {
                Debug.LogError("[DiagramComponentSelection] Diagramm, Legende und Auswahlschalter müssen zugewiesen sein.", this);
                enabled = false;
                return;
            }
            if (!diagram.isActiveAndEnabled || !diagram.imagePanel.activeInHierarchy ||
                !diagram.legendePanel.activeInHierarchy) return;

            imageToggles = diagram.imagePanel.GetComponentsInChildren<Toggle>();
            legendToggles = diagram.legendePanel.GetComponentsInChildren<Toggle>();
            if (imageToggles.Length == 0 || imageToggles.Length != legendToggles.Length ||
                Array.IndexOf(imageToggles, multiSelectionSwitch) >= 0 ||
                Array.IndexOf(legendToggles, multiSelectionSwitch) >= 0)
            {
                Debug.LogError("[DiagramComponentSelection] Diagramm und Legende müssen gleich viele aktive Komponenten in gleicher Reihenfolge enthalten. Der Auswahlschalter muss außerhalb beider Panels liegen.", this);
                enabled = false;
                return;
            }

            diagramToggleSet.Clear();
            allMenuToggles.Clear();
            foreach (var toggle in imageToggles)
                diagramToggleSet.Add(toggle);
            foreach (var toggle in legendToggles)
                diagramToggleSet.Add(toggle);

            var allToggles = GetComponentsInChildren<Toggle>(includeInactive: true);
            foreach (var toggle in allToggles)
                if (!diagramToggleSet.Contains(toggle) && toggle != multiSelectionSwitch)
                    allMenuToggles.Add(toggle);

            imageGroups = new ToggleGroup[imageToggles.Length];
            legendGroups = new ToggleGroup[legendToggles.Length];
            imageListeners = new UnityAction<bool>[imageToggles.Length];
            legendListeners = new UnityAction<bool>[legendToggles.Length];
            for (int i = 0; i < imageToggles.Length; i++)
            {
                int index = i;
                imageListeners[i] = value => OnComponentChanged(index, value, true);
                legendListeners[i] = value => OnComponentChanged(index, value, false);
                imageToggles[i].onValueChanged.AddListener(imageListeners[i]);
                legendToggles[i].onValueChanged.AddListener(legendListeners[i]);
            }

            diagramView = GetComponent<DiagramSelectionSprite>();
            initialized = true;
            multiSelectionSwitch.onValueChanged.AddListener(SetMehrfachauswahl);
            SetMehrfachauswahl(multiSelectionSwitch.isOn);
            if (!multiSelectionEnabled) UpdateSingleDiagramSelection();
            DiagramVisibilityChanged?.Invoke();
        }

        private void OnDiagramVisibilityChanged(bool visible)
        {
            UpdateButtonVisibility();
            if (visible && startCalled) InitializeIfVisible();
            DiagramVisibilityChanged?.Invoke();
        }

        private void Update()
        {
            if (startCalled && !initialized) InitializeIfVisible();
        }

        private void UpdateButtonVisibility()
        {
            if (multiSelectionSwitch != null && diagram != null)
                multiSelectionSwitch.gameObject.SetActive(isActiveAndEnabled && diagram.isActiveAndEnabled);
        }

        public void SetMehrfachauswahl(bool active)
        {
            if (!initialized || active == multiSelectionEnabled) return;

            updating = true;
            if (active)
            {
                SaveAllTooltipStates();
                multiSelectionEnabled = true;
                DisableMenuToggles();
                diagram.SuspendSynchronization = true;
                for (int i = 0; i < imageToggles.Length; i++)
                {
                    imageGroups[i] = imageToggles[i].group;
                    legendGroups[i] = legendToggles[i].group;
                    imageToggles[i].group = null;
                    legendToggles[i].group = null;
                    imageToggles[i].isOn = false;
                    legendToggles[i].isOn = false;
                }
                selected.Clear();
            }
            else
            {
                multiSelectionEnabled = false;
                selected.Clear();
                for (int i = 0; i < imageToggles.Length; i++)
                {
                    imageToggles[i].isOn = false;
                    legendToggles[i].isOn = false;
                    imageToggles[i].group = imageGroups[i];
                    legendToggles[i].group = legendGroups[i];
                }
                diagram.SuspendSynchronization = false;
                EnableMenuToggles();
                RestoreAllTooltipStates();
            }
            updating = false;
            SelectionChanged?.Invoke(null, null);
            SetDiagramSelection(null);
        }

        private void SaveAllTooltipStates()
        {
            if (tooltipsKomponentenBlock == null) return;
            
            savedTooltipStates.Clear();
            var tooltips = tooltipsKomponentenBlock.GetComponentsInChildren<Tooltip>();
            foreach (var tooltip in tooltips)
                if (tooltip != null)
                    savedTooltipStates[tooltip] = tooltip.State;
        }

        private void RestoreAllTooltipStates()
        {
            foreach (var kvp in savedTooltipStates)
                if (kvp.Key != null)
                    kvp.Key.SetState(kvp.Value);
            
            savedTooltipStates.Clear();
        }

        private void DisableMenuToggles()
        {
            foreach (var toggle in allMenuToggles)
                if (toggle != null)
                    toggle.interactable = false;
        }

        private void EnableMenuToggles()
        {
            foreach (var toggle in allMenuToggles)
                if (toggle != null)
                    toggle.interactable = true;
        }

        private void OnComponentChanged(int index, bool value, bool fromImage)
        {
            if (updating || !isActiveAndEnabled) return;
            if (!multiSelectionEnabled)
            {
                if (fromImage) UpdateSingleDiagramSelection();
                return;
            }
            int previousCount = selected.Count;
            updating = true;
            if (value && !selected.Contains(index))
            {
                if (selected.Count == 2)
                    value = false;
                else
                    selected.Add(index);
            }
            else if (!value)
            {
                selected.Remove(index);
            }

            imageToggles[index].isOn = value;
            legendToggles[index].isOn = value;
            updating = false;
            if (previousCount == 1 && selected.Count == 2)
                MoveToMultiSelectionCamera();
            SelectionChanged?.Invoke(
                selected.Count > 0 ? imageToggles[selected[0]] : null,
                selected.Count > 1 ? imageToggles[selected[1]] : null);
            SetDiagramSelection(selected.Count > 0 ? imageToggles[selected[0]] : null);
            UpdateTooltipVisibility();
        }

        private void UpdateTooltipVisibility()
        {
            if (!multiSelectionEnabled || tooltipsKomponentenBlock == null) return;

            var tooltips = tooltipsKomponentenBlock.GetComponentsInChildren<Tooltip>();
            
            foreach (var tooltip in tooltips)
            {
                if (tooltip == null) continue;
                
                bool isSelected = false;
                for (int i = 0; i < selected.Count; i++)
                {
                    var toggle = imageToggles[selected[i]];
                    if (diagramView != null && diagramView.TryGetTooltip(toggle, out var mapped)
                        ? mapped == tooltip
                        : DiagramAderTable.TryGetNameFromToggle(toggle.name, out var name) &&
                          string.Equals(tooltip.name, "Tooltip_" + name, StringComparison.OrdinalIgnoreCase))
                    {
                        isSelected = true;
                        break;
                    }
                }
                
                tooltip.SetState(isSelected ? TooltipState.Tooltip : TooltipState.Hide);
            }
        }

        private void UpdateSingleDiagramSelection()
        {
            Toggle active = null;
            foreach (var toggle in imageToggles)
                if (toggle.isOn)
                {
                    active = toggle;
                    break;
                }
            SetDiagramSelection(active);
        }

        private void SetDiagramSelection(Toggle toggle)
        {
            if (displayedSelection == toggle) return;
            displayedSelection = toggle;
            DiagramSelectionChanged?.Invoke(toggle);
        }

        private void MoveToMultiSelectionCamera()
        {
            if (defaultBlockMultiCamTransform == null)
            {
                Debug.LogWarning("[DiagramComponentSelection] Default Block Multi Cam Transform ist nicht zugewiesen.", this);
                return;
            }

            var camera = cameraController != null ? cameraController : MoveCamera.instance;
            if (camera == null || !camera.gameObject.activeInHierarchy)
            {
                Debug.LogError("[DiagramComponentSelection] Aktive MoveCamera wurde nicht gefunden.", this);
                return;
            }

            camera.SetNewCameraLocation(defaultBlockMultiCamTransform);
        }

        private void OnDestroy()
        {
            if (visibilityLinked && diagram != null)
                diagram.VisibilityChanged -= OnDiagramVisibilityChanged;
            if (!initialized) return;
            SetMehrfachauswahl(false);
            multiSelectionSwitch.onValueChanged.RemoveListener(SetMehrfachauswahl);
            for (int i = 0; i < imageToggles.Length; i++)
            {
                if (imageToggles[i] != null) imageToggles[i].onValueChanged.RemoveListener(imageListeners[i]);
                if (legendToggles[i] != null) legendToggles[i].onValueChanged.RemoveListener(legendListeners[i]);
            }
        }

        private void OnEnable()
        {
            if (visibilityLinked) UpdateButtonVisibility();
            if (!initialized) return;
            SetMehrfachauswahl(multiSelectionSwitch.isOn);
            if (!multiSelectionEnabled) UpdateSingleDiagramSelection();
            DiagramVisibilityChanged?.Invoke();
        }

        private void OnDisable()
        {
            if (visibilityLinked) UpdateButtonVisibility();
            if (!initialized) return;
            SetMehrfachauswahl(false);
            SetDiagramSelection(null);
            DiagramVisibilityChanged?.Invoke();
        }
    }
}
