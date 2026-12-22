using System;
using System.Collections.Generic;
using System.Globalization;

namespace ItemIntelligence
{
    public static partial class ModMain
    {
        // Vanilla BarterReceipt is a station-production recipe despite its historical
        // class name. These indexes intentionally describe global recipe capability;
        // a specific station runs only receipt ids present in Station.CurrentReceipts.
        private static readonly Dictionary<string, List<StationProductionRelation>> StationProductionByInputItem =
            new Dictionary<string, List<StationProductionRelation>>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, List<StationProductionRelation>> StationProductionByOutputItem =
            new Dictionary<string, List<StationProductionRelation>>(StringComparer.OrdinalIgnoreCase);

        private sealed class StationProductionRelation
        {
            public readonly string ReceiptId;
            public readonly string SelectedId;
            public readonly Dictionary<string, int> Inputs;
            public readonly Dictionary<string, int> Outputs;
            public readonly float? BaseHours;
            public readonly bool InputsKnown;

            // Both indexes share the same immutable recipe sides. Selecting one
            // outcome must not drop the other products of the same run.
            public StationProductionRelation(string receiptId, string selectedId,
                Dictionary<string, int> inputs, Dictionary<string, int> outputs, float? baseHours, bool inputsKnown)
            {
                ReceiptId = receiptId;
                SelectedId = selectedId;
                Inputs = inputs;
                Outputs = outputs;
                BaseHours = baseHours;
                InputsKnown = inputsKnown;
            }
        }

        private static void ResetStationProductionIndexState()
        {
            StationProductionByInputItem.Clear();
            StationProductionByOutputItem.Clear();
        }

        private static void AddBrowserStationProductionRelations(
            List<StationProductionRelation> relations,
            bool selectedItemIsOutput)
        {
            if (relations == null || relations.Count == 0) return;

            List<StationProductionRelation> unique = new List<StationProductionRelation>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < relations.Count; i++)
            {
                StationProductionRelation relation = relations[i];
                if (relation == null || string.IsNullOrEmpty(relation.ReceiptId) || !seen.Add(relation.ReceiptId)) continue;
                unique.Add(relation);
            }
            unique.Sort(delegate(StationProductionRelation a, StationProductionRelation b)
            {
                return string.Compare(a.ReceiptId, b.ReceiptId, StringComparison.OrdinalIgnoreCase);
            });

            for (int i = 0; i < unique.Count; i++)
            {
                StationProductionRelation recipe = unique[i];
                string label = Ui("ui.recipe_duration");
                if (unique.Count > 1)
                    label = Ui("ui.station_production_recipe") + " " + (i + 1).ToString(GetUiNumberCulture()) + "   /   " + label;
                string time = recipe.BaseHours.HasValue
                    ? recipe.BaseHours.Value.ToString("0.##", GetUiNumberCulture()) + " " + Ui("ui.unit_hour_short")
                    : Ui("ui.state_unknown");
                BrowserLines.Add(BrowserLine.Accent(label, time));
                AddStationRecipeItems(recipe.Inputs, selectedItemIsOutput ? null : recipe.SelectedId,
                    Ui("ui.station_production_input"), recipe.InputsKnown);
                if (recipe.Outputs.Count == 0) BrowserLines.Add(BrowserLine.FullNote(Ui("ui.station_consumption")));
                else AddStationRecipeItems(recipe.Outputs, selectedItemIsOutput ? recipe.SelectedId : null,
                    Ui("ui.station_production_output"), false);
                AddCurrentRecipeStations(recipe.ReceiptId);
            }
        }

        private static void AddStationRecipeItems(Dictionary<string, int> side, string selected, string label, bool emptyKnown)
        {
            if (side.Count == 0)
            {
                AddEmptyInputLine(emptyKnown);
                return;
            }
            BrowserLines.Add(BrowserLine.Header(label, string.Empty));
            List<KeyValuePair<string, int>> items = new List<KeyValuePair<string, int>>(side);
            items.Sort(delegate(KeyValuePair<string, int> a, KeyValuePair<string, int> b)
            {
                int priority = (b.Key == selected).CompareTo(a.Key == selected);
                if (priority != 0) return priority;
                int order = string.Compare(LocalizeItem(a.Key), LocalizeItem(b.Key), StringComparison.CurrentCultureIgnoreCase);
                return order != 0 ? order : string.CompareOrdinal(a.Key, b.Key);
            });
            foreach (KeyValuePair<string, int> item in items)
            {
                string quantity = "x" + item.Value.ToString(GetUiNumberCulture());
                BrowserLines.Add(item.Key == selected
                    ? BrowserLine.SelectedRecipeItem(item.Key, quantity)
                    : BrowserLine.ItemAction(item.Key, quantity));
            }
        }
    }
}
