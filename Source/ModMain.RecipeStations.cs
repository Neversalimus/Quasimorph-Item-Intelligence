using System;
using System.Collections.Generic;
using MGSC;

namespace ItemIntelligence
{
    public static partial class ModMain
    {
        private sealed class RecipeStation
        {
            public string Id, Body, Owner;
            public bool CanVisit;
            public string[] Receipts;
        }

        // Snapshot primitives only. The header and all links are built from this
        // same snapshot. No station or module from a previous save is retained.
        private static List<RecipeStation> _recipeStations;
        private static bool _watchRecipeStations;

        private static bool RefreshRecipeStations()
        {
            bool compatible = Game11.Allows(_compatAssemblySha256, Game11.Feature.StationLinks);
            Stations stations = compatible ? ResolveStateModule(typeof(Stations)) as Stations : null;
            SpaceObjects space = compatible ? ResolveStateModule(typeof(SpaceObjects)) as SpaceObjects : null;
            if (stations == null || stations.Values == null || stations.Values.Count == 0)
                return ForgetRecipeStations();

            bool changed = _recipeStations == null || stations.Values.Count != _recipeStations.Count;
            for (int i = 0; !changed && i < stations.Values.Count; i++)
            {
                Station station = stations.Values[i];
                RecipeStation previous = _recipeStations[i];
                if (station == null || station.CurrentReceipts == null) return ForgetRecipeStations();
                changed = station.Id != previous.Id || station.OwnerFactionId != previous.Owner ||
                    station.SpaceObjectId != previous.Body || CanVisitRecipeStation(space, station.SpaceObjectId) != previous.CanVisit ||
                    station.CurrentReceipts.Count != previous.Receipts.Length;
                for (int j = 0; !changed && j < previous.Receipts.Length; j++)
                    changed = station.CurrentReceipts[j] != previous.Receipts[j];
            }
            if (!changed) return false;
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            var next = new List<RecipeStation>(stations.Values.Count);
            foreach (Station station in stations.Values)
            {
                if (station == null || string.IsNullOrEmpty(station.Id) || station.CurrentReceipts == null ||
                    !ids.Add(station.Id)) return ForgetRecipeStations();
                next.Add(new RecipeStation { Id = station.Id, Body = station.SpaceObjectId,
                    Owner = station.OwnerFactionId, CanVisit = CanVisitRecipeStation(space, station.SpaceObjectId),
                    Receipts = station.CurrentReceipts.ToArray() });
            }
            _recipeStations = next;
            return true;
        }

        private static bool ForgetRecipeStations()
        {
            bool changed = _recipeStations != null;
            _recipeStations = null;
            return changed;
        }

        private static bool CanVisitRecipeStation(SpaceObjects space, string id)
        {
            SpaceObject body;
            return !string.IsNullOrEmpty(id) && space != null && space.Values != null &&
                space.Values.TryGetValue(id, out body) && body != null && body.ID == id &&
                body.Available && !body.IsDestroyed;
        }

        private static void AddCurrentRecipeStations(string receiptId)
        {
            if (!_watchRecipeStations)
            {
                RefreshRecipeStations();
                _watchRecipeStations = true;
            }
            if (_recipeStations == null)
            {
                BrowserLines.Add(BrowserLine.FullNote(Ui("ui.station_list_is_unavailable_from_the_current_gam")));
                return;
            }

            var matches = new List<RecipeStation>();
            foreach (RecipeStation station in _recipeStations)
                if (Array.IndexOf(station.Receipts, receiptId) >= 0) matches.Add(station);

            string title = Ui("ui.recipe_stations");
            string count = matches.Count.ToString(GetUiNumberCulture());
            int limit = matches.Count;
            if (limit > 3)
            {
                string key = "stations/" + receiptId;
                bool expanded = GetLootSectionExpandedState(key, limit);
                BrowserLines.Add(BrowserLine.CollapsibleSection((expanded ? "-  " : "+  ") + title, count, key));
                if (!expanded) limit = 2;
            }
            else BrowserLines.Add(BrowserLine.Header(title, count));
            for (int i = 0; i < limit; i++)
            {
                RecipeStation row = matches[i];
                string name = FirstNonEmpty(LocalizeStation(row.Id), row.Id);
                string body = string.IsNullOrEmpty(row.Body) ? Ui("ui.state_unknown") : BuildStationLocationLabel(row.Body);
                int relation = string.IsNullOrEmpty(row.Owner) ? 0 :
                    ResolveFactionRelationState(row.Owner, ResolveFactionById(row.Owner));
                BrowserLines.Add(BrowserLine.StationAction(name, body,
                    BrowserAction.OpenStarmap(row.CanVisit ? row.Body : string.Empty, row.Id, receiptId), row.Owner, relation));
            }
        }
    }
}
