using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace STAR.UI
{
    /// <summary>
    /// Verwaltet mehrere ScrollRect-Contents für verschiedene Tabs
    /// Speichert Scroll-Position pro Tab und wechselt Content beim Tab-Change
    /// 
    /// Verwendung:
    /// 1. Tabs als Toggle Group konfigurieren
    /// 2. Für jedes Tab einen Content (RectTransform) festlegen
    /// 3. TabScrollManager an Panel anhängen
    /// 4. ScrollRect und ToggleGroup referenzieren
    /// </summary>
    public class TabScrollManager : MonoBehaviour
    {
        [SerializeField]
        private ScrollRect scrollRect;

        [SerializeField]
        private ToggleGroup toggleGroup;

        [SerializeField]
        private List<TabContentMapping> tabMappings = new List<TabContentMapping>();

        /// <summary>
        /// Speichert pro Tab die Scroll-Position
        /// </summary>
        private Dictionary<Toggle, Vector2> scrollPositions = new Dictionary<Toggle, Vector2>();

        /// <summary>
        /// Speichert pro Tab den Content
        /// </summary>
        private Dictionary<Toggle, RectTransform> tabContents = new Dictionary<Toggle, RectTransform>();

        /// <summary>
        /// Aktuell aktives Tab
        /// </summary>
        private Toggle currentToggle;

        void Start()
        {
            ValidiereSerialisierteData();
            InitialisiereTabs();
            WechsleZumErstenAktiven();
        }

        /// <summary>
        /// Initialisiert alle Tabs und ihre Contents
        /// </summary>
        private void InitialisiereTabs()
        {
            foreach (var mapping in tabMappings)
            {
                if (mapping.Toggle == null || mapping.Content == null)
                    continue;

                var toggle = mapping.Toggle;
                var content = mapping.Content;

                // Dictionary befüllen
                tabContents[toggle] = content;
                scrollPositions[toggle] = Vector2.zero;

                // Toggle-Listener registrieren
                toggle.onValueChanged.AddListener((isOn) =>
                {
                    if (isOn)
                    {
                        WechsleTab(toggle, content);
                    }
                });
            }
        }

        /// <summary>
        /// Wechselt zu einem anderen Tab und speichert die Scroll-Position des vorherigen
        /// </summary>
        private void WechsleTab(Toggle neuesToggle, RectTransform neuerContent)
        {
            // Scroll-Position des aktuellen Tabs speichern
            if (currentToggle != null && tabContents.ContainsKey(currentToggle))
            {
                scrollPositions[currentToggle] = scrollRect.content.anchoredPosition;
            }

            // Neuen Content setzen
            scrollRect.content = neuerContent;

            // Scroll-Position des neuen Tabs wiederherstellen
            if (scrollPositions.ContainsKey(neuesToggle))
            {
                scrollRect.content.anchoredPosition = scrollPositions[neuesToggle];
            }
            else
            {
                scrollRect.content.anchoredPosition = Vector2.zero;
            }

            // Neu-Layout erzwingen
            //LayoutRebuilder.ForceRebuildLayoutHierarchy(neuerContent);

            currentToggle = neuesToggle;
        }

        /// <summary>
        /// Wechselt zum ersten aktiven Toggle
        /// </summary>
        private void WechsleZumErstenAktiven()
        {
            var toggles = toggleGroup.GetComponentsInChildren<Toggle>();
            foreach (var toggle in toggles)
            {
                if (toggle.isOn && tabContents.ContainsKey(toggle))
                {
                    scrollRect.content = tabContents[toggle];
                    currentToggle = toggle;
                    return;
                }
            }

            // Fallback: Erstes Toggle aktivieren
            if (tabMappings.Count > 0 && tabMappings[0].Toggle != null)
            {
                tabMappings[0].Toggle.isOn = true;
            }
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

            if (toggleGroup == null)
            {
                toggleGroup = GetComponentInChildren<ToggleGroup>();
                if (toggleGroup == null)
                    throw new MissingComponentException("ToggleGroup nicht gefunden!");
            }

            if (tabMappings.Count == 0)
                Debug.LogWarning("TabScrollManager: Keine Tab-Mappings definiert!");
        }

        /// <summary>
        /// Manueller Aufruf zum Hinzufügen eines Tabs zur Laufzeit
        /// </summary>
        public void RegisteriereTab(Toggle toggle, RectTransform content)
        {
            if (toggle == null || content == null)
                return;

            tabContents[toggle] = content;
            scrollPositions[toggle] = Vector2.zero;

            toggle.onValueChanged.AddListener((isOn) =>
            {
                if (isOn)
                {
                    WechsleTab(toggle, content);
                }
            });

            var mapping = new TabContentMapping { Toggle = toggle, Content = content };
            tabMappings.Add(mapping);
        }

        /// <summary>
        /// Gibt die Scroll-Position eines Tabs zurück
        /// </summary>
        public Vector2 HoleScrollPosition(Toggle toggle)
        {
            return scrollPositions.ContainsKey(toggle) ? scrollPositions[toggle] : Vector2.zero;
        }

        /// <summary>
        /// Setzt die Scroll-Position eines Tabs
        /// </summary>
        public void SetzteScrollPosition(Toggle toggle, Vector2 position)
        {
            if (scrollPositions.ContainsKey(toggle))
            {
                scrollPositions[toggle] = position;
                if (currentToggle == toggle)
                {
                    scrollRect.content.anchoredPosition = position;
                }
            }
        }

        /// <summary>
        /// Setzt ein Tab als aktiv
        /// </summary>
        public void AktivierTab(Toggle toggle)
        {
            if (toggle != null)
            {
                toggle.isOn = true;
            }
        }
    }

    /// <summary>
    /// Konfiguriert ein Tab mit seinem Content
    /// </summary>
    [System.Serializable]
    public class TabContentMapping
    {
        public Toggle Toggle;
        public RectTransform Content;
    }
}
