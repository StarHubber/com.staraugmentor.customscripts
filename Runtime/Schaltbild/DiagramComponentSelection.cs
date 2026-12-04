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

        private Toggle[] imageToggles;
        private Toggle[] legendToggles;
        private ToggleGroup[] imageGroups;
        private ToggleGroup[] legendGroups;
        private UnityAction<bool>[] imageListeners;
        private UnityAction<bool>[] legendListeners;
        private readonly List<int> selected = new List<int>(2);
        private bool updating;
        private bool multiSelectionEnabled;
        private bool initialized;

        public event Action<Toggle, Toggle> SelectionChanged;

        public Toggle FirstSelected => initialized && multiSelectionEnabled && selected.Count > 0
            ? imageToggles[selected[0]] : null;

        private void Start()
        {
            if (diagram == null || diagram.imagePanel == null || diagram.legendePanel == null || multiSelectionSwitch == null)
            {
                Debug.LogError("[DiagramComponentSelection] Diagramm, Legende und Auswahlschalter müssen zugewiesen sein.", this);
                enabled = false;
                return;
            }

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

            imageGroups = new ToggleGroup[imageToggles.Length];
            legendGroups = new ToggleGroup[legendToggles.Length];
            imageListeners = new UnityAction<bool>[imageToggles.Length];
            legendListeners = new UnityAction<bool>[legendToggles.Length];
            for (int i = 0; i < imageToggles.Length; i++)
            {
                int index = i;
                imageListeners[i] = value => OnComponentChanged(index, value);
                legendListeners[i] = value => OnComponentChanged(index, value);
                imageToggles[i].onValueChanged.AddListener(imageListeners[i]);
                legendToggles[i].onValueChanged.AddListener(legendListeners[i]);
            }

            initialized = true;
            multiSelectionSwitch.onValueChanged.AddListener(SetMehrfachauswahl);
            SetMehrfachauswahl(multiSelectionSwitch.isOn);
        }

        public void SetMehrfachauswahl(bool active)
        {
            if (!initialized || active == multiSelectionEnabled) return;

            updating = true;
            if (active)
            {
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
                multiSelectionEnabled = true;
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
            }
            updating = false;
            SelectionChanged?.Invoke(null, null);
        }

        private void OnComponentChanged(int index, bool value)
        {
            if (!multiSelectionEnabled || updating) return;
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
            if (initialized) SetMehrfachauswahl(multiSelectionSwitch.isOn);
        }

        private void OnDisable()
        {
            if (initialized) SetMehrfachauswahl(false);
        }
    }
}
