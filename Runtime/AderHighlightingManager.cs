using UnityEngine;
using System;
using System.Collections.Generic;
using AderHighlightingSystem.Models;
using AderHighlightingSystem.Repositories;
using AderHighlightingSystem.Services;
using StarCooperation;

namespace AderHighlightingSystem.Unity
{
    /// <summary>
    /// Unity3D Manager für das Ader-Highlighting System
    /// Plattformunabhängig: Windows, Mac, Linux, iOS, Android, WebGL
    /// 
    /// Verwendung:
    /// 1. Datei in Szene platzieren
    /// 2. CSV als TextAsset im Inspector zuweisen
    /// 3. Start() wird automatisch aufgerufen
    /// </summary>
    public class AderHighlightingManager : MonoBehaviour
    {
        [Serializable]
        private class AderHighlighterZuordnung
        {
            [UnityEngine.Tooltip("Vollständige Ader-ID aus der CSV (GUID_Pfad).")]
            public string aderId;
            public ModelHighlighter highlighter;
        }

        [SerializeField]
        private TextAsset csvDatei;
        [SerializeField]
        private List<AderHighlighterZuordnung> highlighterZuordnungen = new List<AderHighlighterZuordnung>();
        [SerializeField, UnityEngine.Tooltip("Optional: Pfade während der Aderauswahl isolieren.")]
        private Transform pfadeContainer;

        private AderRepository repository;
        private Dictionary<string, AderModel> alleAdern;
        private DiagramAderCatalog katalog;
        private readonly Dictionary<string, ModelHighlighter> highlighterNachAder =
            new Dictionary<string, ModelHighlighter>(StringComparer.OrdinalIgnoreCase);
        private ModelHighlighter eigenerAktiverHighlighter;
        private readonly Dictionary<GameObject, bool> sichtbarkeitVorAuswahl = new Dictionary<GameObject, bool>();

        public bool IsLoaded => repository != null && katalog != null;

        // Events für UI-Integration
        public delegate void OnAeraLoaded(int anzahl);
        public event OnAeraLoaded AeraLoaded;

        public delegate void OnFilterChanged(List<AderModel> gefiltert);
        public event OnFilterChanged FilterChanged;

        public delegate void OnAderSelected(AderModel ader);
        public event OnAderSelected AderSelected;

        /// <summary>
        /// Initialisiert das System beim Start
        /// </summary>
        void Start()
        {
            LoadAeraData();
        }

        /// <summary>
        /// Lädt Ader-Daten aus der CSV-Datei (Dynamischer Schaltplan Format)
        /// </summary>
        public void LoadAeraData()
        {
            try
            {
                if (csvDatei == null)
                    throw new AderImportException("CSV-TextAsset ist nicht im Inspector zugewiesen.");
                var importer = new AderDataImporter();
                var geladeneAdern = importer.ImportAusText(csvDatei.text);
                var neuesRepository = new AderRepository();
                neuesRepository.Laden(geladeneAdern);
                DeselectAeder();
                alleAdern = geladeneAdern;
                katalog = importer.Katalog;
                repository = neuesRepository;
                ZuordnungenInitialisieren();

                Debug.Log($"[AderHighlighting] ✓ {alleAdern.Count} Adern geladen");

                // Event auslösen
                AeraLoaded?.Invoke(alleAdern.Count);
            }
            catch (AderImportException ex)
            {
                Debug.LogError($"[AderHighlighting] ✗ Import-Fehler: {ex.Message}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AderHighlighting] ✗ Fehler: {ex.Message}");
            }
        }

        /// <summary>
        /// Filtert nach Pfadbuchstaben-Indizes. Für Diagrammkomponenten
        /// FilterNachKomponentennamen verwenden.
        /// </summary>
        /// <param name="komponente1">Erste Komponente (optional)</param>
        /// <param name="komponente2">Zweite Komponente (optional)</param>
        public void FilterNachKomponenten(int? komponente1 = null, int? komponente2 = null)
        {
            if (repository == null)
            {
                Debug.LogError("[AderHighlighting] Repository nicht initialisiert");
                return;
            }

            var gefiltert = repository.FilterNachKomponenten(komponente1, komponente2);
            Debug.Log($"[AderHighlighting] Filter angewendet: {gefiltert.Count} Adern gefunden");

            FilterChanged?.Invoke(gefiltert);
        }

        /// <summary>Filtert direkte und über gemeinsame Z-Stecker verbundene Adern.</summary>
        public void FilterNachKomponentennamen(string ersteKomponente, string zweiteKomponente)
        {
            if (repository == null || katalog == null)
            {
                Debug.LogError("[AderHighlighting] Repository nicht initialisiert");
                return;
            }

            List<AderModel> gefiltert;
            try
            {
                gefiltert = GetAdernZwischenKomponenten(ersteKomponente, zweiteKomponente);
            }
            catch (ArgumentException ex)
            {
                Debug.LogError($"[AderHighlighting] Komponentenfilter fehlgeschlagen: {ex.Message}");
                return;
            }
            FilterChanged?.Invoke(gefiltert);
        }

        public List<AderModel> GetAdernZwischenKomponenten(string ersteKomponente, string zweiteKomponente)
        {
            if (!IsLoaded)
                throw new InvalidOperationException("Aderdaten sind nicht geladen.");

            var result = new List<AderModel>();
            foreach (var ader in katalog.ZwischenKomponenten(ersteKomponente, zweiteKomponente))
            {
                var model = repository.Abrufen(ader.Id);
                if (model == null)
                    throw new InvalidOperationException($"Ader '{ader.Id}' fehlt im Repository.");
                result.Add(model);
            }
            return result;
        }

        /// <summary>
        /// Wählt eine einzelne Ader anhand ihrer vollständigen ID aus.
        /// </summary>
        public void SelectAder(string aderId)
        {
            if (repository == null)
            {
                Debug.LogError("[AderHighlighting] Repository nicht initialisiert");
                return;
            }

            if (string.IsNullOrWhiteSpace(aderId))
            {
                Debug.LogWarning("[AderHighlighting] Ader-ID fehlt.", this);
                return;
            }
            var ader = repository.Abrufen(aderId.Trim());
            if (ader == null)
            {
                Debug.LogWarning($"[AderHighlighting] Ader nicht gefunden: {aderId}");
                return;
            }

            DeselectAeder();
            if (highlighterNachAder.TryGetValue(ader.AderId, out var highlighter))
            {
                if (highlighter == null)
                    Debug.LogWarning($"[AderHighlighting] Highlighter für '{ader.AderId}' ist nicht mehr vorhanden.", this);
                else if (!highlighter.isActiveAndEnabled || !highlighter.IsInitialized)
                    Debug.LogWarning($"[AderHighlighting] Highlighter für '{ader.AderId}' ist nicht aktiv oder noch nicht initialisiert.", highlighter);
                else if (highlighter.highlightMat == null || highlighter.modelParts == null ||
                         highlighter.modelParts.Count == 0 || highlighter.modelParts.Exists(part => part == null))
                    Debug.LogWarning($"[AderHighlighting] Highlighter für '{ader.AderId}' benötigt ein Highlight-Material und gültige Model Parts.", highlighter);
                else if (highlighter.isHighlighted)
                    Debug.LogWarning($"[AderHighlighting] Highlighter für '{ader.AderId}' ist bereits anderweitig aktiviert und wird nicht übernommen.", highlighter);
                else
                {
                    eigenerAktiverHighlighter = highlighter;
                    bool abgeschlossen = false;
                    try
                    {
                        PfadeIsolieren(highlighter);
                        highlighter.Highlight(true);
                        abgeschlossen = true;
                    }
                    finally
                    {
                        if (!abgeschlossen)
                        {
                            eigenerAktiverHighlighter = null;
                            SichtbarkeitWiederherstellen();
                        }
                    }
                }
            }
            else
                Debug.LogWarning($"[AderHighlighting] Kein Highlighter für Ader '{ader.AderId}' zugeordnet.", this);

            Debug.Log($"[AderHighlighting] Ader ausgewählt: {ader.AderId}");

            AderSelected?.Invoke(ader);
        }

        /// <summary>
        /// Deselektiert aktuelle Ader (Reset Highlighting)
        /// </summary>
        public void DeselectAeder()
        {
            var highlighter = eigenerAktiverHighlighter;
            eigenerAktiverHighlighter = null;
            try
            {
                if (highlighter != null && highlighter.isHighlighted)
                    highlighter.Highlight(false);
            }
            finally
            {
                SichtbarkeitWiederherstellen();
            }

            if (repository == null) return;

            foreach (var ader in repository.AlleAdern())
            {
                if (ader.Highlighter.IstHervorgehoben)
                {
                    ader.Highlighter.ResetHighlight();
                }
            }

            Debug.Log("[AderHighlighting] Highlighting zurückgesetzt");
        }

        private void PfadeIsolieren(ModelHighlighter highlighter)
        {
            if (pfadeContainer == null) return;
            if (pfadeContainer.parent != null && !pfadeContainer.parent.gameObject.activeInHierarchy)
            {
                Debug.LogWarning("[AderHighlighting] Übergeordnete Modellhierarchie ist inaktiv; Pfade können nicht isoliert werden.", pfadeContainer);
                return;
            }
            if (transform.IsChildOf(pfadeContainer) || highlighter.transform.IsChildOf(pfadeContainer))
            {
                Debug.LogWarning("[AderHighlighting] Manager und Highlighter müssen außerhalb des Pfade-Containers liegen; Pfade werden nicht isoliert.", highlighter);
                return;
            }
            foreach (var part in highlighter.modelParts)
            {
                if (part.transform == pfadeContainer || !part.transform.IsChildOf(pfadeContainer))
                {
                    Debug.LogWarning("[AderHighlighting] Model Parts müssen innerhalb des Pfade-Containers liegen; Pfade werden nicht isoliert.", highlighter);
                    return;
                }
            }

            var selected = new HashSet<Transform>();
            foreach (var part in highlighter.modelParts)
                selected.Add(part.transform);
            foreach (var transform in pfadeContainer.GetComponentsInChildren<Transform>(true))
                sichtbarkeitVorAuswahl.Add(transform.gameObject, transform.gameObject.activeSelf);

            pfadeContainer.gameObject.SetActive(true);
            PfadZweigeIsolieren(pfadeContainer, selected);
        }

        private static void PfadZweigeIsolieren(Transform parent, HashSet<Transform> selected)
        {
            foreach (Transform child in parent)
            {
                bool containsSelected = false;
                foreach (var part in selected)
                    if (part.IsChildOf(child))
                    {
                        containsSelected = true;
                        break;
                    }
                child.gameObject.SetActive(containsSelected);
                if (containsSelected && !selected.Contains(child))
                    PfadZweigeIsolieren(child, selected);
            }
        }

        private void SichtbarkeitWiederherstellen()
        {
            foreach (var entry in sichtbarkeitVorAuswahl)
                if (entry.Key != null)
                    entry.Key.SetActive(entry.Value);
            sichtbarkeitVorAuswahl.Clear();
        }

        private void ZuordnungenInitialisieren()
        {
            highlighterNachAder.Clear();
            var doppelteIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var zuordnung in highlighterZuordnungen)
            {
                if (zuordnung == null || string.IsNullOrWhiteSpace(zuordnung.aderId) || zuordnung.highlighter == null)
                {
                    Debug.LogError("[AderHighlighting] Jede Highlighter-Zuordnung benötigt eine Ader-ID und einen ModelHighlighter.", this);
                    continue;
                }
                string id = zuordnung.aderId.Trim();
                if (repository.Abrufen(id) == null)
                {
                    Debug.LogError($"[AderHighlighting] Zugeordnete Ader-ID '{id}' existiert nicht in der CSV.", this);
                    continue;
                }
                if (doppelteIds.Contains(id) || highlighterNachAder.ContainsKey(id))
                {
                    highlighterNachAder.Remove(id);
                    doppelteIds.Add(id);
                    Debug.LogError($"[AderHighlighting] Ader-ID '{id}' ist mehrfach zugeordnet; alle Zuordnungen dieser ID werden ignoriert.", this);
                    continue;
                }
                highlighterNachAder.Add(id, zuordnung.highlighter);
            }
        }

        private void OnDisable()
        {
            DeselectAeder();
        }

        /// <summary>
        /// Gibt verfügbare Optionen für UI-Komponenten zurück
        /// </summary>
        public List<int> GetVerfügbareKomponente1Werte()
        {
            return repository?.AlleVerfügbarenKomponente1() ?? new List<int>();
        }

        public List<int> GetVerfügbareKomponente2Werte()
        {
            return repository?.AlleVerfügbarenKomponente2() ?? new List<int>();
        }

        public List<string> GetVerfügbarePfade()
        {
            return repository?.AlleVerfügbarenPfade() ?? new List<string>();
        }

        /// <summary>
        /// Gibt alle Adern zurück
        /// </summary>
        public List<AderModel> GetAlleAdern()
        {
            return repository?.AlleAdern() ?? new List<AderModel>();
        }

        /// <summary>
        /// Gibt eine spezifische Ader zurück
        /// </summary>
        public AderModel GetAder(string aderId)
        {
            return repository?.Abrufen(aderId);
        }

        public List<AderModel> GetAdernImPfad(string pfad)
        {
            if (repository == null)
            {
                Debug.LogError("[AderHighlighting] Repository nicht initialisiert");
                return new List<AderModel>();
            }
            return repository.AdernImPfad(pfad);
        }

        /// <summary>
        /// Gibt ein Report über alle Adern aus
        /// </summary>
        public void PrintReport()
        {
            if (repository == null)
            {
                Debug.LogError("[AderHighlighting] Repository nicht initialisiert");
                return;
            }

            var report = repository.GenerierReport();
            Debug.Log("[AderHighlighting] Report:\n" + report);
        }
    }
}
