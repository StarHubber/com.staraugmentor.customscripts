using System;
using System.Collections.Generic;
using System.Globalization;
using AderHighlightingSystem.Models;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StarCooperation
{
    public enum AderTableColumn
    {
        Pfad, Signal, VonKomponente, NameVonKomponente, VonStecker, VonPin,
        Trennstelle, TrennstellePin, ZuStecker, ZuPin, ZuKomponente,
        NameZuKomponente, Querschnitt, Farbe, Terminal, AderId
    }

    public class AderTableRow : MonoBehaviour
    {
        [Serializable]
        private class Cell
        {
            public AderTableColumn column;
            public TMP_Text text;
        }

        [SerializeField] private Toggle rowToggle;
        [SerializeField] private List<Cell> cells = new List<Cell>();
        private Action<bool> onChanged;

        public bool IsConfigured
        {
            get
            {
                if (rowToggle == null || cells == null || cells.Count == 0) return false;
                foreach (var cell in cells)
                    if (cell == null || cell.text == null) return false;
                return true;
            }
        }

        public void Bind(AderModel ader, bool selected, Action<bool> changed)
        {
            rowToggle.group = null;
            rowToggle.SetIsOnWithoutNotify(selected);
            foreach (var cell in cells)
                cell.text.text = GetValue(ader, cell.column);
            onChanged = changed;
            rowToggle.onValueChanged.AddListener(OnChanged);
        }

        public void SetSelected(bool selected) => rowToggle.SetIsOnWithoutNotify(selected);

        private void OnChanged(bool value) => onChanged?.Invoke(value);

        private void OnDestroy()
        {
            if (rowToggle != null) rowToggle.onValueChanged.RemoveListener(OnChanged);
        }

        public static string GetValue(AderModel ader, AderTableColumn column)
        {
            switch (column)
            {
                case AderTableColumn.Pfad: return ader.Pfad ?? "";
                case AderTableColumn.Signal: return ader.Signal ?? "";
                case AderTableColumn.VonKomponente: return ader.VonKomponente ?? "";
                case AderTableColumn.NameVonKomponente: return ader.NameVonKomponente ?? "";
                case AderTableColumn.VonStecker: return ader.VonStecker ?? "";
                case AderTableColumn.VonPin: return ader.VonPIN ?? "";
                case AderTableColumn.Trennstelle: return ader.Trennstelle ?? "";
                case AderTableColumn.TrennstellePin: return ader.TrennstelePIN ?? "";
                case AderTableColumn.ZuStecker: return ader.ZuStecker ?? "";
                case AderTableColumn.ZuPin: return ader.ZuPIN ?? "";
                case AderTableColumn.ZuKomponente: return ader.ZuKomponente ?? "";
                case AderTableColumn.NameZuKomponente: return ader.NameZuKomponente ?? "";
                case AderTableColumn.Querschnitt: return ader.Querschnitt?.ToString(CultureInfo.InvariantCulture) ?? "";
                case AderTableColumn.Farbe: return ader.Farbe ?? "";
                case AderTableColumn.Terminal: return ader.Terminal ?? "";
                case AderTableColumn.AderId: return ader.AderId ?? "";
                default: throw new ArgumentOutOfRangeException(nameof(column), column, null);
            }
        }
    }
}
