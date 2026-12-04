using System;
using System.Collections.Generic;

namespace AderHighlightingSystem.Models
{
    /// <summary>
    /// Repräsentiert den Typ einer Geometrie
    /// </summary>
    public enum GeometrieTyp
    {
        Linie,
        Polygon,
        Punkt,
        Kreis,
        Rechteck
    }

    /// <summary>
    /// Repräsentiert ein geometrisches Objekt, das gehighlighted werden kann
    /// </summary>
    public class Geometrie
    {
        /// <summary>
        /// Eindeutige ID der Geometrie
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Typ der Geometrie (Linie, Polygon, etc.)
        /// </summary>
        public GeometrieTyp Typ { get; set; }

        /// <summary>
        /// Eindeutige Bezeichnung/Name der Geometrie
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Koordinaten der Geometrie (z.B. als String "X,Y;X,Y;...")
        /// oder strukturiert als Liste von Punkten
        /// </summary>
        public List<Point> Punkte { get; set; }

        /// <summary>
        /// Zusätzliche Metadaten (z.B. Layer, Dicke, etc.)
        /// </summary>
        public Dictionary<string, object> Metadaten { get; set; }

        public Geometrie()
        {
            Id = Guid.NewGuid();
            Punkte = new List<Point>();
            Metadaten = new Dictionary<string, object>();
        }

        public override string ToString()
        {
            return $"Geometrie: {Name} ({Typ}) - {Punkte.Count} Punkte";
        }
    }

    /// <summary>
    /// Repräsentiert einen 2D-Punkt mit X/Y-Koordinaten
    /// </summary>
    public class Point
    {
        public double X { get; set; }
        public double Y { get; set; }

        public Point(double x, double y)
        {
            X = x;
            Y = y;
        }

        public override string ToString()
        {
            return $"({X}, {Y})";
        }
    }
}
