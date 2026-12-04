using System;
using System.Collections.Generic;
using System.Linq;
using AderHighlightingSystem.Models;

namespace AderHighlightingSystem.Repositories
{
    /// <summary>
    /// Repository zur Verwaltung und Filterung von AderModellen
    /// Stellt zentrale Zugriffe auf alle Adern bereit
    /// </summary>
    public class AderRepository
    {
        /// <summary>
        /// Dictionary mit vollständiger Ader-ID als Schlüssel.
        /// </summary>
        private Dictionary<string, AderModel> _adern;

        /// <summary>
        /// Konstruktor mit Initialisierung
        /// </summary>
        public AderRepository()
        {
            _adern = new Dictionary<string, AderModel>(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Laden aller Adern in das Repository
        /// </summary>
        /// <param name="adern">Dictionary mit Ader-ID als Schlüssel</param>
        public void Laden(Dictionary<string, AderModel> adern)
        {
            if (adern == null)
                throw new ArgumentNullException(nameof(adern));

            var geladen = new Dictionary<string, AderModel>(StringComparer.OrdinalIgnoreCase);
            foreach (var eintrag in adern)
            {
                if (eintrag.Value == null || string.IsNullOrWhiteSpace(eintrag.Value.AderId) ||
                    !string.Equals(eintrag.Key, eintrag.Value.AderId, StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("Repository-Schlüssel muss der Ader-ID entsprechen.", nameof(adern));
                geladen.Add(eintrag.Key, eintrag.Value);
            }
            _adern = geladen;
        }

        /// <summary>
        /// Gibt eine Ader anhand ihrer vollständigen ID zurück.
        /// </summary>
        /// <param name="aderId">Ader-ID im Format GUID_Pfad</param>
        /// <returns>AderModel oder null wenn nicht gefunden</returns>
        public AderModel Abrufen(string aderId)
        {
            if (string.IsNullOrWhiteSpace(aderId))
                return null;

            return _adern.TryGetValue(aderId, out var ader) ? ader : null;
        }

        /// <summary>Gibt alle Adern eines Pfads zurück.</summary>
        public List<AderModel> AdernImPfad(string pfad)
        {
            if (string.IsNullOrWhiteSpace(pfad))
                throw new ArgumentException("Pfad darf nicht leer sein.", nameof(pfad));
            return _adern.Values.Where(a => string.Equals(a.Pfad, pfad, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        /// <summary>
        /// Gibt alle Adern zurück
        /// </summary>
        public List<AderModel> AlleAdern()
        {
            return _adern.Values.ToList();
        }

        /// <summary>
        /// Filtert Adern nach zwei Komponenten
        /// - Wenn nur Komponente1 gesetzt: Filter auf Komponente1
        /// - Wenn nur Komponente2 gesetzt: Filter auf Komponente2
        /// - Wenn beide gesetzt: Filter auf beide (AND-Logik)
        /// - Wenn keine gesetzt: Alle Adern
        /// </summary>
        /// <param name="komponente1">Erste Komponente (optional)</param>
        /// <param name="komponente2">Zweite Komponente (optional)</param>
        /// <returns>Gefilterte Liste von AderModellen</returns>
        public List<AderModel> FilterNachKomponenten(int? komponente1 = null, int? komponente2 = null)
        {
            var gefiltert = _adern.Values.AsEnumerable();

            if (komponente1.HasValue)
            {
                gefiltert = gefiltert.Where(a => a.Komponente1 == komponente1.Value);
            }

            if (komponente2.HasValue)
            {
                gefiltert = gefiltert.Where(a => a.Komponente2 == komponente2.Value);
            }

            return gefiltert.ToList();
        }

        /// <summary>
        /// Filtert Adern nach einem einzelnen Signal
        /// </summary>
        public List<AderModel> FilterNachSignal(string signal)
        {
            if (string.IsNullOrWhiteSpace(signal))
                return AlleAdern();

            return _adern.Values
                .Where(a => a.Signal.Equals(signal, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        /// <summary>
        /// Filtert Adern nach Querschnitt
        /// </summary>
        public List<AderModel> FilterNachQuerschnitt(double querschnitt)
        {
            return _adern.Values
                .Where(a => a.Querschnitt.HasValue && Math.Abs(a.Querschnitt.Value - querschnitt) < 0.001)
                .ToList();
        }

        /// <summary>
        /// Sucht Adern nach Bezeichnung (Wildcard-Suche)
        /// </summary>
        public List<AderModel> SuchNachBezeichnung(string suchbegriff)
        {
            if (string.IsNullOrWhiteSpace(suchbegriff))
                return AlleAdern();

            return _adern.Values
                .Where(a => a.Bezeichnung.Contains(suchbegriff, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        /// <summary>
        /// Gibt eine Liste aller verfügbaren Pfade zurück
        /// </summary>
        public List<string> AlleVerfügbarenPfade()
        {
            return _adern.Values.Select(a => a.Pfad).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>
        /// Gibt eine Liste aller eindeutigen Komponente1-Werte zurück
        /// </summary>
        public List<int> AlleVerfügbarenKomponente1()
        {
            return _adern.Values
                .Select(a => a.Komponente1)
                .Distinct()
                .OrderBy(k => k)
                .ToList();
        }

        /// <summary>
        /// Gibt eine Liste aller eindeutigen Komponente2-Werte zurück
        /// </summary>
        public List<int> AlleVerfügbarenKomponente2()
        {
            return _adern.Values
                .Select(a => a.Komponente2)
                .Distinct()
                .OrderBy(k => k)
                .ToList();
        }

        /// <summary>
        /// Zählt die Anzahl der Adern
        /// </summary>
        public int AnzahlAdern()
        {
            return _adern.Count;
        }

        /// <summary>
        /// Prüft ob der Repository Daten enthält
        /// </summary>
        public bool IstLeer()
        {
            return _adern.Count == 0;
        }

        /// <summary>
        /// Addiert eine neue Ader zum Repository
        /// </summary>
        public void Hinzufügen(AderModel ader)
        {
            if (ader == null)
                throw new ArgumentNullException(nameof(ader));

            if (string.IsNullOrWhiteSpace(ader.Pfad))
                throw new ArgumentException("Pfad der Ader darf nicht leer sein");

            if (string.IsNullOrWhiteSpace(ader.AderId))
                throw new ArgumentException("Ader-ID darf nicht leer sein");

            if (_adern.ContainsKey(ader.AderId))
                throw new InvalidOperationException($"Ader mit ID '{ader.AderId}' existiert bereits");

            _adern.Add(ader.AderId, ader);
        }

        /// <summary>
        /// Entfernt eine einzelne Ader anhand ihrer vollständigen ID.
        /// </summary>
        public bool Entfernen(string aderId)
        {
            if (string.IsNullOrWhiteSpace(aderId))
                return false;

            return _adern.Remove(aderId);
        }

        /// <summary>
        /// Löscht alle Adern
        /// </summary>
        public void Löschen()
        {
            _adern.Clear();
        }

        /// <summary>
        /// Generiert ein Report über alle Adern
        /// </summary>
        public string GenerierReport()
        {
            if (IstLeer())
                return "Repository ist leer";

            var report = new System.Text.StringBuilder();
            report.AppendLine($"=== Ader-Repository Report ===");
            report.AppendLine($"Anzahl Adern: {AnzahlAdern()}");
            report.AppendLine($"Verfügbare Pfade: {string.Join(", ", AlleVerfügbarenPfade())}");
            report.AppendLine($"Komponente1 Werte: {string.Join(", ", AlleVerfügbarenKomponente1())}");
            report.AppendLine($"Komponente2 Werte: {string.Join(", ", AlleVerfügbarenKomponente2())}");
            report.AppendLine();

            foreach (var ader in AlleAdern().OrderBy(a => a.Pfad))
            {
                report.AppendLine($"  {ader}");
            }

            return report.ToString();
        }
    }
}
