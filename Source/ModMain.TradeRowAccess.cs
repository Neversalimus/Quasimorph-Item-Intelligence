using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ItemIntelligence
{
    public static partial class ModMain
    {
        // Note wrapping and sorting change list indices. Keep each notice on the
        // actual row object, including when both sides quote the same station.
        private static readonly Dictionary<BrowserLine, TradeRowInfo> TradeRows =
            new Dictionary<BrowserLine, TradeRowInfo>();
        private static bool _tradeHasLimits;
        private static float _tradeNextAccessCheck;

        private static void AddTradeRow(TradeRowInfo info, BrowserLine line)
        {
            BrowserLines.Add(line);
            TradeRows.Add(line, info);
            if (info.Badge.Length != 0) _tradeHasLimits = true;
        }

        private static void ClearTradeRows()
        {
            TradeRows.Clear();
            _tradeHasLimits = false;
        }

        // Do not reprice on every tick. A capture invalidates the quote itself,
        // so discard it and use the same time-sliced scan as a Trade tab click.
        private static bool TradeQuoteOwnerChanged()
        {
            MGSC.Stations stations = _stationsState as MGSC.Stations;
            if (stations == null || !Game11.Allows(_compatAssemblySha256, Game11.Feature.TradeAccess))
                return false;
            for (int i = 0; i < MarketEntries.Count; i++)
            {
                LiveMarketEntry entry = MarketEntries[i];
                if (entry == null || string.IsNullOrEmpty(entry.StationId)) continue;
                MGSC.Station station = stations.Get(entry.StationId, false);
                if (station != null && !string.IsNullOrEmpty(station.OwnerFactionId) &&
                    station.OwnerFactionId != entry.OwnerFactionId) return true;
            }
            return false;
        }

        private static void TickTradeAccess()
        {
            if (_browserCatalogOpen || _marketScanActive || TradeRows.Count == 0 ||
                Time.unscaledTime < _tradeNextAccessCheck) return;
            _tradeNextAccessCheck = Time.unscaledTime + 0.75f;
            bool changed = false;
            foreach (TradeRowInfo row in TradeRows.Values)
            {
                TradeAccess now = ReadTradeAccess(row.Entry, row.Access.StationBuys);
                if (!now.SameDisplay(row.Access)) { changed = true; break; }
            }
            if (changed) RenderBrowser(_inspectorItemId);
        }

        // Actual font, icon inset and viewport width. Keep price and station
        // unmodified if a translated suffix needs its shorter form.
        private static void FitTradeBadge(BrowserLine line, TMP_Text field)
        {
            TradeRowInfo row;
            if (field == null || !TradeRows.TryGetValue(line, out row) || row.Badge.Length == 0) return;
            bool card = line.RowKind == BrowserRowKind.TradeStationCard;
            float width = field.rectTransform.sizeDelta.x - 5f;
            if (width <= 0f) return;
            SetBrowserAutoSizingIfChanged(field, false);
            SetBrowserWordWrappingIfChanged(field, false);
            float original = field.fontSize;
            SetBrowserFontSizeIfChanged(field, 10.5f);
            string text = field.text;
            int split = text.LastIndexOf('\n');
            string tail = text.Substring(split + 1);
            if (field.GetPreferredValues(tail, 32768f, 4096f).x > width)
            {
                string prefix = string.Empty;
                if (card)
                {
                    int dot = tail.LastIndexOf(NormalizeModUiText(row.Badge), StringComparison.Ordinal);
                    if (dot < 0) { SetBrowserFontSizeIfChanged(field, original); return; }
                    prefix = tail.Substring(0, dot).TrimEnd() + " ";
                }
                string shorter = row.Access.Has(TradeLimit.Reputation)
                    ? row.Access.Reputation.ToString("R", GetUiNumberCulture()) + " / " +
                        row.Access.Minimum.ToString(GetUiNumberCulture())
                    : Ui("ui.trade_limits");
                if (field.GetPreferredValues(prefix + shorter, 32768f, 4096f).x > width)
                    shorter = row.Access.Has(TradeLimit.Direct) ? "!" : "?";
                SetBrowserTextIfChanged(field, text.Substring(0, split + 1) + prefix + shorter);
            }
            SetBrowserFontSizeIfChanged(field, original);
        }
    }
}
