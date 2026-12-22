using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using MGSC;

namespace ItemIntelligence
{
    public static partial class ModMain
    {
        private static bool IsEmptyRecipeInput(object input)
        {
            ICollection items = input as ICollection;
            return items != null && items.Count == 0;
        }

        private static float? RecipeBaseHours(object record)
        {
            object raw = GetMember(record, "ProduceTimeInHours");
            if (!(raw is float)) return null;
            float hours = (float)raw;
            return hours > 0 && !float.IsInfinity(hours) ? (float?)hours : null;
        }

        private static bool RequiresAugmentics(string outputId)
        {
            object record;
            if (!ItemRecordsById.TryGetValue(outputId, out record)) return false;
            CompositeItemRecord item = record as CompositeItemRecord;
            return item != null && item.Records != null &&
                (item.GetRecord<AugmentationRecord>() != null || item.GetRecord<ImplantRecord>() != null);
        }

        private static void AddRecipeDuration(float? hours)
        {
            if (hours.HasValue)
                BrowserLines.Add(BrowserLine.Normal(Ui("ui.recipe_duration"),
                    hours.Value.ToString("0.##", GetUiNumberCulture()) + " " + Ui("ui.unit_hour_short")));
        }

        private static void AddEmptyInputLine(bool known)
        {
            BrowserLines.Add(BrowserLine.FullNote(known ? Ui("ui.recipe_no_inputs") : Ui("ui.state_unknown")));
        }


        private static string RecipeLocation(RecipeDef recipe, bool ru)
        {
            if (recipe.Kind != "Workbench" || recipe.AllowedWorkbenches.Count == 0)
                return LocalizeKind(recipe.Kind, ru);
            List<string> names = new List<string>();
            foreach (string id in recipe.AllowedWorkbenches)
                names.Add(LocalizeCandidates(new string[] { "ui.mapobject." + id + ".caption" }, id));
            return string.Join(" / ", names.ToArray());
        }

        private static string CraftPerkName(string parameter)
        {
            // These are the two parameter owners in 1.1. A modded parameter
            // keeps its own identifier if it has no game tooltip.
            string perk = parameter == "IMedicalCraft" ? "medicus" :
                (parameter == "IScholarCraft" ? "scholar" : string.Empty);
            if (perk.Length > 0)
                return LocalizeCandidates(new string[] { "perk." + perk + ".name" }, parameter);
            return LocalizeCandidates(new string[] { "tooltip." + parameter.TrimStart('I') }, parameter);
        }

        private static void AddRecipeRequirement(string value)
        {
            BrowserLines.Add(BrowserLine.Normal(Ui("ui.recipe_needs"), value));
        }

        private static void AddRecipeChipSources(string output, bool? learned)
        {
            if (RecipeChipSourcesPending())
            {
                BrowserLines.Add(BrowserLine.Normal(Ui("ui.recipe_source"), Ui("ui.recipe_source_loading")));
                return;
            }
            List<string> chips;
            bool found = false;
            if (RecipeChipSourcesReady() && DatadisksByUnlockedItem.TryGetValue(output, out chips))
            {
                foreach (string chip in chips)
                {
                    Dictionary<string, List<string>> byOutput;
                    List<string> variants;
                    if (!DatadiskVariants.TryGetValue(chip, out byOutput) ||
                        !byOutput.TryGetValue(output, out variants)) continue;
                    foreach (string unlock in variants)
                    {
                        if (!found) BrowserLines.Add(BrowserLine.Header(Ui("ui.recipe_source"), string.Empty));
                        found = true;
                        BrowserLines.Add(BrowserLine.RecipeChipSource(chip, LocalizeItem(unlock), unlock));
                    }
                }
            }
            if (!found && learned != true)
                BrowserLines.Add(BrowserLine.Normal(Ui("ui.recipe_source"), Ui("ui.state_unknown")));
        }

        private static void AddRecipeDetails(RecipeDef recipe, int number, bool ru)
        {
            bool production = recipe.Kind == "Production";
            string chip = production && RecipeChipSourcesReady()
                ? GetPrimaryDatadiskForItem(recipe.OutputItemId) : string.Empty;
            MagnumCargo cargo = null;
            CreatureData player = null;
            List<ItemStorage> stores = null;
            bool? learned = null;
            bool live = Game11.Allows(_compatAssemblySha256, Game11.Feature.Recipes);
            if (production)
            {
                if (live) cargo = ResolveStateModule(typeof(MagnumCargo)) as MagnumCargo;
                learned = cargo != null && cargo.UnlockedProductionItems != null
                    ? (bool?)cargo.UnlockedProductionItems.Contains(recipe.OutputItemId)
                    : (bool?)null;
            }
            int status = string.IsNullOrEmpty(chip) ? 0 : (!learned.HasValue ? 2 : (learned.Value ? 1 : -1));
            BrowserLines.Add(BrowserLine.RecipeHeader(Ui("ui.recipe") + number.ToString(CultureInfo.InvariantCulture),
                RecipeLocation(recipe, ru), chip, status, RecipeChipUnlockId(chip, recipe.OutputItemId)));

            if (production)
            {
                AddRecipeDuration(recipe.BaseHours);
                if (learned == false) BrowserLines.Add(BrowserLine.FullNote(Ui("ui.recipe_not_learned")));
                else if (!learned.HasValue)
                    BrowserLines.Add(BrowserLine.Normal(Ui("ui.recipe").Trim(), Ui("ui.state_unknown")));
                AddRecipeChipSources(recipe.OutputItemId, learned);
                MagnumProgression ship = live ? ResolveStateModule(typeof(MagnumProgression)) as MagnumProgression : null;
                if (recipe.NeedsAugmentics)
                {
                    string name = LocalizeMagnumPerk("augmentstation_department");
                    if (ship == null) BrowserLines.Add(BrowserLine.Normal(name, Ui("ui.state_unknown")));
                    else if (!ship.HasAugmentationsDepartment) AddRecipeRequirement(name);
                }
                if (ship != null && !ship.HasProdlineDepartment) AddRecipeRequirement(Ui("ui.conveyor"));
                else if (ship != null && cargo != null && IsProductionQueueFull(ship, cargo))
                    BrowserLines.Add(BrowserLine.FullNote(Ui("ui.recipe_queue_full")));
                if (cargo != null && cargo.ShipCargo != null)
                    stores = MagnumCargoSystem.GetAvailableCargoStorages(cargo);
            }
            else
            {
                Creatures creatures = live ? ResolveStateModule(typeof(Creatures)) as Creatures : null;
                if (creatures != null && creatures.Player != null) player = creatures.Player.CreatureData;
                foreach (KeyValuePair<string, int> perk in recipe.RequiredPerks)
                {
                    if (player != null && player.Perks != null &&
                        PerkSystem.GetPerkParameterSumInt(player, perk.Key) >= perk.Value) continue;
                    AddRecipeRequirement(CraftPerkName(perk.Key) + " " + perk.Value.ToString(CultureInfo.InvariantCulture));
                }
                if (player != null && player.Inventory != null) stores = player.Inventory.Storages;
            }
            if (recipe.Ingredients.Count == 0) AddEmptyInputLine(true);
            foreach (KeyValuePair<string, int> ingredient in recipe.Ingredients)
            {
                int? have = CountRecipeStock(stores, ingredient.Key, production);
                string quantity = "x" + ingredient.Value.ToString(CultureInfo.InvariantCulture);
                if (have.HasValue && have.Value < ingredient.Value)
                    quantity += "  /  " + Ui("ui.recipe_shortage") + " " +
                        (ingredient.Value - have.Value).ToString(CultureInfo.InvariantCulture);
                BrowserLines.Add(BrowserLine.Item(ingredient.Key, quantity));
            }
        }

        // A slot accepts one active order plus ProdlineQueueCount queued orders.
        private static bool IsProductionQueueFull(MagnumProgression ship, MagnumCargo cargo)
        {
            int slots = (int)ship.ProdlineSlotsCount;
            int queue = (int)ship.ProdlineQueueCount;
            if (slots <= 0 || queue < 0 || cargo.ItemProduceOrders == null) return false;
            for (int i = 0; i < slots; i++)
            {
                List<ProduceOrder> orders;
                if (!cargo.ItemProduceOrders.TryGetValue(i, out orders) || orders == null || orders.Count <= queue)
                    return false;
            }
            return true;
        }

        // Match ItemReceiptPanel (custom variants accepted) and WorkbenchReceiptPanel
        // (exact IDs only). Never touch the game's shared crafting scratch buffers.
        private static int? CountRecipeStock(List<ItemStorage> stores, string id, bool production)
        {
            if (stores == null || stores.Count == 0) return null;
            string custom = production ? ItemProductionSystem.GetCustomId(id) : null;
            long count = 0;
            foreach (ItemStorage storage in stores)
            {
                if (storage == null || storage.Items == null) return null;
                foreach (BasePickupItem item in storage.Items)
                {
                    if (item == null || item.StackCount < 0) return null;
                    if (item.Id == id || (production && item.Id == custom)) count += item.StackCount;
                }
            }
            return (int)Math.Min(count, int.MaxValue);
        }
    }
}
