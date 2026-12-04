using System;
using System.Collections.Generic;

namespace AderHighlightingSystem.Models
{
    /// <summary>
    /// Datenmodell für eine Ader (basierend auf "Dynamischer Schaltplan" Tabelle)
    /// Repräsentiert eine einzelne Ader mit ihren Eigenschaften, Geometrien und Highlighting-Verhalten
    /// </summary>
    public class AderModel
    {
        /// <summary>
        /// Eindeutige ID der Ader (GUID)
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Vollständige Ader-ID aus der CSV (GUID_Pfad).
        /// </summary>
        public string AderId { get; set; }

        /// <summary>
        /// Pfadbezeichnung; mehrere Adern können denselben Pfad haben.
        /// </summary>
        public string Pfad { get; set; }

        /// <summary>
        /// Signalname (z.B. "LIN 7", "CAN 1 H", "GND")
        /// </summary>
        public string Signal { get; set; }

        /// <summary>
        /// Von Komponente (z.B. "A19", "A18", "A10b")
        /// </summary>
        public string VonKomponente { get; set; }

        /// <summary>
        /// Name der Von Komponente (z.B. "Multifunction steering wheel control unit")
        /// </summary>
        public string NameVonKomponente { get; set; }

        /// <summary>
        /// Zu Komponente (z.B. "A1", "A152", "A157")
        /// </summary>
        public string ZuKomponente { get; set; }

        /// <summary>
        /// Name der Zu Komponente (z.B. "Instrument cluster control unit (ICUC)")
        /// </summary>
        public string NameZuKomponente { get; set; }

        /// <summary>
        /// Von Stecker (z.B. "A19.X1.4", "A18.X1.18")
        /// </summary>
        public string VonStecker { get; set; }

        /// <summary>
        /// Von PIN (z.B. "2", "3", "4")
        /// </summary>
        public string VonPIN { get; set; }

        /// <summary>
        /// Zu Stecker (z.B. "A1.X1.18", "A152.X15.8")
        /// </summary>
        public string ZuStecker { get; set; }

        /// <summary>
        /// Zu PIN (z.B. "16", "17", "1")
        /// </summary>
        public string ZuPIN { get; set; }

        /// <summary>
        /// Trennstelle (z.B. "X122.6", "X52.40")
        /// </summary>
        public string Trennstelle { get; set; }

        /// <summary>
        /// Trennstelle Pin (z.B. "2", "3", "7")
        /// </summary>
        public string TrennstelePIN { get; set; }

        /// <summary>
        /// Terminal (z.B. "1", "2")
        /// </summary>
        public string Terminal { get; set; }

        /// <summary>
        /// Querschnittsfläche in Quadratmillimeter (z.B. 0.5, 0.75, 1.5)
        /// </summary>
        public double? Querschnitt { get; set; }

        /// <summary>
        /// Farbe der Ader (Farbkürzel wie "VT", "BNGY", "RD" oder Hex wie "#FF0000")
        /// </summary>
        public string Farbe { get; set; }

        /// <summary>
        /// Veralteter Pfadbuchstabenindex; nicht die ID einer Diagrammkomponente.
        /// </summary>
        public int Komponente1 { get; set; }

        /// <summary>
        /// Veralteter Pfadbuchstabenindex; nicht die ID einer Diagrammkomponente.
        /// </summary>
        public int Komponente2 { get; set; }

        /// <summary>
        /// Eindeutige Bezeichnung der Ader
        /// </summary>
        public string Bezeichnung { get; set; }

        /// <summary>
        /// Zusätzliche Metadaten/Eigenschaften
        /// </summary>
        public Dictionary<string, object> Metadaten { get; set; }

        /// <summary>
        /// Liste der Geometrien, die diese Ader darstellen
        /// Eine Ader kann aus mehreren geometrischen Objekten bestehen
        /// </summary>
        public List<Geometrie> GeometrieListe { get; set; }

        /// <summary>
        /// Der zugehörige Highlighter für diese Ader
        /// Verwaltet die farbliche Hervorhebung der Geometrien
        /// </summary>
        public Highlighter Highlighter { get; set; }

        /// <summary>
        /// Erstellungsdatum
        /// </summary>
        public DateTime ErstelrtAm { get; set; }

        /// <summary>
        /// Letztes Änderungsdatum
        /// </summary>
        public DateTime GeändertAm { get; set; }

        /// <summary>
        /// Ist die Ader aktiv/sichtbar?
        /// </summary>
        public bool IstAktiv { get; set; }

        public AderModel()
        {
            Id = Guid.NewGuid();
            GeometrieListe = new List<Geometrie>();
            Highlighter = new Highlighter();
            Metadaten = new Dictionary<string, object>();
            Farbe = "#808080"; // Standard: Grau
            ErstelrtAm = DateTime.Now;
            GeändertAm = DateTime.Now;
            IstAktiv = true;
        }

        /// <summary>
        /// Generiert einen aussagekräftigen String für die Ader
        /// </summary>
        public override string ToString()
        {
            return $"Ader: {Pfad} | {Signal} | {VonKomponente} → {ZuKomponente} | Farbe: {Farbe}";
        }

        /// <summary>
        /// Validiert, ob die Ader alle erforderlichen Daten enthält
        /// </summary>
        public bool Validieren()
        {
            if (string.IsNullOrWhiteSpace(Pfad))
                throw new InvalidOperationException("Pfad darf nicht leer sein");

            if (string.IsNullOrWhiteSpace(AderId))
                throw new InvalidOperationException("AderId darf nicht leer sein");

            if (string.IsNullOrWhiteSpace(VonKomponente))
                throw new InvalidOperationException("VonKomponente darf nicht leer sein");

            if (string.IsNullOrWhiteSpace(ZuKomponente))
                throw new InvalidOperationException("ZuKomponente darf nicht leer sein");

            if (Querschnitt.HasValue && Querschnitt.Value <= 0)
                throw new InvalidOperationException("Querschnitt muss größer als 0 sein");

            return true;
        }
    }
}
