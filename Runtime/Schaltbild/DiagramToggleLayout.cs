using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StarCooperation
{
    public class DiagramToggleLayout : MonoBehaviour
    {
        [Serializable]
        public class Placement
        {
            public Toggle toggle;
            public Rect normalizedRect;
        }

        [Serializable]
        public class Layout
        {
            public Sprite sprite;
            public List<Placement> placements = new List<Placement>();
        }

        [Serializable]
        private class EditorOriginal
        {
            public Toggle toggle;
            public bool active;
            public Vector2 anchorMin, anchorMax, pivot, sizeDelta;
            public Vector3 anchoredPosition;
        }

        [SerializeField] private Image diagramImage;
        [SerializeField] private GameObject togglePanel;
        [SerializeField, HideInInspector] private List<Layout> layouts = new List<Layout>();
        [SerializeField, HideInInspector] private bool editorCaptureActive;
        [SerializeField, HideInInspector] private Sprite editorOriginalSprite;
        [SerializeField, HideInInspector] private List<EditorOriginal> editorOriginals = new List<EditorOriginal>();

        private class Original
        {
            public RectTransform rect;
            public Vector2 anchorMin, anchorMax, pivot, sizeDelta;
            public Vector3 anchoredPosition;
            public CanvasGroup visibility;
        }

        private readonly Dictionary<Toggle, Original> originals = new Dictionary<Toggle, Original>();
        private Layout activeLayout;

        private void Awake()
        {
            if (editorCaptureActive)
                Debug.LogError("[DiagramToggleLayout] Die Layoutaufnahme wurde nicht beendet. Im Edit-Modus das Ausgangslayout wiederherstellen, bevor der Play-Modus gestartet wird.", this);
        }

        public void Apply(Sprite sprite)
        {
            if (!isActiveAndEnabled) return;
            if (diagramImage == null || togglePanel == null)
            {
                Debug.LogError("[DiagramToggleLayout] Diagrammbild und Toggle-Panel müssen zugewiesen sein.", this);
                Restore();
                return;
            }

            Layout found = null;
            foreach (var layout in layouts)
            {
                if (layout == null || layout.sprite != sprite) continue;
                if (found != null)
                {
                    Debug.LogError("[DiagramToggleLayout] Für dieses Sprite sind mehrere Layouts vorhanden.", this);
                    Restore();
                    return;
                }
                found = layout;
            }
            if (found == null)
            {
                Restore();
                Debug.LogWarning("[DiagramToggleLayout] Kein Layout für Sprite '" + (sprite != null ? sprite.name : "(leer)") + "' gespeichert; ursprüngliche Toggle-Positionen bleiben erhalten.", this);
                return;
            }

            var all = togglePanel.GetComponentsInChildren<Toggle>(true);
            var known = new HashSet<Toggle>(all);
            var included = new HashSet<Toggle>();
            foreach (var placement in found.placements)
            {
                if (placement == null || placement.toggle == null || !known.Contains(placement.toggle) ||
                    !included.Add(placement.toggle) || !(placement.toggle.transform is RectTransform) ||
                    placement.normalizedRect.width <= 0 || placement.normalizedRect.height <= 0)
                {
                    Debug.LogError("[DiagramToggleLayout] Layout enthält ungültige, doppelte oder nicht zum Panel gehörende Toggles.", this);
                    Restore();
                    return;
                }
            }
            if (!TryImageRect(diagramImage, out _))
            {
                Debug.LogError("[DiagramToggleLayout] Das Diagrammbild benötigt ein gültiges Sprite und eine Fläche; nur Image-Typ Simple wird unterstützt.", this);
                Restore();
                return;
            }
            foreach (var toggle in all)
            {
                if (!(toggle.transform is RectTransform rect) || rect.parent == null ||
                    toggle.GetComponentInParent<Toggle>() != toggle ||
                    toggle.GetComponentsInChildren<Toggle>(true).Length != 1 || rect.drivenByObject != null)
                {
                    Debug.LogError("[DiagramToggleLayout] Block-Toggles benötigen frei positionierbare RectTransforms und dürfen nicht ineinander verschachtelt sein.", toggle);
                    Restore();
                    return;
                }
                if (!TryConvertRect(diagramImage, rect, out _))
                {
                    Debug.LogError("[DiagramToggleLayout] Bild und Toggles müssen parallel und ohne relative Drehung oder Spiegelung ausgerichtet sein.", toggle);
                    Restore();
                    return;
                }
            }
            foreach (var toggle in included)
                if (!toggle.gameObject.activeSelf)
                {
                    Debug.LogError("[DiagramToggleLayout] Ein Toggle des Layouts ist deaktiviert; bitte das Ausgangslayout im Edit-Modus wiederherstellen und den Toggle aktivieren.", toggle);
                    Restore();
                    return;
                }

            if (originals.Count == 0)
            {
                foreach (var toggle in all)
                {
                    var rect = (RectTransform)toggle.transform;
                    originals.Add(toggle, new Original
                    {
                        rect = rect,
                        anchorMin = rect.anchorMin,
                        anchorMax = rect.anchorMax,
                        pivot = rect.pivot,
                        sizeDelta = rect.sizeDelta,
                        anchoredPosition = rect.anchoredPosition3D,
                        visibility = toggle.gameObject.AddComponent<CanvasGroup>()
                    });
                }
            }
            else if (originals.Count != all.Length || Array.Exists(all, toggle => !originals.ContainsKey(toggle)))
            {
                Debug.LogError("[DiagramToggleLayout] Die Liste der Block-Toggles hat sich zur Laufzeit geändert.", this);
                Restore();
                return;
            }
            activeLayout = found;
            foreach (var entry in originals)
            {
                bool visible = included.Contains(entry.Key);
                entry.Value.visibility.alpha = visible ? 1f : 0f;
                entry.Value.visibility.interactable = visible;
                entry.Value.visibility.blocksRaycasts = visible;
            }
            PositionActiveLayout();
        }

        private void LateUpdate()
        {
            if (activeLayout != null) PositionActiveLayout();
        }

        private void PositionActiveLayout()
        {
            if (!TryImageRect(diagramImage, out var imageRect)) return;
            foreach (var placement in activeLayout.placements)
            {
                if (placement.toggle == null || !originals.TryGetValue(placement.toggle, out var original)) continue;
                Rect r = placement.normalizedRect;
                Vector3 bottomLeft = diagramImage.rectTransform.TransformPoint(
                    new Vector3(imageRect.xMin + r.xMin * imageRect.width, imageRect.yMin + r.yMin * imageRect.height, 0));
                Vector3 topRight = diagramImage.rectTransform.TransformPoint(
                    new Vector3(imageRect.xMin + r.xMax * imageRect.width, imageRect.yMin + r.yMax * imageRect.height, 0));
                var parent = original.rect.parent;
                bottomLeft = parent.InverseTransformPoint(bottomLeft);
                topRight = parent.InverseTransformPoint(topRight);
                original.rect.anchorMin = original.rect.anchorMax = new Vector2(0.5f, 0.5f);
                original.rect.pivot = new Vector2(0.5f, 0.5f);
                original.rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, topRight.x - bottomLeft.x);
                original.rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, topRight.y - bottomLeft.y);
                Vector3 center = (bottomLeft + topRight) * 0.5f;
                center.z = original.rect.localPosition.z;
                original.rect.localPosition = center;
            }
        }

        public void Restore()
        {
            activeLayout = null;
            foreach (var original in originals.Values)
            {
                if (original.rect != null)
                {
                    original.rect.anchorMin = original.anchorMin;
                    original.rect.anchorMax = original.anchorMax;
                    original.rect.pivot = original.pivot;
                    original.rect.sizeDelta = original.sizeDelta;
                    original.rect.anchoredPosition3D = original.anchoredPosition;
                }
                if (original.visibility != null)
                {
                    original.visibility.alpha = 1;
                    original.visibility.interactable = true;
                    original.visibility.blocksRaycasts = true;
                    if (Application.isPlaying) Destroy(original.visibility);
                    else DestroyImmediate(original.visibility);
                }
            }
            originals.Clear();
        }

        private void OnDisable() => Restore();

        public static bool TryImageRect(Image image, out Rect rect)
        {
            rect = default;
            if (image == null || image.type != Image.Type.Simple || image.sprite == null) return false;
            rect = image.GetPixelAdjustedRect();
            if (rect.width <= 0 || rect.height <= 0) return false;
            if (image.preserveAspect)
            {
                var spriteRect = image.sprite.rect;
                if (spriteRect.width <= 0 || spriteRect.height <= 0) return false;
                float aspect = spriteRect.width / spriteRect.height;
                if (aspect > rect.width / rect.height)
                {
                    float height = rect.width / aspect;
                    rect.y += (rect.height - height) * image.rectTransform.pivot.y;
                    rect.height = height;
                }
                else
                {
                    float width = rect.height * aspect;
                    rect.x += (rect.width - width) * image.rectTransform.pivot.x;
                    rect.width = width;
                }
            }
            return true;
        }

        public static bool TryConvertRect(Image image, RectTransform toggle, out Rect normalized)
        {
            normalized = default;
            if (!TryImageRect(image, out var imageRect) || toggle == null || toggle.parent == null) return false;
            var x = image.rectTransform.InverseTransformVector(toggle.parent.TransformVector(Vector3.right));
            var y = image.rectTransform.InverseTransformVector(toggle.parent.TransformVector(Vector3.up));
            const float epsilon = 0.01f;
            if (Mathf.Abs(x.y) > epsilon || Mathf.Abs(x.z) > epsilon ||
                Mathf.Abs(y.x) > epsilon || Mathf.Abs(y.z) > epsilon || x.x <= 0 || y.y <= 0 ||
                Quaternion.Angle(toggle.localRotation, Quaternion.identity) > epsilon ||
                Mathf.Abs(toggle.localScale.x - 1) > epsilon || Mathf.Abs(toggle.localScale.y - 1) > epsilon)
                return false;
            var corners = new Vector3[4];
            toggle.GetWorldCorners(corners);
            for (int i = 0; i < corners.Length; i++)
                corners[i] = image.rectTransform.InverseTransformPoint(corners[i]);
            if (Mathf.Abs(corners[0].x - corners[1].x) > epsilon ||
                Mathf.Abs(corners[1].y - corners[2].y) > epsilon ||
                Mathf.Abs(corners[2].x - corners[3].x) > epsilon ||
                Mathf.Abs(corners[3].y - corners[0].y) > epsilon ||
                corners[2].x <= corners[0].x || corners[2].y <= corners[0].y) return false;
            normalized = new Rect(
                (corners[0].x - imageRect.xMin) / imageRect.width,
                (corners[0].y - imageRect.yMin) / imageRect.height,
                (corners[2].x - corners[0].x) / imageRect.width,
                (corners[2].y - corners[0].y) / imageRect.height);
            return true;
        }
    }
}
