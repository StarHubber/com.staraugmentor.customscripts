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
        [SerializeField]
        private TextAsset csvDatei;

        private AderRepository repository;
        private Dictionary<string, AderModel> alleAdern;
        private DiagramAderCatalog katalog;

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
                alleAdern = geladeneAdern;
                katalog = importer.Katalog;
                repository = neuesRepository;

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
                gefiltert = new List<AderModel>();
                foreach (var ader in katalog.ZwischenKomponenten(ersteKomponente, zweiteKomponente))
                {
                    var model = repository.Abrufen(ader.Id);
                    if (model == null)
                        throw new InvalidOperationException($"Ader '{ader.Id}' fehlt im Repository.");
                    gefiltert.Add(model);
                }
            }
            catch (ArgumentException ex)
            {
                Debug.LogError($"[AderHighlighting] Komponentenfilter fehlgeschlagen: {ex.Message}");
                return;
            }
            FilterChanged?.Invoke(gefiltert);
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

            var ader = repository.Abrufen(aderId);
            if (ader == null)
            {
                Debug.LogWarning($"[AderHighlighting] Ader nicht gefunden: {aderId}");
                return;
            }

            Debug.Log($"[AderHighlighting] Ader ausgewählt: {ader.AderId}");

            AderSelected?.Invoke(ader);
        }

        /// <summary>
        /// Deselektiert aktuelle Ader (Reset Highlighting)
        /// </summary>
        public void DeselectAeder()
        {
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
