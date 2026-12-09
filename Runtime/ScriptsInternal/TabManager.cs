using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace STAR.UI
{
    /// <summary>
    /// Verwaltet mehrere ScrollRects für verschiedene Tabs
    /// Schaltet ScrollRects ein/aus je nach aktivem Tab
    /// 
    /// Verwendung:
    /// 1. Script auf Panel mit mehreren ScrollRects und Tabs platzieren
    /// 2. ScrollRects und Toggles im Inspector zuweisen
    /// 3. Fertig!
    /// </summary>
    public class TabManager : MonoBehaviour
    {
        [SerializeField]
        private ScrollRect[] scrollRects;

        [SerializeField]
        private Toggle[] tabs;

        [SerializeField]
        private bool debugLog = false;

        void Start()
        {
            ValidiereDaten();
            InitialisiereTabs();
            AktivierErstesTab();
        }

        /// <summary>
        /// Validiert dass Arrays gleich lang sind
        /// </summary>
        private void ValidiereDaten()
        {
            if (scrollRects == null || scrollRects.Length == 0)
            {
                Debug.LogError("TabManager: ScrollRects nicht zugewiesen!");
                return;
            }

            if (tabs == null || tabs.Length == 0)
            {
                Debug.LogError("TabManager: Tabs nicht zugewiesen!");
                return;
            }

            if (scrollRects.Length != tabs.Length)
            {
                Debug.LogWarning($"TabManager: Unterschiedliche Anzahl! ScrollRects: {scrollRects.Length}, Tabs: {tabs.Length}");
            }
        }

        /// <summary>
        /// Registriert Listener für alle Tabs
        /// </summary>
        private void InitialisiereTabs()
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i; // Closure-Fix für Lambda
                tabs[i].onValueChanged.AddListener((isOn) =>
                {
                    if (isOn)
                    {
                        WechsleZuTab(index);
                    }
                });
            }
        }

        /// <summary>
        /// Aktiviert Tab mit gegebenem Index
        /// </summary>
        private void WechsleZuTab(int index)
        {
            if (index < 0 || index >= scrollRects.Length)
            {
                Debug.LogError($"TabManager: Index {index} außerhalb des Bereichs!");
                return;
            }

            // Alle ScrollRects deaktivieren
            for (int i = 0; i < scrollRects.Length; i++)
            {
                scrollRects[i].gameObject.SetActive(i == index);
            }

            if (debugLog)
            {
                Debug.Log($"[TabManager] ✓ Wechsel zu Tab {index} ({tabs[index].name})");
            }
        }

        /// <summary>
        /// Aktiviert das erste Tab (falls noch nicht aktiv)
        /// </summary>
        private void AktivierErstesTab()
        {
            // Suche nach erstem aktiven Toggle
            bool gefunden = false;
            for (int i = 0; i < tabs.Length; i++)
            {
                if (tabs[i].isOn)
                {
                    WechsleZuTab(i);
                    gefunden = true;
                    break;
                }
            }

            // Falls keins aktiv: Erstes aktivieren
            if (!gefunden && tabs.Length > 0)
            {
                tabs[0].isOn = true;
            }
        }

        /// <summary>
        /// Manuell zu Tab wechseln (z.B. von Button)
        /// </summary>
        public void WechsleTab(int index)
        {
            if (index >= 0 && index < tabs.Length)
            {
                tabs[index].isOn = true;
            }
        }

        /// <summary>
        /// Gibt aktuell aktives Tab-Index zurück
        /// </summary>
        public int HoleAktivesTabIndex()
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                if (tabs[i].isOn)
                    return i;
            }
            return -1;
        }

        /// <summary>
        /// Debug-Helper: Zeigt alle Tabs
        /// </summary>
        public void DebugTabs()
        {
            Debug.Log($"[TabManager] Registrierte Tabs: {tabs.Length}");
            for (int i = 0; i < tabs.Length; i++)
            {
                Debug.Log($"  Tab {i}: {tabs[i].name} (Aktiv: {tabs[i].isOn}) → ScrollRect: {scrollRects[i].name}");
            }
        }
    }
}
