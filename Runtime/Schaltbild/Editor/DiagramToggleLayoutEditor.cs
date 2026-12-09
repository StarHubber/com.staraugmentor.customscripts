#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace StarCooperation.Editor
{
    [CustomEditor(typeof(DiagramToggleLayout))]
    public class DiagramToggleLayoutEditor : UnityEditor.Editor
    {
        private int selected;

        [MenuItem("Tools/STAR/Block-Toggle-Layouts einrichten")]
        private static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[DiagramToggleLayout] Bitte im Edit-Modus einrichten.");
                return;
            }
            var go = Selection.activeGameObject;
            var spriteController = go != null ? go.GetComponent<DiagramSelectionSprite>() : null;
            if (spriteController == null || !go.scene.IsValid() || !go.scene.isLoaded)
            {
                Debug.LogError("[DiagramToggleLayout] Szenenobjekt mit DiagramSelectionSprite auswählen.");
                return;
            }
            var spriteObject = new SerializedObject(spriteController);
            var image = spriteObject.FindProperty("diagramImage").objectReferenceValue as Image;
            var selection = spriteObject.FindProperty("selection").objectReferenceValue as DiagramComponentSelection;
            var selectionObject = selection != null ? new SerializedObject(selection) : null;
            var handler = selectionObject != null
                ? selectionObject.FindProperty("diagram").objectReferenceValue as ToggleHandlerSchaltbild : null;
            if (image == null || handler == null || handler.imagePanel == null)
            {
                Debug.LogError("[DiagramToggleLayout] Diagrammbild, Auswahl und Image Panel müssen bereits zugewiesen sein.", spriteController);
                return;
            }
            var current = spriteObject.FindProperty("toggleLayout").objectReferenceValue as DiagramToggleLayout;
            var existing = go.GetComponents<DiagramToggleLayout>();
            if ((current != null && current.gameObject != go) || existing.Length > 1 ||
                (current != null && existing.Length == 1 && current != existing[0]))
            {
                Debug.LogError("[DiagramToggleLayout] Mehrdeutige Layout-Komponente; bitte die Zuordnung zuerst korrigieren.", go);
                return;
            }
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Block-Toggle-Layouts einrichten");
            var layout = current != null ? current : existing.Length == 1 ? existing[0] : Undo.AddComponent<DiagramToggleLayout>(go);
            var layoutObject = new SerializedObject(layout);
            var imageProperty = layoutObject.FindProperty("diagramImage");
            var panelProperty = layoutObject.FindProperty("togglePanel");
            if ((imageProperty.objectReferenceValue != null && imageProperty.objectReferenceValue != image) ||
                (panelProperty.objectReferenceValue != null && panelProperty.objectReferenceValue != handler.imagePanel))
            {
                Undo.RevertAllDownToGroup(group);
                Debug.LogError("[DiagramToggleLayout] Das vorhandene Layout verwendet ein anderes Bild oder Toggle-Panel. Keine Änderungen durchgeführt.", layout);
                return;
            }
            imageProperty.objectReferenceValue = image;
            panelProperty.objectReferenceValue = handler.imagePanel;
            layoutObject.ApplyModifiedProperties();
            spriteObject.FindProperty("toggleLayout").objectReferenceValue = layout;
            spriteObject.ApplyModifiedProperties();
            Undo.CollapseUndoOperations(group);
            Debug.Log("[DiagramToggleLayout] Eingerichtet. DiagramToggleLayout im Inspector auswählen und die Layouts aufnehmen.", layout);
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var layout = (DiagramToggleLayout)target;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorGUILayout.HelpBox("Layouts können nur im Edit-Modus bearbeitet werden.", MessageType.Info);
                return;
            }
            serializedObject.Update();
            var image = serializedObject.FindProperty("diagramImage").objectReferenceValue as Image;
            var panel = serializedObject.FindProperty("togglePanel").objectReferenceValue as GameObject;
            var controller = layout.GetComponent<DiagramSelectionSprite>();
            if (image == null || panel == null || controller == null)
            {
                EditorGUILayout.HelpBox("Bitte zuerst Tools > STAR > Block-Toggle-Layouts einrichten ausführen.", MessageType.Warning);
                return;
            }
            if (serializedObject.FindProperty("editorCaptureActive").boolValue)
                EditorGUILayout.HelpBox("Layoutaufnahme läuft. Vor Play-Modus und Speichern der Szene bitte das Ausgangslayout wiederherstellen.", MessageType.Warning);
            var controllerObject = new SerializedObject(controller);
            var mappings = controllerObject.FindProperty("componentTooltips");
            var sprites = new List<Sprite>();
            var labels = new List<string>();
            for (int i = 0; i < mappings.arraySize; i++)
            {
                var item = mappings.GetArrayElementAtIndex(i);
                var toggle = item.FindPropertyRelative("diagramToggle").objectReferenceValue as Toggle;
                var tooltip = item.FindPropertyRelative("tooltip").objectReferenceValue as Tooltip;
                if (toggle == null || tooltip == null || tooltip.blockDiagramSprite == null) continue;
                sprites.Add(tooltip.blockDiagramSprite);
                labels.Add(toggle.name + " (" + tooltip.blockDiagramSprite.name + ")");
            }
            if (sprites.Count == 0)
            {
                EditorGUILayout.HelpBox("DiagramSelectionSprite benötigt Zuordnungen zu Tooltips mit Block-Diagramm-Sprites.", MessageType.Warning);
                return;
            }
            selected = Mathf.Clamp(selected, 0, sprites.Count - 1);
            selected = EditorGUILayout.Popup("Schaltbild", selected, labels.ToArray());
            if (GUILayout.Button("Schaltbild im Editor anzeigen"))
            {
                if (!BeginCapture(image, panel)) return;
                Undo.RecordObject(image, "Blockdiagramm anzeigen");
                image.sprite = sprites[selected];
                PrefabUtility.RecordPrefabInstancePropertyModifications(image);
            }
            EditorGUILayout.HelpBox("Toggles auf dem Bild platzieren. Nicht benötigte Toggle-GameObjects vor dem Speichern deaktivieren. Zum Abschluss das Ausgangslayout wiederherstellen.", MessageType.Info);
            if (GUILayout.Button("Layout für Schaltbild speichern"))
                Capture(image, panel, sprites[selected]);
            if (GUILayout.Button("Alle Block-Toggles wieder aktivieren"))
            {
                foreach (var toggle in panel.GetComponentsInChildren<Toggle>(true))
                {
                    if (toggle.gameObject.activeSelf) continue;
                    Undo.RecordObject(toggle.gameObject, "Block-Toggles aktivieren");
                    toggle.gameObject.SetActive(true);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(toggle.gameObject);
                }
            }
            if (GUILayout.Button("Aufnahme beenden und Ausgangslayout wiederherstellen"))
                FinishCapture(image);
            var saved = serializedObject.FindProperty("layouts");
            EditorGUILayout.LabelField("Gespeicherte Schaltbilder", saved.arraySize.ToString());
        }

        private bool BeginCapture(Image image, GameObject panel)
        {
            serializedObject.Update();
            if (serializedObject.FindProperty("editorCaptureActive").boolValue) return true;
            var toggles = panel.GetComponentsInChildren<Toggle>(true);
            if (toggles.Length == 0 || toggles.Any(toggle => !(toggle.transform is RectTransform)))
            {
                Debug.LogError("[DiagramToggleLayout] Das Panel benötigt Block-Toggles mit RectTransform.", panel);
                return false;
            }
            var originals = serializedObject.FindProperty("editorOriginals");
            originals.arraySize = toggles.Length;
            for (int i = 0; i < toggles.Length; i++)
            {
                var rect = (RectTransform)toggles[i].transform;
                var item = originals.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("toggle").objectReferenceValue = toggles[i];
                item.FindPropertyRelative("active").boolValue = toggles[i].gameObject.activeSelf;
                item.FindPropertyRelative("anchorMin").vector2Value = rect.anchorMin;
                item.FindPropertyRelative("anchorMax").vector2Value = rect.anchorMax;
                item.FindPropertyRelative("pivot").vector2Value = rect.pivot;
                item.FindPropertyRelative("sizeDelta").vector2Value = rect.sizeDelta;
                item.FindPropertyRelative("anchoredPosition").vector3Value = rect.anchoredPosition3D;
            }
            serializedObject.FindProperty("editorOriginalSprite").objectReferenceValue = image.sprite;
            serializedObject.FindProperty("editorCaptureActive").boolValue = true;
            serializedObject.ApplyModifiedProperties();
            return true;
        }

        private void FinishCapture(Image image)
        {
            serializedObject.Update();
            if (!serializedObject.FindProperty("editorCaptureActive").boolValue)
            {
                Debug.LogWarning("[DiagramToggleLayout] Keine begonnene Layoutaufnahme vorhanden.", target);
                return;
            }
            var originals = serializedObject.FindProperty("editorOriginals");
            for (int i = 0; i < originals.arraySize; i++)
            {
                var item = originals.GetArrayElementAtIndex(i);
                var toggle = item.FindPropertyRelative("toggle").objectReferenceValue as Toggle;
                if (toggle == null || !(toggle.transform is RectTransform rect))
                {
                    Debug.LogError("[DiagramToggleLayout] Ein ursprünglicher Toggle fehlt; Ausgangslayout wurde nicht wiederhergestellt.", target);
                    return;
                }
            }
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Ausgangslayout wiederherstellen");
            Undo.RecordObject(image, "Ausgangsbild wiederherstellen");
            image.sprite = serializedObject.FindProperty("editorOriginalSprite").objectReferenceValue as Sprite;
            PrefabUtility.RecordPrefabInstancePropertyModifications(image);
            for (int i = 0; i < originals.arraySize; i++)
            {
                var item = originals.GetArrayElementAtIndex(i);
                var toggle = (Toggle)item.FindPropertyRelative("toggle").objectReferenceValue;
                var rect = (RectTransform)toggle.transform;
                Undo.RecordObject(rect, "Toggle-Layout wiederherstellen");
                Undo.RecordObject(toggle.gameObject, "Toggle-Sichtbarkeit wiederherstellen");
                rect.anchorMin = item.FindPropertyRelative("anchorMin").vector2Value;
                rect.anchorMax = item.FindPropertyRelative("anchorMax").vector2Value;
                rect.pivot = item.FindPropertyRelative("pivot").vector2Value;
                rect.sizeDelta = item.FindPropertyRelative("sizeDelta").vector2Value;
                rect.anchoredPosition3D = item.FindPropertyRelative("anchoredPosition").vector3Value;
                toggle.gameObject.SetActive(item.FindPropertyRelative("active").boolValue);
                PrefabUtility.RecordPrefabInstancePropertyModifications(rect);
                PrefabUtility.RecordPrefabInstancePropertyModifications(toggle.gameObject);
            }
            originals.arraySize = 0;
            serializedObject.FindProperty("editorOriginalSprite").objectReferenceValue = null;
            serializedObject.FindProperty("editorCaptureActive").boolValue = false;
            serializedObject.ApplyModifiedProperties();
            Undo.CollapseUndoOperations(group);
            int inactive = 0;
            var panel = serializedObject.FindProperty("togglePanel").objectReferenceValue as GameObject;
            foreach (var toggle in panel.GetComponentsInChildren<Toggle>(true))
                if (!toggle.gameObject.activeSelf) inactive++;
            if (inactive > 0)
                Debug.LogWarning($"[DiagramToggleLayout] Ausgangslayout wiederhergestellt; {inactive} Block-Toggles waren bereits ursprünglich deaktiviert und werden beim Start nicht erfasst. Szene nach Prüfung speichern.", target);
            else
                Debug.Log("[DiagramToggleLayout] Ausgangsbild und Toggle-Layout wiederhergestellt. Szene speichern.", target);
        }

        private void Capture(Image image, GameObject panel, Sprite sprite)
        {
            serializedObject.Update();
            if (!serializedObject.FindProperty("editorCaptureActive").boolValue)
            {
                Debug.LogError("[DiagramToggleLayout] Zuerst 'Schaltbild im Editor anzeigen' ausführen, um das Ausgangslayout zu sichern.", target);
                return;
            }
            if (image.sprite != sprite || !DiagramToggleLayout.TryImageRect(image, out _))
            {
                Debug.LogError("[DiagramToggleLayout] Zuerst das gewählte Schaltbild anzeigen; das Image muss vom Typ Simple sein und eine gültige Größe haben.", target);
                return;
            }
            var toggles = panel.GetComponentsInChildren<Toggle>(true);
            if (toggles.Length == 0)
            {
                Debug.LogError("[DiagramToggleLayout] Im Toggle-Panel wurden keine Toggles gefunden.", panel);
                return;
            }
            var placements = new List<(Toggle toggle, Rect rect)>();
            foreach (var toggle in toggles)
            {
                if (!(toggle.transform is RectTransform rect) || rect.drivenByObject != null ||
                    toggle.GetComponentsInChildren<Toggle>(true).Length != 1 ||
                    !DiagramToggleLayout.TryConvertRect(image, rect, out var normalized))
                {
                    Debug.LogError("[DiagramToggleLayout] Toggles müssen RectTransforms ohne relative Drehung oder Spiegelung und ohne verschachtelte Toggles besitzen.", toggle);
                    return;
                }
                if (toggle.gameObject.activeSelf) placements.Add((toggle, normalized));
            }
            if (placements.Count == 0)
            {
                Debug.LogError("[DiagramToggleLayout] Kein aktiver Block-Toggle zum Speichern gefunden.", panel);
                return;
            }
            serializedObject.Update();
            var layouts = serializedObject.FindProperty("layouts");
            var matches = Enumerable.Range(0, layouts.arraySize)
                .Where(i => layouts.GetArrayElementAtIndex(i).FindPropertyRelative("sprite").objectReferenceValue == sprite).ToArray();
            if (matches.Length > 1)
            {
                Debug.LogError("[DiagramToggleLayout] Das Sprite ist mehrfach gespeichert; bitte doppelte Layouts zuerst entfernen.", target);
                return;
            }
            int index = matches.Length == 1 ? matches[0] : layouts.arraySize;
            if (index == layouts.arraySize) layouts.InsertArrayElementAtIndex(index);
            var entry = layouts.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("sprite").objectReferenceValue = sprite;
            var items = entry.FindPropertyRelative("placements");
            items.arraySize = placements.Count;
            for (int i = 0; i < placements.Count; i++)
            {
                var item = items.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("toggle").objectReferenceValue = placements[i].toggle;
                item.FindPropertyRelative("normalizedRect").rectValue = placements[i].rect;
            }
            serializedObject.ApplyModifiedProperties();
            Debug.Log($"[DiagramToggleLayout] Layout für '{sprite.name}' mit {placements.Count} Toggles gespeichert. Zum Abschluss Ausgangslayout wiederherstellen und Szene speichern.", target);
        }
    }
}
#endif
