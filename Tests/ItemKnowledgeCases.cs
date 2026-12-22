namespace MGSC
{
    using System.Collections.Generic;
    public enum WeaponClass { None, Axe = 5, Pistol = 20, AssaultRifle = 23, GrenadeLauncher = 31 }
    public interface IArmorRecord { }
    public class ArmorRecord : IArmorRecord { }
    public class HelmetRecord : IArmorRecord { }
    public class LeggingsRecord : IArmorRecord { }
    public class BootsRecord : IArmorRecord { }
    public class ArmorSetRecord { public List<string> Items { get; set; } }
    public class WeaponRecord
    {
        public WeaponClass WeaponClass { get; set; }
        public string RequiredAmmo { get; set; }
        public string DefaultAmmoId { get; set; }
        public string DefaultGrenadeId { get; set; }
        public List<string> Traits { get; set; }
    }
    public class ThrowingWeaponRecord { public List<string> Traits { get; set; } }
    public class AmmoRecord { }
    public class ConsumableRecord { }
    public class ModdedFuelRecord { }
    public class BasePickupItemRecord {}
    public class ItemRecord : BasePickupItemRecord { public int InventoryWidthSize=1; public int Weight=1; }
    public class BasePickupItem {}
    public class DatadiskComponent { public string UnlockId; public void SetUnlockId(string id) => UnlockId=id; }
    public class PickupItem : BasePickupItem
    {
        public PickupItem(string id, int width, int weight) {}
        public DatadiskComponent Component;
        public void Add(BasePickupItemRecord part,bool primary) {}
        public void Add(DatadiskComponent disk) => Component=disk;
    }
    public class ItemFactory { public BasePickupItem CreateForInventory(string id,bool a,bool b) { Calls++;return null; } public int Calls; }
    public static class SingletonMonoBehaviour<T> where T:new() { public static T Instance = new T(); }
    public class Disks
    {
        public CompositeItemRecord Disk;
        public CompositeItemRecord GetRecord(string id, bool silent) => Disk;
    }
    public class CompositeItemRecord
    {
        public object PrimaryRecord => Records[0];
        public readonly List<object> Records;
        public CompositeItemRecord(params object[] values) { Records = new List<object>(values); }
        public T GetRecord<T>() where T : class { foreach(var record in Records) if (record is T) return (T)record; return null; }
    }
    public class DatadiskRecord : ItemRecord { public int UnlockType { get; set; } public List<string> UnlockIds { get; set; } }
    public class Sets { public readonly List<ArmorSetRecord> Records = new List<ArmorSetRecord>(); }
    public static class Data { public static Disks Items = new Disks(); public static Sets ArmorSets = new Sets(); }
}
namespace ItemIntelligence
{
    public static partial class ModMain
    {
        private static readonly HashSet<string> KnownItemIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, object> ItemRecordsById = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, int> BrowserCatalogCategoryByItem = new Dictionary<string, int>();
        private static readonly Dictionary<string, int> levels = new Dictionary<string, int>();
        private static string _compatAssemblySha256="fixture";
        private static class Game11
        {
            public enum Feature { ChipPreview }
            public static bool Allows(string sha, Feature f) => sha=="fixture";
        }
        private static readonly Dictionary<string, bool> learned = new Dictionary<string, bool>();
        private static string language = "en";
        private static int _browserCatalogCategory, checks;
        private static object GetMember(object obj, string key)
        {
            if (obj == null) return null;
            var property = obj.GetType().GetProperty(key);
            return property == null ? null : property.GetValue(obj, null);
        }
        private static string GetStringMember(object obj, string key) { return GetMember(obj, key) as string; }
        private static string FirstNonEmpty(params string[] values) { foreach (string value in values) if (!string.IsNullOrEmpty(value)) return value; return string.Empty; }
        private static string GetItemId(object obj) { return obj as string; }
        private static string ConvertToStableString(object obj) { return Convert.ToString(obj, CultureInfo.InvariantCulture); }
        private static string NormalizeGameText(string text) { return text ?? string.Empty; }
        private static string LocalizeItem(string id) { return id; }
        private static string LocalizeCandidates(string[] keys, string fallback)
        {
            if (keys[0] == "weapon.class.AssaultRifle") return language == "zh" ? "突击步枪" : "Assault Rifle";
            return fallback;
        }
        private static string LocalizeWeaponModePayloadTrait(string id)
        {
            if (id == "suppressor") return language == "zh" ? "消音器" : "Suppressor";
            if (id == "laser_sight") return language == "zh" ? "激光瞄准器" : "Laser Sight";
            return id;
        }
        private static string Ui(string key) { return key; }
        private static CultureInfo GetUiNumberCulture() { return CultureInfo.InvariantCulture; }
        private static string GetUiPercentSuffix() { return "%"; }
        private static int GetExactItemTechLevel(string id) { int level; return levels.TryGetValue(id, out level) ? level : 0; }
        private static bool TryGetExactItemTechLevel(string id, out int level) { return levels.TryGetValue(id, out level); }
        private static string ResolveStaticRelationItemId(string id) { return id; }
        private static bool? IsProductionItemUnlocked(string id) { bool value; return learned.TryGetValue(id, out value) ? (bool?)value : null; }
        private static void Check(bool condition, string label) { checks++; if (!condition) throw new Exception("Item knowledge: " + label); }
        private static void Put(string id, object record) { KnownItemIds.Add(id); ItemRecordsById[id] = record; }
        private static void Chip(string id, int type, params string[] pool)
        {
            AnalyzeDatadiskGraph(id, new CompositeItemRecord(new DatadiskRecord { UnlockType = type, UnlockIds = new List<string>(pool) }));
        }
        private static void Chance(string chip, string item, int hits, int total)
        {
            int actualHits, actualTotal; float percent;
            Check(TryGetDatadiskUnlockChance(chip, item, out actualHits, out actualTotal, out percent) &&
                actualHits == hits && actualTotal == total && Math.Abs(percent - 100f * hits / total) < 0.001f, "original chip pool probability " + item);
        }
        private static bool Search(string item, string query)
        {
            int score;
            return BrowserAdvancedSearchMatches(item, NormalizeBrowserSearchText("Model Orion"), NormalizeBrowserSearchText(item), ParseBrowserAdvancedSearchQuery(query), out score);
        }
        public static int VerifyDiskTable(string[] lines)
        {
            ProductionDatadiskItemIds.Clear(); DatadisksByUnlockedItem.Clear(); ItemsUnlockedByDatadisk.Clear();
            UnlockHitCountsByDatadisk.Clear(); UnlockPoolSizeByDatadisk.Clear();
            ResetDatadiskUnlockExpansion(); _chipUnlockChanceContractVerified=true;
            bool section=false;
            int count=0;
            foreach(string line in lines)
            {
                string[] row=line.Split('\t');
                if(row[0].StartsWith("#")) { section=row[0]=="#datadisks"; continue; }
                if(!section || row.Length<11 || row[0]=="" || row[0]=="Id") continue;
                count++;
                var ids=new List<string>(row[10].Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries));
                bool production=row[9]=="ProductionItem";
                foreach(string item in ids) Put(item,new object());
                var record=new DatadiskRecord { UnlockType=production?0:1, UnlockIds=ids };
                var composite=new CompositeItemRecord(record);
                if(row[0]=="low_chip")
                    composite.Records.Add(new DatadiskRecord { UnlockType=0,UnlockIds=new List<string>{"rwa_military_pistol_1"} });
                if(row[0]=="low_chip")
                {
                    Data.Items.Disk=composite;
                    string other="worker_pistol_1";
                    var a=CreateBrowserTooltipPreviewItem("low_chip","stationary_turret") as PickupItem;
                    var b=CreateBrowserTooltipPreviewItem("low_chip",other) as PickupItem;
                    Check(a?.Component.UnlockId=="stationary_turret" && b?.Component.UnlockId==other && a!=b,
                        "each low chip preview carries its own exact roll");
                    Check(CreateBrowserTooltipPreviewItem("low_chip","rwa_military_pistol_1")==null &&
                        CreateBrowserTooltipPreviewItem("low_chip")==null && SingletonMonoBehaviour<ItemFactory>.Instance.Calls==0,
                        "no duplicate slot, random chip or RNG side effect");
                    _compatAssemblySha256="unknown";
                    Check(CreateBrowserTooltipPreviewItem("low_chip","stationary_turret")==null,"preview shield");
                    _compatAssemblySha256="fixture";
                    record.UnlockType=1;
                    Check(CreateBrowserTooltipPreviewItem("low_chip","stationary_turret")==null,"wrong kind");
                    record.UnlockType=0;
                }
                AnalyzeDatadiskGraph(row[0],composite);
                Check(ProductionDatadiskItemIds.Contains(row[0])==production,"disk type "+row[0]);
                if(!production) continue;
                foreach(string item in new HashSet<string>(ids))
                {
                    Chance(row[0],item,ids.FindAll(x=>x==item).Count,ids.Count);
                    Check(RecipeChipUnlockId(row[0],item)==item && DatadisksByUnlockedItem[item].Contains(row[0]) &&
                        ItemsUnlockedByDatadisk[row[0]].Contains(item),"round trip "+item);
                }
            }
            Check(count==18 && ProductionDatadiskItemIds.Count==16,"all vanilla disk types");
            Chance("low_chip","stationary_turret",1,57);
            Check(!ItemsUnlockedByDatadisk["low_chip"].Contains("rwa_military_pistol_1"),"real pool ignores duplicate");
            return count;
        }

        public static int[] RunItemKnowledgeCases()
        {
            Put("chest", new CompositeItemRecord(new ArmorRecord())); Put("helmet", new HelmetRecord());
            Put("legs", new LeggingsRecord()); Put("boots", new BootsRecord());
            Put("unrelated", new ArmorRecord()); Put("standalone", new ArmorRecord()); Put("ammo", new object()); Put("grenade", new object());
            Data.ArmorSets.Records.Add(new ArmorSetRecord { Items = new List<string> { "chest", "helmet", "legs", "boots", "boots", "missing" } });
            Data.ArmorSets.Records.Add(new ArmorSetRecord { Items = new List<string> { "helmet", "unrelated" } });
            _chipUnlockChanceContractVerified = true;
            Chip("armor_chip", 0, "chest", "chest", "standalone");
            Check(RecipeChipUnlockId("armor_chip", "boots") == "chest", "set points to the rolled piece");
            Put("stationary_turret", new object()); Put("rwa_military_pistol_1", new object());
            var first = new DatadiskRecord { UnlockType = 0, UnlockIds = new List<string> { "stationary_turret" } };
            for (int n=1;n<57;n++) first.UnlockIds.Add("other_"+n);
            var second = new DatadiskRecord { UnlockType = 0, UnlockIds = new List<string> { "rwa_military_pistol_1" } };
            AnalyzeDatadiskGraph("low_chip", new CompositeItemRecord(new object(), first, second));
            Chance("low_chip","stationary_turret",1,57);
            Check(!DatadisksByUnlockedItem.ContainsKey("rwa_military_pistol_1") &&
                !ItemsUnlockedByDatadisk["low_chip"].Contains("rwa_military_pistol_1") &&
                RecipeChipUnlockId("low_chip","stationary_turret") == "stationary_turret", "secondary disk cannot add a link");
            AnalyzeDatadiskGraph("non_production", new CompositeItemRecord(new DatadiskRecord {UnlockType=1}, first));
            Check(!ProductionDatadiskItemIds.Contains("non_production"), "winner determines unlock type");
            var prepended = new CompositeItemRecord(first);
            prepended.Records.Insert(0, second);
            AnalyzeDatadiskGraph("override", prepended);
            Chance("override","rwa_military_pistol_1",1,1);
            Check(!ItemsUnlockedByDatadisk["override"].Contains("stationary_turret"), "star override takes precedence");
            foreach (string id in new string[] { "chest", "helmet", "legs", "boots" })
            {
                Check(GetPrimaryDatadiskForItem(id) == "armor_chip", "all set pieces link to the chip: " + id);
                Chance("armor_chip", id, 2, 3);
            }
            Check(!DatadisksByUnlockedItem.ContainsKey("missing"), "unknown set members excluded");
            Check(GetDatadiskUnlockOutputs("chest").Count == 4, "set members deduplicated");
            Check(!GetDatadiskUnlockOutputs("helmet").Contains("unrelated"), "first matching set follows vanilla");
            learned["boots"] = true; learned["helmet"] = false;
            Check(GetDatadiskStatus("boots", "armor_chip") == 1 && GetDatadiskStatus("helmet", "armor_chip") == -1, "each recipe keeps its own learned state");
            Check(GetDatadiskStatus("legs", "armor_chip") == 2, "unknown learned state stays neutral");
            var family=new List<string>{"boots","helmet"};
            Check(GetFamilyDatadiskStatus(family,"armor_chip")==2, "partially learned group has no definitive marker");
            learned["helmet"]=true;
            Check(GetFamilyDatadiskStatus(family,"armor_chip")==1,"all variants known");
            learned["boots"]=learned["helmet"]=false;
            Check(GetFamilyDatadiskStatus(family,"armor_chip")==-1,"all variants locked");
            learned["boots"]=true;
            Put("gun", new CompositeItemRecord(new WeaponRecord { WeaponClass = WeaponClass.Pistol, RequiredAmmo = "Bullets", DefaultAmmoId = "ammo" }));
            Put("launcher", new WeaponRecord { WeaponClass = WeaponClass.GrenadeLauncher, DefaultGrenadeId = "grenade", DefaultAmmoId = "ammo" });
            Put("implicit", new WeaponRecord { WeaponClass = WeaponClass.Axe, DefaultAmmoId = "ammo" });
            Chip("gun_chip", 0, "gun", "ammo", "launcher", "implicit", "unknown");
            Chance("gun_chip", "ammo", 2, 5); Chance("gun_chip", "grenade", 1, 5);
            Chance("gun_chip", "gun", 1, 5); Chance("gun_chip", "launcher", 1, 5);
            Check(GetDatadiskUnlockOutputs("implicit").Count == 1, "implicit payload is not a separate recipe unlock");
            Check(!GetDatadiskUnlockOutputs("launcher").Contains("ammo"), "launcher unlocks its default grenade only");
            Check(!DatadisksByUnlockedItem.ContainsKey("unknown"), "unknown raw entry keeps weight without a false link");
            Chip("mercenary", 1, "chest"); Check(!ItemsUnlockedByDatadisk.ContainsKey("mercenary"), "non-production chips excluded");
            _chipUnlockChanceContractVerified = false;
            int h, t; float p;
            Check(!TryGetDatadiskUnlockChance("armor_chip", "boots", out h, out t, out p), "unverified probability fails closed");
            Data.ArmorSets.Records.Clear();
            Data.ArmorSets.Records.Add(new ArmorSetRecord { Items = new List<string> { "chest", "unrelated" } });
            ResetDatadiskUnlockExpansion();
            Check(RecipeChipUnlockId("low_chip","stationary_turret") == "", "variant reset");
            Check(GetDatadiskUnlockOutputs("chest").Count == 2 && !GetDatadiskUnlockOutputs("chest").Contains("boots"), "reset drops stale armor expansion");
            int chipChecks = checks;

            Put("odd_model", new CompositeItemRecord(new WeaponRecord { WeaponClass = WeaponClass.AssaultRifle, Traits = new List<string> { "suppressor", "laser_sight" } }));
            Put("axe_model", new WeaponRecord { WeaponClass = WeaponClass.Axe });
            Put("not_a_weapon", new object()); levels["odd_model"] = 6;
            Put("throwing_knife", new ThrowingWeaponRecord { Traits = new List<string> { "suppressor" } });
            BrowserCatalogCategoryByItem["odd_model"] = 1;
            foreach (string id in new string[] { "odd_model", "axe_model", "not_a_weapon" }) IndexBrowserAdvancedSearchMetadata(id);
            IndexBrowserAdvancedSearchMetadata("throwing_knife");
            Check(Search("throwing_knife", "weapon:ThrowingWeapon perk:suppressor"), "throwing weapon classes and traits are indexed");
            Check(Search("odd_model", "Assault Rifle"), "plain class search does not need an item-ID keyword");
            Check(Search("odd_model", "suppressor") && Search("odd_model", "laser sight"), "plain translated perk search");
            Check(Search("odd_model", "Orion suppressor"), "plain name and perk combine");
            Check(Search("odd_model", "weapon:AssaultRifle perk:suppressor tech:>=5"), "class perk and tech combine");
            Check(Search("odd_model", "class:\"Assault Rifle\" trait:\"Laser Sight\""), "quoted aliases parse correctly");
            Check(Search("odd_model", "type:WeaponRecord") && Search("odd_model", "type:CompositeItemRecord"), "wrapper and component");
            Put("medium_basic_ammo", new CompositeItemRecord(new AmmoRecord(), null, new ModdedFuelRecord()));
            Put("sorbent_test", new CompositeItemRecord(new object(), new ConsumableRecord()));
            BrowserCatalogCategoryByItem["medium_basic_ammo"] = 3;
            levels["medium_basic_ammo"] = 2;
            IndexBrowserAdvancedSearchMetadata("medium_basic_ammo");
            IndexBrowserAdvancedSearchMetadata("sorbent_test");
            Check(Search("medium_basic_ammo", "type:ammo id:medium_basic_ammo tech:2 cat:ammo"), "primary type and independent filters");
            Check(Search("medium_basic_ammo", "type:ammo type:moddedfuel"), "additional mod component after null");
            Check(Search("sorbent_test", "type:consumable") && !Search("medium_basic_ammo", "type:consumable"), "secondary component scoped to one record");
            Check(!Search("medium_basic_ammo", "type:ammo cat:weapon") && !Search("medium_basic_ammo", "type:ammo tech:>2"), "type does not override other filters");
            Check(Search("odd_model", "type:AssaultRifle"), "type also accepts weapon classes");
            Check(Search("odd_model", "id:odd name:Orion cat:weapon"), "existing field filters remain available");
            Check(!Search("odd_model", "weapon:Pistol") && !Search("odd_model", "perk:cleave"), "unrelated classes and perks excluded");
            Check(!Search("not_a_weapon", "perk:suppressor") && !Search("axe_model", "perk:suppressor"), "perk metadata cannot leak to other items");
            Check(!Search("odd_model", "perk:suppressor perk:cleave"), "all requested perks are required");
            Check(!Search("odd_model", "name:suppressor") && !Search("odd_model", "id:suppressor"), "name and ID operators keep their scope");
            Check(!Search("odd_model", "weapon:AssaultRifle tech:no"), "invalid numeric filter fails closed");
            language = "zh"; ResetBrowserAdvancedSearchIndexState();
            Check(BrowserWeaponPerkTerms.Count == 0 && BrowserWeaponClassTerms.Count == 0, "language reset clears weapon search metadata");
            IndexBrowserAdvancedSearchMetadata("odd_model");
            IndexBrowserAdvancedSearchMetadata("axe_model");
            Check(Search("odd_model", "突击步枪") && Search("odd_model", "消音器"), "Chinese class and perk names are searchable");
            Check(Search("odd_model", "weapon:突击步枪 perk:消音器") && Search("odd_model", "突击步枪 激光瞄准器"), "Chinese filters combine");
            Check(Search("odd_model", "perk:laser_sight"), "stable perk IDs remain available in another language");
            _browserCatalogCategory = 1; _browserCatalogWeaponClass = "AssaultRifle";
            Check(BrowserCatalogItemMatchesWeaponClass("odd_model") && !BrowserCatalogItemMatchesWeaponClass("axe_model"), "catalog class comes from records");
            Check(!BrowserCatalogItemMatchesWeaponClass("not_a_weapon"), "missing weapon class cannot pass the filter");
            _browserCatalogCategory = 2; Check(BrowserCatalogItemMatchesWeaponClass("not_a_weapon"), "weapon filter does not leak to other categories");
            _browserCatalogCategory = 0; Check(BrowserCatalogItemMatchesWeaponClass("not_a_weapon"), "all-items category remains unfiltered");
            _browserCatalogCategory = 1; _browserCatalogWeaponClass = string.Empty;
            Check(BrowserCatalogItemMatchesWeaponClass("axe_model"), "all weapon types clears the filter");
            return new int[] { chipChecks, checks - chipChecks };
        }
    }
}
