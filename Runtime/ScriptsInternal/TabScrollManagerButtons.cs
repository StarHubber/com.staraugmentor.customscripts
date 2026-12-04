using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace STAR.UI
{
    /// <summary>
    /// TabScrollManager für Button-basierte Tabs (ohne Toggle Group)
    /// Speichert Scroll-Position pro Tab und wechselt Content beim Button-Click
    /// 
    /// Verwendung:
    /// 1. Tabs als normale Buttons konfigurieren
    /// 2. Für jedes Tab einen Content (RectTransform) festlegen
    /// 3. TabScrollManagerButtons an Panel anhängen
    /// 4. ScrollRect und Button-Liste konfigurieren
    /// </summary>
    public class TabScrollManagerButtons : MonoBehaviour
    {
        [SerializeField]
        private ScrollRect scrollRect;

        [SerializeField]
        private List<TabButtonMapping> tabMappings = new List<TabButtonMapping>();

        /// <summary>
        /// Speichert pro Tab die Scroll-Position
        /// </summary>
        private Dictionary<Button, Vector2> scrollPositions = new Dictionary<Button, Vector2>();

        /// <summary>
        /// Speichert pro Tab den Content
        /// </summary>
        private Dictionary<Button, RectTransform> tabContents = new Dictionary<Button, RectTransform>();

        /// <summary>
        /// Aktuell aktiver Button
        /// </summary>
        private Button currentButton;

        /// <summary>
        /// Visual-Feedback für aktive Buttons
        /// </summary>
        private Image currentButtonImage;

        [SerializeField]
        private Color activeButtonColor = new Color(1f, 1f, 1f, 1f);

        [SerializeField]
        private Color inactiveButtonColor = new Color(0.8f, 0.8f, 0.8f, 0.6f);

        void Start()
        {
            ValidiereSerialisierteData();
            InitialisiereTabs();
            if (tabMappings.Count > 0)
            {
                AktivierTab(tabMappings[0].Button);
            }
        }

        /// <summary>
        /// Initialisiert alle Tabs und ihre Contents
        /// </summary>
        private void InitialisiereTabs()
        {
            foreach (var mapping in tabMappings)
            {
                if (mapping.Button == null || mapping.Content == null)
                    continue;

                var button = mapping.Button;
                var content = mapping.Content;

                // Dictionary befüllen
                tabContents[button] = content;
                scrollPositions[button] = Vector2.zero;

                // Button-Listener registrieren
                button.onClick.AddListener(() =>
                {
                    AktivierTab(button, content);
                });

                // Visual-Feedback vorbereiten
                var image = button.GetComponent<Image>();
                if (image == null)
                {
                    image = button.gameObject.AddComponent<Image>();
                }
            }
        }

        /// <summary>
        /// Aktiviert einen Button und wechselt den Content
        /// </summary>
        public void AktivierTab(Button button, RectTransform content = null)
        {
            if (button == null)
                return;

            // Content ermitteln
            if (content == null)
            {
                if (!tabContents.ContainsKey(button))
                    return;
                content = tabContents[button];
            }

            // Scroll-Position des aktuellen Buttons speichern
            if (currentButton != null && tabContents.ContainsKey(currentButton))
            {
                scrollPositions[currentButton] = scrollRect.content.anchoredPosition;

                // Visuell: aktuellen Button deaktivieren
                var currentImage = currentButton.GetComponent<Image>();
                if (currentImage != null)
                {
                    currentImage.color = inactiveButtonColor;
                }
            }

            // Neuen Content setzen
            scrollRect.content = content;

            // Scroll-Position des neuen Buttons wiederherstellen
            if (scrollPositions.ContainsKey(button))
            {
                scrollRect.content.anchoredPosition = scrollPositions[button];
            }
            else
            {
                scrollRect.content.anchoredPosition = Vector2.zero;
            }

            // Neu-Layout erzwingen
            //LayoutRebuilder.ForceRebuildLayoutHierarchy(content);

            // Visuell: neuen Button aktivieren
            var image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = activeButtonColor;
            }

            currentButton = button;
        }

        /// <summary>
        /// Validiert, dass alle erforderlichen Referenzen gesetzt sind
        /// </summary>
        private void ValidiereSerialisierteData()
        {
            if (scrollRect == null)
            {
                scrollRect = GetComponent<ScrollRect>();
                if (scrollRect == null)
                    throw new MissingComponentException("ScrollRect nicht gefunden!");
            }

            if (tabMappings.Count == 0)
                Debug.LogWarning("TabScrollManagerButtons: Keine Tab-Mappings definiert!");
        }

        /// <summary>
        /// Manueller Aufruf zum Hinzufügen eines Tabs zur Laufzeit
        /// </summary>
        public void RegisteriereTab(Button button, RectTransform content)
        {
            if (button == null || content == null)
                return;

            tabContents[button] = content;
            scrollPositions[button] = Vector2.zero;

            button.onClick.AddListener(() =>
            {
                AktivierTab(button, content);
            });

            var mapping = new TabButtonMapping { Button = button, Content = content };
            tabMappings.Add(mapping);
        }

        /// <summary>
        /// Gibt die Scroll-Position eines Tabs zurück
        /// </summary>
        public Vector2 HoleScrollPosition(Button button)
        {
            return scrollPositions.ContainsKey(button) ? scrollPositions[button] : Vector2.zero;
        }

        /// <summary>
        /// Setzt die Scroll-Position eines Tabs
        /// </summary>
        public void SetzteScrollPosition(Button button, Vector2 position)
        {
            if (scrollPositions.ContainsKey(button))
            {
                scrollPositions[button] = position;
                if (currentButton == button)
                {
                    scrollRect.content.anchoredPosition = position;
                }
            }
        }
    }

    /// <summary>
    /// Konfiguriert ein Tab-Button mit seinem Content
    /// </summary>
    [System.Serializable]
    public class TabButtonMapping
    {
        public Button Button;
        public RectTransform Content;
    }
}
