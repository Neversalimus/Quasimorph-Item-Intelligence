namespace ItemIntelligence
{
    using System;
#if QII_UNITY_6000_6
    using MGSC;
#endif
    using System.Collections.Generic;
    using System.Reflection;

    // One immutable metadata audit per subsystem. Neither a hash match nor the
    // presence of a method with the right name suffices. Mutable session data
    // still goes through the individual readers and their circuit breakers.
    internal static class Game11
    {
        internal const string Sha = "DB6DF02425391BD55A5E07376A2847066822175BA32906FF6A8880F8AECC707E";
        internal enum Feature { Trade, Cargo, Modifiers, Containers, Scavengers, StartingPools, Body, Upgrades, NpcAmmo, TooltipMore, Recipes, TradeAccess, GiftStack, ChipPreview, StationLinks }
        private static readonly Dictionary<Feature, bool> Results = new Dictionary<Feature, bool>();

        internal static bool Allows(string sha, Feature feature)
        {
            if (!string.Equals(sha, Sha, StringComparison.OrdinalIgnoreCase)) return false;
            bool ok;
            if (Results.TryGetValue(feature, out ok)) return ok;
            try { ok = Check(feature); }
            catch (Exception) { ok = false; }
            Results.Add(feature, ok);
            return ok;
        }

        internal static string Summary(string sha)
        {
            if (!string.Equals(sha, Sha, StringComparison.OrdinalIgnoreCase)) return "not applicable";
            List<string> text = new List<string>();
            foreach (Feature feature in Enum.GetValues(typeof(Feature)))
                text.Add(feature + "=" + (Allows(sha, feature) ? "OK" : "BLOCKED"));
            return string.Join(", ", text.ToArray());
        }

        private static bool Check(Feature feature)
        {
#if QII_UNITY_6000_6
            switch (feature)
            {
                case Feature.GiftStack:
                    return Member(typeof(GlobalSettings), "DeathGiftId", typeof(string)) &&
                        typeof(IStackableRecord).IsAssignableFrom(typeof(AmmoRecord)) &&
                        Method(typeof(ItemFactory), "GetMaxStackSize", typeof(short), false, typeof(IStackableRecord));
                case Feature.ChipPreview:
                    return Member(typeof(DatadiskComponent), "UnlockId", typeof(string)) &&
                        Method(typeof(DatadiskComponent), "SetUnlockId", typeof(void), false, typeof(string));
                case Feature.StationLinks:
                    return Member(typeof(Station), "Id", typeof(string)) &&
                        Member(typeof(Station), "SpaceObjectId", typeof(string)) &&
                        Member(typeof(Station), "OwnerFactionId", typeof(string)) &&
                        Member(typeof(Station), "CurrentReceipts", typeof(List<string>)) &&
                        Member(typeof(Stations), "Values", typeof(List<Station>)) &&
                        Member(typeof(SpaceObjects), "Values", typeof(Dictionary<string, SpaceObject>)) &&
                        Member(typeof(SpaceObject), "ID", typeof(string)) &&
                        Member(typeof(SpaceObject), "Available", typeof(bool)) &&
                        Member(typeof(SpaceObject), "IsDestroyed", typeof(bool)) &&
                        Member(typeof(StarmapScreen), "SelectedDestinationId", typeof(string)) &&
                        Member(typeof(SpaceStationsWindow), "SpaceStationPanels", typeof(IEnumerable<SpaceStationPanel>)) &&
                        Member(typeof(SpaceStationPanel), "Station", typeof(Station)) &&
                        Method(typeof(SpaceStationPanel), "Select", typeof(void), false) &&
                        Method(typeof(SpaceStationPanel), "Diselect", typeof(void), false) &&
                        Method(typeof(MGSC.Navigation), "Select", typeof(void), false, typeof(Navigable));
                case Feature.Recipes:
                    return Member(typeof(WorkbenchReceiptRecord), "RequiredPerks", typeof(Dictionary<string, int>)) &&
                        Member(typeof(WorkbenchReceiptRecord), "AllowedWorkbenches", typeof(List<string>)) &&
                        Member(typeof(ItemProduceReceipt), "ProduceTimeInHours", typeof(float)) &&
                        Member(typeof(MagnumProgression), "HasAugmentationsDepartment", typeof(bool)) &&
                        Member(typeof(MagnumProgression), "HasProdlineDepartment", typeof(bool)) &&
                        Member(typeof(MagnumCargo), "UnlockedProductionItems", typeof(List<string>)) &&
                        Member(typeof(Station), "CurrentReceipts", typeof(List<string>)) &&
                        Method(typeof(MagnumCargoSystem), "GetAvailableCargoStorages", typeof(List<ItemStorage>),
                            true, typeof(MagnumCargo)) &&
                        Method(typeof(ItemProductionSystem), "GetCustomId", typeof(string), true, typeof(string)) &&
                        Method(typeof(PerkSystem), "GetPerkParameterSumInt", typeof(int), true,
                            typeof(CreatureData), typeof(string), typeof(WeaponClass), typeof(WeaponSubClass));
                case Feature.TradeAccess:
                    return Member(typeof(GlobalSettings), "TradeMinReputationToBuy", typeof(int)) &&
                        Member(typeof(GlobalSettings), "TradeMinReputationToSell", typeof(int)) &&
                        Member(typeof(GlobalSettings), "TradeMinReputationToExchange", typeof(int)) &&
                        Member(typeof(FactionRecord), "CanBeTraded", typeof(bool)) &&
                        Member(typeof(Faction), "PlayerReputation", typeof(float)) &&
                        Member(typeof(MagnumProgression), "TradeShuttleContraband", typeof(bool)) &&
                        Method(typeof(StationSystem), "GetStationStatus", typeof(StationStatus), true,
                            typeof(Missions), typeof(Factions), typeof(SpaceTime), typeof(Station));
                case Feature.TooltipMore:
                    return Method(typeof(InputController), "IsKey", typeof(bool), false,
                            typeof(string), typeof(string), typeof(bool)) &&
                        Method(typeof(TooltipFactory), "BuildItemAdditionalTooltip", typeof(void), false) &&
                        Method(typeof(TooltipFactory), "RestoreItemTooltip", typeof(void), false) &&
                        Member(typeof(TooltipFactory), "IsShowingItemTooltip", typeof(bool)) &&
                        Member(typeof(TooltipFactory), "IsTooltipWithAdditHintActive", typeof(bool)) &&
                        Member(typeof(PropertiesTooltip), "IsAdditionalTooltip", typeof(bool));
                case Feature.Trade:
                    return Method(typeof(TradeSystem), "GetBuyPrice", typeof(int), true, typeof(MagnumProgression),
                        typeof(Factions), typeof(ItemsPrices), typeof(Station), typeof(Dictionary<string, int>)) &&
                        Method(typeof(TradeSystem), "GetItemSellPrice", typeof(int), true, typeof(MagnumProgression),
                        typeof(Faction), typeof(Station), typeof(ItemsPrices), typeof(string), typeof(bool)) &&
                        Method(typeof(TradeSystem), "GetItemSellTradePoints", typeof(int), true, typeof(MagnumProgression),
                        typeof(Faction), typeof(Station), typeof(ItemsPrices), typeof(Difficulty), typeof(BasePickupItem),
                        typeof(Dictionary<string, int>), typeof(bool)) &&
                        Method(typeof(ItemStorage), "CountItems", typeof(int), false, typeof(string)) &&
                        Member(typeof(Station), "InternalStorage", typeof(ItemStorage)) &&
                        Member(typeof(Station), "ConsumableItems", typeof(Dictionary<string, float>)) &&
                        Member(typeof(Station), "OwnerFactionId", typeof(string)) &&
                        Member(typeof(Station), "CurrentReceipts", typeof(List<string>));
                case Feature.Cargo:
                    return Method(typeof(MagnumCargoSystem), "AddCargo", typeof(void), true,
                        typeof(MagnumCargo), typeof(SpaceTime), typeof(BasePickupItem), typeof(ItemStorage), typeof(bool), typeof(bool)) &&
                        Method(typeof(ItemFactory), "CreateForInventory", typeof(BasePickupItem), false,
                            typeof(string), typeof(bool), typeof(bool));
                case Feature.Modifiers:
                    return Method(typeof(CreatureData), "GetAdditionalStorageDropBonusExpected", typeof(float), false) &&
                        Method(typeof(CreatureData), "GetAdditionalCorpseDropBonus", typeof(int), false) &&
                        Method(typeof(CreatureData), "GetAdditionalImplantDropChance", typeof(float), false) &&
                        Method(typeof(CreatureData), "RollExpectedCount", typeof(int), true, typeof(float));
                case Feature.Containers:
                    return Method(typeof(ContainerItemDropCollection), "GetDrop", typeof(List<Tuple<float, string>>),
                            false, typeof(string), typeof(string)) &&
                        Method(typeof(ContainerItemDropCollection), "GetDropBiomes", typeof(IEnumerable<string>), false, typeof(string)) &&
                        Member(typeof(ObstacleContainerRecord), "ManualDropItemCount", typeof(IntRange)) &&
                        Member(typeof(TrashRecord), "SubType", typeof(TrashSubtype)) &&
                        Enum.IsDefined(typeof(TrashSubtype), "QuestItem") &&
                        Method(typeof(SpawnSystem), "SpawnManualItemDropForContainers", typeof(void), true,
                            typeof(RaidMetadata), typeof(MapObstacles), typeof(ItemsPrices), typeof(DebugData), typeof(int),
                            typeof(int).MakeByRefType(), typeof(List<ItemClass>), typeof(int).MakeByRefType(), typeof(float));
                case Feature.Scavengers:
                    return Member(typeof(Missions), "Values", typeof(List<Mission>)) &&
                        Member(typeof(Missions), "Reversed", typeof(List<Mission>)) &&
                        Method(typeof(Missions), "Get", typeof(Mission), false, typeof(string), typeof(bool)) &&
                        Method(typeof(Missions), "Get", typeof(Mission), false, typeof(string), typeof(string), typeof(bool)) &&
                        Method(typeof(MissionSystem), "MissionFinishedByPlayer", typeof(void), true,
                        typeof(Missions), typeof(Stations), typeof(MagnumCargo), typeof(MagnumProgression), typeof(SpaceTime),
                        typeof(PopulationDebugData), typeof(TravelMetadata), typeof(Factions), typeof(ItemsPrices),
                        typeof(Difficulty), typeof(Mission)) &&
                        Member(typeof(StationTypeRecord), "ItemDropCategories", typeof(List<string>)) &&
                        Member(typeof(FactionRecord), "ItemDropCategories", typeof(List<string>));
                case Feature.StartingPools:
                    return Method(typeof(MagnumCargoSystem), "GenerateStartingItems", typeof(void), true,
                        typeof(MagnumCargo), typeof(SpaceTime), typeof(Difficulty)) &&
                        Method(typeof(FactionDropCollection), "GetRawData", typeof(Dictionary<int, List<ContentDropRecord>>),
                            false, typeof(string)) && Member(typeof(ContentDropRecord), "ContentIds", typeof(List<string>));
                case Feature.Body:
                    return Method(typeof(CreatureSystem), "GenerateAugmentations", typeof(void), true, typeof(PerkFactory),
                        typeof(CreatureData), typeof(MobClassRecord), typeof(string), typeof(int)) &&
                        Method(typeof(AugmentationSystem), "TryApplyGeneratedAugmentation", typeof(bool), true, typeof(CreatureData), typeof(string)) &&
                        Method(typeof(AugmentationSystem), "TryApplyGeneratedImplant", typeof(bool), true, typeof(PerkFactory),
                            typeof(CreatureData), typeof(string)) &&
                        Member(typeof(WoundSlotRecord), "AmputatedDrop", typeof(List<Tuple<float, string>>));
                case Feature.Upgrades:
                    return Member(typeof(MagnumProjectPrice), "ItemsGrades", typeof(Dictionary<string, int>)) &&
                        Member(typeof(ItemProduceReceipt), "ModifyItemsGrades", typeof(Dictionary<string, int>)) &&
                        Method(typeof(MagnumDevelopmentSystem), "GetItemProjectType", typeof(MagnumProjectType), true, typeof(string));
                case Feature.NpcAmmo:
                    return Method(typeof(CreatureSystem), "SpawnAdditionalAmmo", typeof(void), true, typeof(Monster)) &&
                        Method(typeof(CreatureSystem), "GetAdditionalAmmoRateFactor", typeof(int), true, typeof(WeaponRecord)) &&
                        Member(typeof(MobClassRecord), "AdditAmmo", typeof(IntRange)) &&
                        Member(typeof(IntRange), "Min", typeof(int)) && Member(typeof(IntRange), "Max", typeof(int)) &&
                        Member(typeof(MobClassRecord), "BodyTypes", typeof(List<string>)) &&
                        Member(typeof(BodyTypeRecord), "HasInventoryWeaponSlots", typeof(bool)) &&
                        Method(typeof(Inventory), "TakeOrEquip", typeof(bool), false,
                            typeof(BasePickupItem), typeof(bool), typeof(bool)) &&
                        Member(typeof(WeaponComponent), "RequireAmmo", typeof(bool)) &&
                        Member(typeof(WeaponRecord), "RequiredAmmo", typeof(string)) &&
                        Member(typeof(WeaponRecord), "DefaultAmmoId", typeof(string)) &&
                        Member(typeof(WeaponRecord), "Firemodes", typeof(List<string>)) &&
                        Member(typeof(FireModeRecord), "AmmoPerShot", typeof(int));
            }
#endif
            return false;
        }

        private static bool Member(Type type, string name, Type expected)
        {
            FieldInfo field = type.GetField(name);
            if (field != null) return !field.IsStatic && field.FieldType == expected;
            PropertyInfo property = type.GetProperty(name);
            return property != null && property.GetGetMethod() != null && !property.GetGetMethod().IsStatic &&
                property.PropertyType == expected && property.GetIndexParameters().Length == 0;
        }

        private static bool Method(Type type, string name, Type result, bool isStatic, params Type[] args)
        {
            BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic |
                (isStatic ? BindingFlags.Static : BindingFlags.Instance);
            MethodInfo method = type.GetMethod(name, flags | BindingFlags.ExactBinding, null, args, null);
            if (method == null || method.ReturnType != result) return false;
            ParameterInfo[] actual = method.GetParameters();
            if (actual.Length != args.Length) return false;
            for (int i = 0; i < args.Length; i++)
                if (actual[i].ParameterType != args[i]) return false;
            return true;
        }
    }
}
