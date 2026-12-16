using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace StarCooperation
{
    /// <summary>A CSV row describing one individually selectable wire.</summary>
    public sealed class DiagramAder
    {
        public string Id { get; internal set; }
        public string Pfad { get; internal set; }
        public string NameVon { get; internal set; }
        public string VonKomponente { get; internal set; }
        public string VonStecker { get; internal set; }
        public string VonPin { get; internal set; }
        public string Trennstelle { get; internal set; }
        public string TrennstellePin { get; internal set; }
        public string ZuStecker { get; internal set; }
        public string ZuPin { get; internal set; }
        public string ZuKomponente { get; internal set; }
        public string NameZu { get; internal set; }
        public string Signal { get; internal set; }
        public string Querschnitt { get; internal set; }
        public string Farbe { get; internal set; }
        public string Terminal { get; internal set; }
    }

    /// <summary>Wire records indexed by wire ID and grouped by path.</summary>
    public sealed class DiagramAderCatalog
    {
        private static readonly string[] Columns =
        {
            "Ader ID", "Pfad ID", "Name Komponente VON", "Von Komponente",
            "Von Stecker", "Von PIN", "Trennstelle", "Trennstelle Pin",
            "Zu Stecker", "ZU PIN", "Zu Komponente", "Name Komponente ZU",
            "Signal", "Querschnitt", "Farbe", "Terminal"
        };

        private readonly Dictionary<string, DiagramAder> byId;
        private readonly Dictionary<string, List<DiagramAder>> byPath;
        private readonly Dictionary<string, string> componentCodes;
        private readonly List<DiagramAder> wires;

        public IReadOnlyList<DiagramAder> AlleAdern => wires.AsReadOnly();

        private DiagramAderCatalog(List<DiagramAder> wires)
        {
            this.wires = wires;
            byId = new Dictionary<string, DiagramAder>(StringComparer.OrdinalIgnoreCase);
            byPath = new Dictionary<string, List<DiagramAder>>(StringComparer.OrdinalIgnoreCase);
            componentCodes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (DiagramAder wire in wires)
            {
                if (byId.ContainsKey(wire.Id))
                    throw new FormatException("Doppelte Ader ID: " + wire.Id);
                byId.Add(wire.Id, wire);
                if (!byPath.TryGetValue(wire.Pfad, out List<DiagramAder> path))
                {
                    path = new List<DiagramAder>();
                    byPath.Add(wire.Pfad, path);
                }
                path.Add(wire);
                AddComponent(wire.NameVon, wire.VonKomponente);
                AddComponent(wire.NameZu, wire.ZuKomponente);
            }
        }

        private void AddComponent(string name, string code)
        {
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(code))
                return;
            if (componentCodes.TryGetValue(name, out string existing) &&
                !string.Equals(existing, code, StringComparison.OrdinalIgnoreCase))
                throw new FormatException("Komponentenname '" + name + "' ist nicht eindeutig: " + existing + ", " + code);
            componentCodes[name] = code;
        }

        public bool TryGetAder(string id, out DiagramAder wire)
        {
            return byId.TryGetValue(id, out wire);
        }

        public IReadOnlyList<DiagramAder> AdernImPfad(string path)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            if (byPath.TryGetValue(path, out List<DiagramAder> result))
                return result.AsReadOnly();
            return Array.Empty<DiagramAder>();
        }

        public IEnumerable<DiagramAder> AnKomponente(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || !componentCodes.TryGetValue(name.Trim(), out var code))
                return Array.Empty<DiagramAder>();
            return wires.Where(w => Same(w.VonKomponente, code) || Same(w.ZuKomponente, code));
        }

        public IReadOnlyList<DiagramAder> ZwischenKomponenten(string firstName, string secondName)
        {
            if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(secondName))
                throw new ArgumentException("Zwei Komponentennamen sind erforderlich.");
            firstName = firstName.Trim();
            secondName = secondName.Trim();
            if (!componentCodes.TryGetValue(firstName, out string first))
                throw new ArgumentException("Komponente nicht in der CSV gefunden: " + firstName);
            if (!componentCodes.TryGetValue(secondName, out string second))
                throw new ArgumentException("Komponente nicht in der CSV gefunden: " + secondName);
            if (string.Equals(first, second, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Es müssen zwei verschiedene Komponenten ausgewählt werden.");

            var firstGroups = ZGroups(first);
            firstGroups.IntersectWith(ZGroups(second));
            return wires.Where(w =>
                (Same(w.VonKomponente, first) && Same(w.ZuKomponente, second)) ||
                (Same(w.VonKomponente, second) && Same(w.ZuKomponente, first)) ||
                (IsZConnector(w) && firstGroups.Contains(w.ZuKomponente) &&
                 (Same(w.VonKomponente, first) || Same(w.VonKomponente, second))))
                .ToList().AsReadOnly();
        }

        private HashSet<string> ZGroups(string component)
        {
            return new HashSet<string>(wires.Where(w => Same(w.VonKomponente, component) && IsZConnector(w))
                .Select(w => w.ZuKomponente), StringComparer.OrdinalIgnoreCase);
        }

        private static bool IsZConnector(DiagramAder wire)
        {
            return wire.ZuStecker.StartsWith("Z", StringComparison.OrdinalIgnoreCase) &&
                   !string.IsNullOrWhiteSpace(wire.ZuKomponente);
        }

        private static bool Same(string a, string b)
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        public static DiagramAderCatalog AusCsv(string csv)
        {
            if (csv == null) throw new ArgumentNullException(nameof(csv));
            List<List<string>> records = ReadCsv(csv);
            if (records.Count < 2) throw new FormatException("CSV enthält keine Aderzeilen.");
            var indices = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < records[0].Count; i++)
            {
                string header = records[0][i].Trim().TrimStart(new[] { '\uFEFF' });
                if (indices.ContainsKey(header)) throw new FormatException("Doppelte CSV-Spalte: " + header);
                indices.Add(header, i);
            }
            foreach (string column in Columns)
                if (!indices.ContainsKey(column)) throw new FormatException("CSV-Spalte fehlt: " + column);

            var wires = new List<DiagramAder>();
            for (int i = 1; i < records.Count; i++)
            {
                List<string> row = records[i];
                if (row.Count == 1 && string.IsNullOrWhiteSpace(row[0])) continue;
                if (row.Count != records[0].Count)
                    throw new FormatException("CSV-Datensatz " + (i + 1) + " hat eine falsche Spaltenzahl.");
                string Get(string name) { return row[indices[name]].Trim(); }
                string id = Get("Ader ID");
                string path = Get("Pfad ID");
                int separator = id.LastIndexOf('_');
                if (string.IsNullOrWhiteSpace(path) || separator < 0 ||
                    !Guid.TryParse(id.Substring(0, separator), out Guid _) ||
                    !Same(id.Substring(separator + 1), path))
                    throw new FormatException("Ungültige Ader ID oder Pfad in CSV-Datensatz " + (i + 1) + ": " + id);
                if (string.IsNullOrWhiteSpace(Get("Von Komponente")) || string.IsNullOrWhiteSpace(Get("Zu Komponente")))
                    throw new FormatException("Komponente fehlt in CSV-Datensatz " + (i + 1));
                wires.Add(new DiagramAder
                {
                    Id = id, Pfad = path, NameVon = Get("Name Komponente VON"),
                    VonKomponente = Get("Von Komponente"), VonStecker = Get("Von Stecker"),
                    VonPin = Get("Von PIN"), Trennstelle = Get("Trennstelle"),
                    TrennstellePin = Get("Trennstelle Pin"), ZuStecker = Get("Zu Stecker"),
                    ZuPin = Get("ZU PIN"), ZuKomponente = Get("Zu Komponente"),
                    NameZu = Get("Name Komponente ZU"), Signal = Get("Signal"),
                    Querschnitt = Get("Querschnitt"), Farbe = Get("Farbe"), Terminal = Get("Terminal")
                });
            }
            if (wires.Count == 0) throw new FormatException("CSV enthält keine Aderzeilen.");
            return new DiagramAderCatalog(wires);
        }

        private static List<List<string>> ReadCsv(string csv)
        {
            var records = new List<List<string>>();
            var row = new List<string>();
            var field = new StringBuilder();
            bool quoted = false;
            bool closedQuote = false;
            for (int i = 0; i < csv.Length; i++)
            {
                char c = csv[i];
                if (quoted)
                {
                    if (c == '"' && i + 1 < csv.Length && csv[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else if (c == '"') { quoted = false; closedQuote = true; }
                    else field.Append(c);
                }
                else if (c == '"' && field.Length == 0 && !closedQuote) quoted = true;
                else if (c == ';' || c == '\r' || c == '\n')
                {
                    row.Add(field.ToString());
                    field.Clear();
                    closedQuote = false;
                    if (c != ';')
                    {
                        records.Add(row);
                        row = new List<string>();
                        if (c == '\r' && i + 1 < csv.Length && csv[i + 1] == '\n') i++;
                    }
                }
                else if (closedQuote || c == '"')
                    throw new FormatException("Ungültiges Anführungszeichen in der CSV-Datei.");
                else field.Append(c);
            }
            if (quoted) throw new FormatException("Nicht geschlossenes Anführungszeichen in der CSV-Datei.");
            if (row.Count > 0 || field.Length > 0 || closedQuote)
            {
                row.Add(field.ToString());
                records.Add(row);
            }
            return records;
        }
    }
}
