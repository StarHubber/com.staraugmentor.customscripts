using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using AderHighlightingSystem.Models;
using StarCooperation;

namespace AderHighlightingSystem.Services
{
    /// <summary>Importiert jede CSV-Zeile als einzelne Ader mit stabiler Ader-ID.</summary>
    public class AderDataImporter
    {
        /// <summary>Der Katalog des letzten erfolgreichen Imports, einschließlich Pfad- und Komponentenfilter.</summary>
        public DiagramAderCatalog Katalog { get; private set; }

        public Dictionary<string, AderModel> ImportAusCSV(string dateipfad)
        {
            if (string.IsNullOrWhiteSpace(dateipfad))
                throw new AderImportException("Dateipfad darf nicht leer sein.");
            try
            {
                return ImportAusText(File.ReadAllText(dateipfad, Encoding.UTF8));
            }
            catch (IOException ex)
            {
                throw new AderImportException($"CSV-Datei '{dateipfad}' konnte nicht gelesen werden: {ex.Message}", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new AderImportException($"Kein Zugriff auf CSV-Datei '{dateipfad}': {ex.Message}", ex);
            }
        }

        /// <summary>Importiert CSV-Inhalt, z. B. aus einem Unity-TextAsset.</summary>
        public Dictionary<string, AderModel> ImportAusText(string csv)
        {
            DiagramAderCatalog katalog;
            try
            {
                katalog = DiagramAderCatalog.AusCsv(csv);
            }
            catch (FormatException ex)
            {
                throw new AderImportException("Ungültige Ader-CSV: " + ex.Message, ex);
            }

            var adern = new Dictionary<string, AderModel>(StringComparer.OrdinalIgnoreCase);
            foreach (var zeile in katalog.AlleAdern)
            {
                double? querschnitt = ParseQuerschnitt(zeile.Querschnitt, zeile.Id);
                var ader = new AderModel
                {
                    AderId = zeile.Id,
                    Id = Guid.Parse(zeile.Id.Substring(0, zeile.Id.LastIndexOf('_'))),
                    Pfad = zeile.Pfad,
                    NameVonKomponente = zeile.NameVon,
                    VonKomponente = zeile.VonKomponente,
                    VonStecker = zeile.VonStecker,
                    VonPIN = zeile.VonPin,
                    Trennstelle = zeile.Trennstelle,
                    TrennstelePIN = zeile.TrennstellePin,
                    ZuStecker = zeile.ZuStecker,
                    ZuPIN = zeile.ZuPin,
                    ZuKomponente = zeile.ZuKomponente,
                    NameZuKomponente = zeile.NameZu,
                    Signal = zeile.Signal,
                    Querschnitt = querschnitt,
                    Farbe = zeile.Farbe,
                    Terminal = zeile.Terminal,
                    Komponente1 = PfadIndex(zeile.Pfad, 0),
                    Komponente2 = PfadIndex(zeile.Pfad, 1),
                    Bezeichnung = $"{zeile.Pfad} | {zeile.Signal} | {zeile.VonKomponente} -> {zeile.ZuKomponente}"
                };
                ader.Validieren();
                adern.Add(ader.AderId, ader);
            }

            Katalog = katalog;
            return adern;
        }

        private static double? ParseQuerschnitt(string wert, string aderId)
        {
            if (string.IsNullOrWhiteSpace(wert))
                return null;
            if (!double.TryParse(wert.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture, out double result) ||
                double.IsNaN(result) || double.IsInfinity(result) || result <= 0)
                throw new AderImportException($"Ungültiger Querschnitt '{wert}' für Ader '{aderId}'.");
            return result;
        }

        private static int PfadIndex(string pfad, int index)
        {
            if (index >= pfad.Length) return 0;
            char buchstabe = char.ToUpperInvariant(pfad[index]);
            return buchstabe >= 'A' && buchstabe <= 'Z' ? buchstabe - 'A' + 1 : 0;
        }
    }
}
