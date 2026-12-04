using System;
using System.Collections.Generic;
using System.Drawing;

namespace AderHighlightingSystem.Models
{
    /// <summary>
    /// Der Highlighter ist verantwortlich für die visuelle Hervorhebung von Geometrien
    /// </summary>
    public class Highlighter
    {
        /// <summary>
        /// Eindeutige ID des Highlighters
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Farbe, wenn die Ader gehighlighted ist
        /// </summary>
        public Color AktiveHighlightFarbe { get; set; }

        /// <summary>
        /// Standard-Farbe der Geometrien im Ruhezustand
        /// </summary>
        public Color StandardFarbe { get; set; }

        /// <summary>
        /// Farbe beim Hover (optional)
        /// </summary>
        public Color HoverFarbe { get; set; }

        /// <summary>
        /// Aktuelle Status: ist die Ader gehighlighted?
        /// </summary>
        public bool IstHervorgehoben { get; set; }

        /// <summary>
        /// Liste der aktuell hervorgehobenen Geometrien
        /// </summary>
        public List<Geometrie> HervorgehobeneGeometrien { get; set; }

        /// <summary>
        /// Transparenz der Hervorhebung (0.0 - 1.0)
        /// </summary>
        public float Transparenz { get; set; }

        public Highlighter()
        {
            Id = Guid.NewGuid();
            AktiveHighlightFarbe = Color.Red;
            StandardFarbe = Color.Gray;
            HoverFarbe = Color.Orange;
            IstHervorgehoben = false;
            HervorgehobeneGeometrien = new List<Geometrie>();
            Transparenz = 1.0f;
        }

        /// <summary>
        /// Hebt eine Liste von Geometrien hervor
        /// </summary>
        public void Highlight(List<Geometrie> geometrien)
        {
            if (geometrien == null || geometrien.Count == 0)
            {
                return;
            }

            HervorgehobeneGeometrien = new List<Geometrie>(geometrien);
            IstHervorgehoben = true;
        }

        /// <summary>
        /// Setzt die Hervorhebung zurück
        /// </summary>
        public void ResetHighlight()
        {
            HervorgehobeneGeometrien.Clear();
            IstHervorgehoben = false;
        }

        /// <summary>
        /// Prüft ob eine spezifische Geometrie gehighlighted ist
        /// </summary>
        public bool IstGeometriehighlighted(Geometrie geometrie)
        {
            return HervorgehobeneGeometrien.Contains(geometrie);
        }

        public override string ToString()
        {
            return $"Highlighter: {(IstHervorgehoben ? "AKTIV" : "INAKTIV")} - {HervorgehobeneGeometrien.Count} Geometrien";
        }
    }
}
