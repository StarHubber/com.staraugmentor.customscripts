#if UNITY_EDITOR
using System;
using System.Linq;
using AderHighlightingSystem.Unity;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace StarCooperation.Editor
{
    public static class AderTableSetup
    {
        private static readonly AderTableColumn[] Columns =
        {
            AderTableColumn.Pfad, AderTableColumn.Signal, AderTableColumn.VonKomponente,
            AderTableColumn.VonStecker, AderTableColumn.VonPin, AderTableColumn.ZuKomponente,
            AderTableColumn.ZuStecker, AderTableColumn.ZuPin, AderTableColumn.Farbe,
            AderTableColumn.Querschnitt
        };

        private static readonly string[] Labels =
        {
            "Pfad", "Signal", "Von", "Stecker VON", "Pin", "Zu",
            "Stecker ZU", "Pin", "Farbe", "mm²"
        };

        [MenuItem("Tools/STAR/Adertabelle einrichten")]
        private static void Setup()
        {
            var table = Selection.activeGameObject != null
                ? Selection.activeGameObject.GetComponent<DiagramAderTable>() : null;
            if (table == null)
            {
                Debug.LogError("[AderTableSetup] Das Objekt mit DiagramAderTable in der Hierarchie auswählen.");
                return;
            }

            var serialized = new SerializedObject(table);
            var panel = serialized.FindProperty("tablePanel").objectReferenceValue as GameObject;
            var manager = serialized.FindProperty("manager").objectReferenceValue as AderHighlightingManager;
            var selection = serialized.FindProperty("selection").objectReferenceValue as DiagramComponentSelection;
            var font = TMP_Settings.defaultFontAsset;
            if (panel == null || manager == null || selection == null || font == null ||
                panel == table.gameObject || table.transform.IsChildOf(panel.transform) ||
                panel.GetComponent<RectTransform>() == null || panel.GetComponentInParent<Canvas>() == null)
            {
                Debug.LogError("[AderTableSetup] Auswahl, Manager, Tabellenpanel und TMP-Standardfont prüfen; der Controller muss außerhalb des Tabellenpanels liegen.", table);
                return;
            }
            if (panel.transform.Find("AderTableUI") != null)
            {
                Undo.IncrementCurrentGroup();
                int updateGroup = Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName("Adertabelle aktualisieren");
                try
                {
                    ApplyTableStyle(table, panel);
                    Undo.CollapseUndoOperations(updateGroup);
                    Debug.Log("[AderTableSetup] Farben und Einfahrfunktion aktualisiert. Szene nach Prüfung speichern.", table);
                }
                catch (InvalidOperationException ex)
                {
                    Undo.RevertAllDownToGroup(updateGroup);
                    Debug.LogError("[AderTableSetup] " + ex.Message, table);
                }
                return;
            }

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Adertabelle einrichten");
            try
            {
                foreach (Transform child in panel.transform.Cast<Transform>().ToArray())
                {
                    Undo.RecordObject(child.gameObject, "Alte Tabellenansicht ausblenden");
                    child.gameObject.SetActive(false);
                }
                foreach (var behaviour in panel.GetComponents<MonoBehaviour>())
                {
                    if (behaviour is StatsPanelSlider || behaviour is DisableCameraMovement)
                    {
                        Undo.RecordObject(behaviour, "Steckersteuerung deaktivieren");
                        behaviour.enabled = false;
                    }
                }
                var animator = panel.GetComponent<Animator>();
                if (animator != null)
                {
                    Undo.RecordObject(animator, "Steckeranimation deaktivieren");
                    animator.enabled = false;
                }
                var panelRect = panel.GetComponent<RectTransform>();
                Undo.RecordObject(panelRect, "Adertabelle positionieren");
                panelRect.anchorMin = new Vector2(0.5f, 0);
                panelRect.anchorMax = new Vector2(0.5f, 0);
                panelRect.pivot = new Vector2(0.5f, 0);
                panelRect.anchoredPosition = Vector2.zero;
                panelRect.sizeDelta = new Vector2(1420, 360);

                var root = Create("AderTableUI", panel.transform);
                Stretch(root, Vector2.zero, Vector2.zero);
                var background = root.gameObject.AddComponent<Image>();
                background.color = new Color(0.12f, 0.14f, 0.17f, 0.97f);

                var title = Text("Titel", root, font, "Adern zwischen Komponenten", 20);
                Place(title.rectTransform, 10, -5, 400, 30);
                var status = Text("Status", root, font, "", 16);
                Place(status.rectTransform, 420, -5, 180, 30);
                var input = CreateSearch(root, font);
                Place(input.GetComponent<RectTransform>(), 610, -5, 300, 30);
                var expanded = CreateExpand(root, font);
                Place(expanded.GetComponent<RectTransform>(), 925, -5, 180, 30);

                var contentArea = Create("Tabelleninhalt", root);
                Stretch(contentArea, new Vector2(5, 5), new Vector2(-5, -42));
                var header = Create("Spalten", contentArea);
                header.anchorMin = new Vector2(0, 1);
                header.anchorMax = Vector2.one;
                header.pivot = new Vector2(0.5f, 1);
                header.anchoredPosition = Vector2.zero;
                header.sizeDelta = new Vector2(0, 30);
                var headersLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
                headersLayout.childControlWidth = true;
                headersLayout.childControlHeight = true;
                headersLayout.childForceExpandWidth = true;

                foreach (int i in Enumerable.Range(0, Columns.Length))
                {
                    var item = Create("Sort " + Labels[i], header);
                    var image = item.gameObject.AddComponent<Image>();
                    image.color = new Color(0.23f, 0.28f, 0.34f);
                    var button = item.gameObject.AddComponent<Button>();
                    button.targetGraphic = image;
                    UnityEventTools.AddIntPersistentListener(button.onClick, table.SortBy, (int)Columns[i]);
                    var label = Text("Text", item, font, Labels[i], 14);
                    label.alignment = TextAlignmentOptions.Center;
                    Stretch(label.rectTransform, Vector2.zero, Vector2.zero);
                }

                var viewport = Create("Viewport", contentArea);
                Stretch(viewport, Vector2.zero, new Vector2(0, -30));
                viewport.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.1f, 0.12f, 1);
                viewport.gameObject.AddComponent<RectMask2D>();
                var content = Create("Zeilen", viewport);
                content.anchorMin = new Vector2(0, 1);
                content.anchorMax = Vector2.one;
                content.pivot = new Vector2(0.5f, 1);
                content.anchoredPosition = Vector2.zero;
                content.sizeDelta = Vector2.zero;
                var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = false;
                var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                var scroll = viewport.gameObject.AddComponent<ScrollRect>();
                scroll.viewport = viewport;
                scroll.content = content;
                scroll.horizontal = false;
                scroll.scrollSensitivity = 30;

                var template = CreateRow(content, font);
                template.gameObject.SetActive(false);
                serialized.Update();
                serialized.FindProperty("rowContainer").objectReferenceValue = content;
                serialized.FindProperty("rowTemplate").objectReferenceValue = template;
                serialized.FindProperty("search").objectReferenceValue = input;
                serialized.FindProperty("status").objectReferenceValue = status;
                serialized.FindProperty("collapsibleContent").objectReferenceValue = contentArea.gameObject;
                serialized.FindProperty("expanded").objectReferenceValue = expanded;
                serialized.ApplyModifiedProperties();
                ApplyTableStyle(table, panel);
                Undo.RecordObject(panel, "Adertabelle ausblenden");
                panel.SetActive(false);
                Undo.CollapseUndoOperations(group);
                Debug.Log("[AderTableSetup] Adertabelle eingerichtet. Szene nach Prüfung speichern.", table);
            }
            catch (Exception ex)
            {
                Undo.RevertAllDownToGroup(group);
                Debug.LogException(ex, table);
            }
        }

        private static void ApplyTableStyle(DiagramAderTable table, GameObject panel)
        {
            var oldSlider = panel.GetComponent<StatsPanelSlider>();
            var root = panel.transform.Find("AderTableUI");
            var header = root != null ? root.Find("Tabelleninhalt/Spalten") : null;
            var viewport = root != null ? root.Find("Tabelleninhalt/Viewport") : null;
            var expand = root != null ? root.Find("Aufklappen") : null;
            var serialized = new SerializedObject(table);
            var template = serialized.FindProperty("rowTemplate").objectReferenceValue as AderTableRow;
            if (oldSlider == null || root == null || header == null || viewport == null ||
                expand == null || template == null || root.GetComponent<Image>() == null ||
                viewport.GetComponent<Image>() == null || expand.GetComponent<Image>() == null ||
                expand.Find("Aktiv") == null || expand.Find("Aktiv").GetComponent<Image>() == null ||
                template.GetComponent<Image>() == null || template.transform.Find("Auswahl") == null ||
                template.transform.Find("Auswahl").GetComponent<Image>() == null)
                throw new InvalidOperationException("Tabellenkopie oder Vorlagenreferenzen sind unvollständig.");

            var style = new SerializedObject(oldSlider);
            Color background = style.FindProperty("bgColor").colorValue;
            Color passive = style.FindProperty("passiveRowColor").colorValue;
            Color active = style.FindProperty("activeRowColor").colorValue;
            SetColor(root.GetComponent<Image>(), background);
            SetColor(viewport.GetComponent<Image>(), background);
            SetColor(expand.GetComponent<Image>(), passive);
            SetColor(expand.Find("Aktiv").GetComponent<Image>(), active);
            SetColor(template.GetComponent<Image>(), background);
            SetColor(template.transform.Find("Auswahl").GetComponent<Image>(), active);
            foreach (Transform item in header)
            {
                var image = item.GetComponent<Image>();
                if (image == null)
                    throw new InvalidOperationException("Sortierspalte ohne Hintergrund: " + item.name);
                SetColor(image, passive);
            }
            var label = expand.Find("Text")?.GetComponent<TMP_Text>();
            if (label != null)
            {
                Undo.RecordObject(label, "Adertabelle aktualisieren");
                label.text = "Tabelle ein-/ausfahren";
            }
            serialized.FindProperty("slidePanelOnCollapse").boolValue = true;
            serialized.ApplyModifiedProperties();
        }

        private static void SetColor(Image image, Color color)
        {
            Undo.RecordObject(image, "Adertabelle aktualisieren");
            image.color = color;
        }

        private static AderTableRow CreateRow(Transform parent, TMP_FontAsset font)
        {
            var rect = Create("Aderzeile Vorlage", parent);
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = 32;
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.15f, 0.18f, 0.21f);
            var toggle = rect.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = image;
            var selected = Create("Auswahl", rect);
            Stretch(selected, Vector2.zero, Vector2.zero);
            var selectedImage = selected.gameObject.AddComponent<Image>();
            selectedImage.color = new Color(0.1f, 0.42f, 0.7f, 0.8f);
            selectedImage.raycastTarget = false;
            toggle.graphic = selectedImage;
            var values = Create("Werte", rect);
            Stretch(values, Vector2.zero, Vector2.zero);
            var layout = values.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            var row = rect.gameObject.AddComponent<AderTableRow>();
            var data = new SerializedObject(row);
            data.FindProperty("rowToggle").objectReferenceValue = toggle;
            var cells = data.FindProperty("cells");
            cells.arraySize = Columns.Length;
            for (int i = 0; i < Columns.Length; i++)
            {
                var text = Text(Labels[i], values, font, "", 14);
                text.alignment = TextAlignmentOptions.Center;
                text.raycastTarget = false;
                var cell = cells.GetArrayElementAtIndex(i);
                cell.FindPropertyRelative("column").enumValueIndex = (int)Columns[i];
                cell.FindPropertyRelative("text").objectReferenceValue = text;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            return row;
        }

        private static TMP_InputField CreateSearch(Transform parent, TMP_FontAsset font)
        {
            var rect = Create("Suche", parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = Color.white;
            var input = rect.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = image;
            var viewport = Create("Textbereich", rect);
            Stretch(viewport, new Vector2(6, 2), new Vector2(-6, -2));
            viewport.gameObject.AddComponent<RectMask2D>();
            var value = Text("Suchtext", viewport, font, "", 16);
            value.color = Color.black;
            value.alignment = TextAlignmentOptions.MidlineLeft;
            Stretch(value.rectTransform, Vector2.zero, Vector2.zero);
            var placeholder = Text("Platzhalter", viewport, font, "Adern suchen", 16);
            placeholder.color = Color.gray;
            placeholder.alignment = TextAlignmentOptions.MidlineLeft;
            Stretch(placeholder.rectTransform, Vector2.zero, Vector2.zero);
            input.textViewport = viewport;
            input.textComponent = value;
            input.placeholder = placeholder;
            return input;
        }

        private static Toggle CreateExpand(Transform parent, TMP_FontAsset font)
        {
            var rect = Create("Aufklappen", parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.23f, 0.28f, 0.34f);
            var toggle = rect.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = image;
            var check = Create("Aktiv", rect);
            Place(check, 5, -5, 20, 20);
            var mark = check.gameObject.AddComponent<Image>();
            mark.color = new Color(0.1f, 0.65f, 0.9f);
            mark.raycastTarget = false;
            toggle.graphic = mark;
            toggle.isOn = true;
            var text = Text("Text", rect, font, "Tabelle öffnen", 15);
            Stretch(text.rectTransform, new Vector2(30, 0), Vector2.zero);
            text.raycastTarget = false;
            return toggle;
        }

        private static RectTransform Create(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Adertabelle einrichten");
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static TextMeshProUGUI Text(string name, Transform parent, TMP_FontAsset font, string value, int size)
        {
            var rect = Create(name, parent);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.text = value;
            text.color = Color.white;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Ellipsis;
            return text;
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = min;
            rect.offsetMax = max;
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
#endif
