// Read-only, isolated adapter fixtures. Unity's rendering, loader, and saves
// are deliberately outside this suite. Run with Run-CampaignAccuracyTests.ps1.
using System;
using System.Linq;
using System.IO;
using System.Globalization;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace ItemIntelligence
{
    public static partial class ModMain
    {
        // ACTUAL MEMBERS

        private static int assertions;
        private static void Check(bool ok, string label)
        {
            assertions++;
            if (!ok) throw new Exception(label);
        }

        private static string root;
        private static string[] Tokens(string text) { return text.Split(' ', StringSplitOptions.RemoveEmptyEntries); }
        private static IEnumerable<string[]> Rows(string file, string section)
        {
            bool inside = false, header = false;
            foreach (var line in File.ReadLines(Path.Combine(root, "config_" + file + ".txt")))
            {
                var row = line.Split('\t');
                if (row[0].StartsWith("#")) { inside = row[0] == "#" + section; header = inside; continue; }
                if (!inside || line.Trim().Length == 0) continue;
                if (header) { header = false; continue; }
                // The leading star attaches an additional record to an item.
                if (file=="items") row[0] = row[0].TrimStart('*');
                yield return row;
            }
        }

        private static List<object> Quantities(string text)
        {
            string[] v = Tokens(text);
            var items = new List<object>();
            for (int i=0; i<v.Length; i+=2)
                items.Add(new { ItemId = v[i], Count = int.Parse(v[i+1], CultureInfo.InvariantCulture) });
            return items;
        }

        private sealed record DataEntry(string Key, object Value);
        private static class Data
        {
            public static readonly List<DataEntry> ProduceReceipts = new(), WorkbenchReceipts = new(), BarterReceipts = new(), Factions = new();
            public static readonly Global Global = new();
            public static readonly ItemsCollection Items = new();
        }
        private sealed class Global
        {
            public int MaxTechLevel = 10, TradeMinReputationToSell = 0, TradeMinReputationToBuy = 0, TradeMinReputationToExchange = -35;
        }
        private static object GetStaticMember(Type t, string field) => t.GetField(field).GetValue(null);
        private static List<DataEntry> EnumerateData(object o) => (List<DataEntry>)o;
        private static object GetMember(object o, string name) =>
            o?.GetType().GetProperty(name)?.GetValue(o) ?? o?.GetType().GetField(name)?.GetValue(o);
        private static string GetStringMember(object o, string name) => GetMember(o,name) as string;
        private static bool? GetBoolMember(object o, string name) => GetMember(o,name) as bool?;
        private static string FirstNonEmpty(params string[] values) => values.FirstOrDefault(s => !string.IsNullOrEmpty(s));
        private static string GetItemId(object o) => o as string;
        private static string GetItemIdDeep(object o,int depth) => o as string;
        private static bool TryToInt(object o, out int i) { i = o is int n ? n : -1; return o is int; }
        private static List<string> ExtractStringIds(object o) => (o as string[])?.ToList() ?? new();
        private static IEnumerable<string> ExtractStableStringSet(object o) => (string[])o;
        private static string Ui(string key) => key;
        private static string LocalizeItem(string id) => id;
        private static string LocalizeKind(string id, bool ru) => id;
        private static string LocalizeMagnumPerk(string id) => id;
        private static string LocalizeCandidates(string[] keys, string raw) => keys[0];
        private static CultureInfo GetUiNumberCulture() => CultureInfo.InvariantCulture;
        private static string GetPrimaryDatadiskForItem(string id) => DatadisksByUnlockedItem.GetValueOrDefault(id)?.FirstOrDefault() ?? "";
        private static string RecipeChipUnlockId(string chip,string output) =>
            DatadiskVariants.GetValueOrDefault(chip)?.GetValueOrDefault(output)?.FirstOrDefault() ?? "";
        private static Dictionary<string,List<string>> DatadisksByUnlockedItem = new();
        private static Dictionary<string,Dictionary<string,List<string>>> DatadiskVariants = new();
        private static bool? IsProductionItemUnlocked(string id) => null;
        private static readonly List<string> BrowserLines = new();
        private static class BrowserLine
        {
            public static string Normal(string a, string b) => a+"="+b;
            public static string FullNote(string value) => value;
            public static string Item(string a, string b) => Normal(a,b);
            public static string RecipeHeader(string a,string b,string chip,int status,string unlock) => Normal(a,b)+"#"+status;
            public static string RecipeChipSource(string chip,string variant,string id) => chip+"->"+variant+"#"+id;
            public static string Header(string a,string b) => Normal(a,b);
            public static string Accent(string a,string b) => Normal(a,b);
            public static string FullSection(string a) => a;
            public static string ItemAction(string a,string b) => Normal(a,b);
            public static string SelectedRecipeItem(string a,string b) => "*"+Normal(a,b);
            public static string StationAction(string a,string b,string id,string owner,int r) => "station/"+a+"="+b+"#"+id+"#"+owner;
            public static string CollapsibleSection(string a,string b,string key) => Normal(a,b)+"#"+key;
            public static string ScavengerMissionRow(string a,string b,string p,string t,string left,string id,int state) => a+"="+b+"="+p;
            public static string ScavengerMissionHeader(params string[] labels) => labels[0];
        }
        private static string _compatAssemblySha256 = "fixture";
        private static bool _compatAmmo = true, _ammoWarmupComplete = true, _ammoWarmupActive = false;
        private static class Game11
        {
            public enum Feature { Recipes, TradeAccess, StationLinks, GiftStack }
            public static bool Allows(string sha, Feature f) => sha == "fixture";
        }
        private sealed class AugmentationRecord {}
        private sealed class ImplantRecord {}
        private sealed class CompositeItemRecord : BasePickupItemRecord
        {
            public List<object> Records = new();
            public object PrimaryRecord => Records.FirstOrDefault();
            public T GetRecord<T>() where T:class => Records.OfType<T>().FirstOrDefault();
        }
        private static readonly Dictionary<string,object> ItemRecordsById = new();
        private sealed class ProduceOrder {}
        private sealed class MagnumCargo
        {
            public List<string> UnlockedProductionItems = new();
            public List<ItemStorage> ShipCargo = new();
            public Dictionary<int,List<ProduceOrder>> ItemProduceOrders = new();
        }
        private sealed class ProxyCorpDepartment { public string ProxyFactionId = ""; }
        private sealed class MagnumProgression
        {
            public bool HasAugmentationsDepartment, TradeShuttleContraband;
            public bool HasProdlineDepartment = true, HasTradeShuttleDepartment = true;
            public float ProdlineSlotsCount = 1, ProdlineQueueCount = 1;
            public ProxyCorpDepartment proxy = new();
            public T GetDepartment<T>() where T:class => proxy as T;
        }
        private sealed class Creatures { public Player Player = new(); }
        private sealed class Player { public CreatureData CreatureData = new(); }
        private sealed class CreatureData
        {
            public Dictionary<string,int> Perks = new();
            public Inventory Inventory = new();
        }
        private sealed class Inventory { public List<ItemStorage> Storages = new(); }
        private static class PerkSystem
        {
            public static int GetPerkParameterSumInt(CreatureData p, string name) => p.Perks.GetValueOrDefault(name);
        }
        private sealed class ItemStorage { public List<BasePickupItem> Items = new(); }
        private sealed record BasePickupItem(string Id, int StackCount, string UnlockId="");
        private static class ItemProductionSystem { public static string GetCustomId(string id) => id + "_custom"; }
        private static class MagnumCargoSystem { public static List<ItemStorage> GetAvailableCargoStorages(MagnumCargo cargo) => cargo.ShipCargo; }
        private static MagnumCargo cargo = new();
        private static Creatures party = null;
        private static object ResolveStateModule(Type t) => t == typeof(MagnumCargo) ? cargo :
            t == typeof(Stations) ? _stationsState : t == typeof(SpaceObjects) ? space :
            t == typeof(Difficulty) ? difficulty : t == typeof(MagnumProgression) ? ship : party;
        private static MagnumProgression ship = new();
        private static object _magnumProgression = ship;

        private sealed class Stations
        {
            public readonly List<Station> Values = new();
            public Station Get(string id, bool log) => Values.FirstOrDefault(x => x.Id == id);
        }
        private sealed record Station(string Id, string OwnerFactionId, List<string> CurrentReceipts, string SpaceObjectId = "");
        private sealed class Factions
        {
            public Dictionary<string,Faction> values = new();
            public Faction Get(string id, bool log) => values.GetValueOrDefault(id);
        }
        private sealed class Faction
        {
            public string Id;
            public int CurrentTechLevel;
            public float PlayerReputation;
            public int PlayerTradePoints = 100;
            public FactionRecord Record = new();
        }
        private sealed class FactionRecord { public bool CanBeTraded = true; }
        private sealed class SpaceTime {}

        private enum StationStatus { Peaceful, LockedAfterCapture, Mission }
        private static class StationSystem
        {
            public static StationStatus status = StationStatus.Peaceful;
            public static StationStatus GetStationStatus(Missions m,Factions f,SpaceTime t,Station s) => status;
        }
        private sealed record LiveMarketEntry(string StationId,string OwnerFactionId,int? StationSellPrice, int OwnerRelation=0, string Label="");
        private static object _stationsState = new Stations(), _factionsState = new Factions();
        private static object _tradeSpaceTimeState = new SpaceTime(), _tradeMissionsState = new Missions();

        private sealed class DropCollection
        {
            public Dictionary<string,List<object>> tables = new();
            public int GetTechLevelLimit(Faction f)
            {
                float rep=f.PlayerReputation;
                return rep < -74 ? 0 : rep < 0 ? 1 : rep < 25 ? 2 : rep < 49 ? 4 : rep < 74 ? 6 : rep < 100 ? 8 : 10;
            }
            public IEnumerable GetTradeItems(Faction f,int tech,string category,bool lockByReputation)
            {
                string name = category.StartsWith("General") ? "General" : f.Id;
                string key = name + "_reward" + category.Replace("General","");
                if (!tables.ContainsKey(key)) tables[key] = Rows("faction_drops","factiondrop_"+key)
                    .Select(x=>(object)new { TechLevel=int.Parse(x[0]), ContentIds=Tokens(x[1]) }).ToList();
                int cap = lockByReputation ? Math.Min(tech,GetTechLevelLimit(f)) : tech;
                return tables[key].Where(r => (int)GetMember(r,"TechLevel") <= cap);
            }
        }
        private static int _lootSpecialSourceLinks = 0;
        private static object _factionDropCollection = new DropCollection();
        private static MethodInfo _factionGetTradeItemsMethod = typeof(DropCollection).GetMethod("GetTradeItems");
        private static MethodInfo _factionGetTechLevelLimitMethod = typeof(DropCollection).GetMethod("GetTechLevelLimit");
        private static object ResolveFactionById(string id) => ((Factions)_factionsState).Get(id,false);
        private static int enabled = 1;
        private static int ResolveFactionAvailabilityForCurrentSave(string id) => enabled;
        private static bool EnsureFactionRewardApi(object f) => f!=null;
        private static object ParseFactionTradeCategory(string v)=>v;
        private static void LoadTables()
        {
            foreach (var section in new[]{"augmentations","implants"})
            foreach (var row in Rows("items",section))
            {
                var item = new CompositeItemRecord();
                item.Records.Add(section=="implants" ? (object)new ImplantRecord() : new AugmentationRecord());
                ItemRecordsById[row[0]] = item;
            }
            foreach (var row in Rows("crafting","itemreceipts"))
                Data.ProduceReceipts.Add(new(row[2],new {OutputItem=row[2],RequiredItems=Quantities(row[3]),
                    ProduceTimeInHours=float.Parse(row[4],CultureInfo.InvariantCulture)}));
            foreach (var row in Rows("crafting","workbenchreceipts"))
            {
                var perk=Tokens(row[5]);
                var ranks=new Dictionary<string,int>();
                if(perk.Length>0) ranks[perk[0]]=int.Parse(perk[1]);
                Data.WorkbenchReceipts.Add(new("w"+Data.WorkbenchReceipts.Count,new {OutputItem=row[3],
                    RequiredItems=Quantities(row[4]),AllowedWorkbenches=Tokens(row[2]),RequiredPerks=ranks}));
            }
            foreach (var row in Rows("barter","barter_receipts"))
                Data.BarterReceipts.Add(new(row[0],new {Id=row[0],InputItems=Quantities(row[1]),
                    OutputItems=Quantities(row[3]),ProduceTimeInHours=float.Parse(row[6],CultureInfo.InvariantCulture)}));
            foreach (var row in Rows("spacesandbox","factions").Where(x=>x[1]=="TRUE"))
            {
                var f=new Faction{Id=row[0], CurrentTechLevel=int.Parse(row[3]), PlayerReputation=int.Parse(row[4])};
                ((Factions)_factionsState).values[f.Id]=f;
                Data.Factions.Add(new(f.Id,new {Id=f.Id, UseGeneralRewards=row[13]=="TRUE"}));
            }
            foreach(var row in File.ReadLines(Path.Combine(root,"config_faction_drops.txt")))
                if(row.Length>0 && char.IsDigit(row[0])) foreach(string id in Tokens(row.Split('\t')[1])) KnownItemIds.Add(id);
        }

        private static void Recipes()
        {
            BuildRecipeIndex("ProduceReceipts","Production");
            BuildRecipeIndex("WorkbenchReceipts","Workbench");
            BuildStationProductionIndex();
            var all=CraftedFromRecipes.Values.SelectMany(x=>x).ToList();
            var work=all.Where(x=>x.Kind=="Workbench").ToList();
            var augs=all.Where(x=>x.NeedsAugmentics).ToList();
            Check(work.Count==118 && all.Count==656 && augs.Count==93,"recipe coverage "+work.Count+"/"+all.Count+"/"+augs.Count);
            Check(work.Count(x=>x.RequiredPerks.Count!=0)==13,"rank coverage");
            Check(UsedInRecipes.Values.Sum(x=>x.Count)==2009,"ingredient edges");
            foreach(var pair in Data.WorkbenchReceipts)
            {
                var recipe=RecipesById[pair.Key];
                var bench=((string[])GetMember(pair.Value,"AllowedWorkbenches")).Single();
                BrowserLines.Clear();
                AddRecipeDetails(recipe,1,false);
                Check(BrowserLines.First().Contains("ui.mapobject."+bench+".caption"),"bench "+pair.Key);
                foreach(var perk in (Dictionary<string,int>)GetMember(pair.Value,"RequiredPerks"))
                {
                    party=new Creatures();
                    foreach (int delta in new[]{-1,0,1})
                    {
                        party.Player.CreatureData.Perks[perk.Key]=perk.Value+delta;
                        BrowserLines.Clear(); AddRecipeDetails(recipe,1,false);
                        Check(BrowserLines.Any(x=>x.StartsWith("ui.recipe_needs=perk.") && x.EndsWith(" "+perk.Value))==(delta<0),"rank "+pair.Key);
                    }
                    party=null;
                }
                foreach(var item in recipe.Ingredients)
                    Check(UsedInRecipes[item.Key].Any(x=>x.RecipeId==pair.Key&&x.Quantity==item.Value),"reverse "+pair.Key);
            }
            foreach(var a in augs)
            foreach(var gates in new[]{(true,false),(false,true),(true,true),(false,false)})
            {
                cargo.UnlockedProductionItems.Clear();
                if(gates.Item1) cargo.UnlockedProductionItems.Add(a.OutputItemId);
                ship.HasAugmentationsDepartment=gates.Item2;
                BrowserLines.Clear(); AddRecipeDetails(a,1,false);
                Check(BrowserLines.Contains("ui.recipe_not_learned")!=gates.Item1 && !BrowserLines.Contains("ui.recipe_needs=ui.recipe_not_learned"),"blueprint "+a.OutputItemId);
                Check(BrowserLines.Contains("ui.recipe_needs=augmentstation_department")!=gates.Item2,"department "+a.OutputItemId);
            }
            var pills=CraftedFromRecipes["pills_sorbent"].Single(x=>x.Kind=="Production");
            Check(pills.BaseHours==2 && !pills.Ingredients.Any(),"empty production");
            cargo.UnlockedProductionItems.Add("pills_sorbent");
            BrowserLines.Clear(); AddRecipeDetails(pills,1,false);
            Check(BrowserLines.Contains("ui.recipe_duration=2 ui.unit_hour_short") && BrowserLines.Contains("ui.recipe_no_inputs"),"pills UI");
            string[] initial = Tokens(File.ReadLines(Path.Combine(root,"config_globals.txt"))
                .First(x=>x.StartsWith("StartReceipts\t")).Split('\t')[1]);
            Check(initial.Contains("pills_sorbent") && augs.Count(a=>initial.Contains(a.OutputItemId))==8,"starting recipes");
            var empty=Data.BarterReceipts.Where(e=>IsEmptyRecipeInput(GetMember(e.Value,"InputItems")) &&
                ExtractItemQuantities(GetMember(e.Value,"OutputItems")).Count>0).Select(x=>x.Key).ToHashSet();
            var emptyProducts=StationProductionByOutputItem.Where(p=>p.Value.Any(r=>empty.Contains(r.ReceiptId))).ToArray();
            Check(empty.Count==27 && emptyProducts.Length==23 && emptyProducts.Count(p=>p.Value.All(r=>empty.Contains(r.ReceiptId)))==20,"station omissions");
            var barter=Rows("barter","station_barter").ToDictionary(x=>x[0]);
            var side=Rows("spacesandbox","factions").ToDictionary(x=>x[0],x=>x[5]);
            int links=0;
            foreach(var s in Rows("spacesandbox","stations").Where(x=>x[1]=="TRUE"))
            {
                if (!barter.ContainsKey(s[0]) || !side.ContainsKey(s[3])) continue;
                int column=side[s[3]] switch { "Corp"=>1,"CivilRes"=>3,"Tezctlan" or "Xiomara" or "Shedu"=>5,"Pirates"=>7,_=>0 };
                if(column!=0) links+=Tokens(barter[s[0]][column]).Count(id=>empty.Contains(id));
            }
            Check(links==226,"initial station routes "+links);
            var stations=(Stations)_stationsState;
            stations.Values.Add(new("control","AnCom",new List<string>{"mining_water"}));
            var water=StationProductionByOutputItem["water_container"].Single(x=>x.ReceiptId=="mining_water");
            Check(water.Outputs[water.SelectedId]==18 && water.BaseHours==168 && !water.Inputs.Any(),"mining");
            BrowserLines.Clear(); AddBrowserStationProductionRelations(new(){water},true);
            Check(BrowserLines.Contains("ui.recipe_stations=1") && BrowserLines.Contains("ui.recipe_no_inputs"),"water UI");
            stations.Values[0].CurrentReceipts.Clear();
            Check(RefreshRecipeStations(),"detect live change");
            BrowserLines.Clear(); AddBrowserStationProductionRelations(new(){water},true);
            Check(BrowserLines.Contains("ui.recipe_stations=0"),"live CurrentReceipts");
            Check(StationProductionByOutputItem.Count==82,"station outputs "+StationProductionByOutputItem.Count);
            Check(StationProductionByOutputItem["medical_kit_1"].Count==2 && CraftedFromRecipes["medical_kit_1"].Count==3,"control");
            foreach (var pair in Data.BarterReceipts)
            foreach (var item in ExtractItemQuantities(GetMember(pair.Value,"OutputItems")))
                Check(StationProductionByOutputItem[item.Key].Any(x=>x.ReceiptId==pair.Key&&x.Outputs[x.SelectedId]==item.Value),"station "+pair.Key);
            Check(!IsEmptyRecipeInput(null)&&!IsEmptyRecipeInput(new object())&&IsEmptyRecipeInput(new List<object>()),"empty vs unknown");
            Check(CountRecipeStock(null,"oil",true)==null,"unknown stock");
            var stores=new List<ItemStorage>{new ItemStorage{Items=new(){new("oil",1),new("oil_custom",3)}}};
            Check(CountRecipeStock(stores,"oil",true)==4 && CountRecipeStock(stores,"oil",false)==1,"custom stock");
            cargo.ItemProduceOrders[0]=new(){new()};
            Check(!IsProductionQueueFull(ship,cargo),"queue space");
            cargo.ItemProduceOrders[0].Add(new());
            Check(IsProductionQueueFull(ship,cargo),"full queue");
        }

        private static void Rewards()
        {
            var owner=(Faction)ResolveFactionById("AnCom");
            owner.PlayerReputation=20; owner.CurrentTechLevel=5;
            BuildFactionMissionRewardPoolSources();
            var route=LootSpecialSourcesByItem["medium_chip"].Single(x=>x.Kind=="FactionMissionReward"&&x.SourceId=="AnCom");
            // The audit counts only faction-specific tables. Loot additionally
            // merges general equipment and consumables where UseGeneralRewards
            // is set. A shared item can unlock earlier on the general route.
            int direct=0, capped=0, complete=0;
            var drops=(DropCollection)_factionDropCollection;
            foreach(var entry in Data.Factions)
            {
                var f=(Faction)ResolveFactionById(entry.Key);
                var expected = new Dictionary<(string item,string kind),int>();
                var categories=new List<string>{"Equipment","Chips","Consumables"};
                if ((bool)GetMember(entry.Value,"UseGeneralRewards")) categories.AddRange(new[]{"GeneralEquipment","GeneralConsumables"});
                foreach(string cat in categories)
                {
                    bool general=cat.StartsWith("General");
                    string table="factiondrop_"+(general?"General":f.Id)+"_reward"+cat.Replace("General","");
                    foreach(var row in Rows("faction_drops",table))
                    {
                        int level=int.Parse(row[0]);
                        if(level>10) continue;
                        string kind=cat=="Chips"?"FactionMissionReward":"FactionMissionOrbitReward";
                        if(!general) {direct++; if(level>drops.GetTechLevelLimit(f)) capped++;}
                        foreach(string item in Tokens(row[1]))
                            expected[(item,kind)]=Math.Min(level,expected.GetValueOrDefault((item,kind),int.MaxValue));
                    }
                }
                complete+=expected.Count;
                foreach(var p in expected)
                {
                    var actual=LootSpecialSourcesByItem[p.Key.item].Single(r=>r.SourceId==f.Id&&r.Kind==p.Key.kind);
                    Check(actual.Detail==p.Value.ToString(CultureInfo.InvariantCulture),"tier "+f.Id+"/"+p.Key.item);
                }
            }
            Check(direct==854 && capped==647,"direct/capped "+direct+"/"+capped);
            Check(_lootSpecialSourceLinks==complete,"routes including general rewards "+complete);
            foreach(var row in new[]{(20,5,false),(48,5,false),(49,4,false),(49,5,true),(48,5,false),(49,5,true),(20,5,false)})
            {
                owner.PlayerReputation=row.Item1;owner.CurrentTechLevel=row.Item2;
                Check(ResolveLootSpecialResult(route)==(row.Item3?"eligible":"ineligible"),"reward "+row);
            }
            enabled=-1; Check(ResolveLootSpecialResult(route)=="?","unknown faction");
            enabled=0; Check(ResolveLootSpecialResult(route)=="ineligible","disabled faction");
            enabled=1; Check(ResolveLootSpecialResult(new("AnCom","StationProductionMissionReward","",false))=="eligible","station branch");
        }

        private static void Trade()
        {
            var f=(Faction)ResolveFactionById("AnCom");
            var entry=new LiveMarketEntry("control","AnCom",20);
            Check(Data.Global.TradeMinReputationToBuy==0 && Data.Global.TradeMinReputationToSell==0 &&
                Data.Global.TradeMinReputationToExchange==-35,"baseline fixture");
            foreach(var rep in new[]{-36,-35,-10,-1,0,1})
            foreach(var flag in new[]{false,true})
            foreach(var buys in new[]{false,true})
            {
                f.PlayerReputation=rep; ship.TradeShuttleContraband=flag;
                BrowserLines.Clear();
                var a=ReadTradeAccess(entry,buys);
                Check(a.Has(TradeLimit.Reputation)==(rep<0) && a.Minimum==0,"direct trade "+rep);
                Check(a.Has(TradeLimit.ShuttleReputation)==(buys&&rep< -35&&!flag),"shuttle "+rep);
                Check(BrowserLines.Count==0,"access checks must not append notes");
            }
            f.Record.CanBeTraded=false;
            Check(ReadTradeAccess(entry,false).Limits==TradeLimit.Closed,"nontrading owner");
            f.Record.CanBeTraded=true; f.PlayerTradePoints=19;
            Check(ReadTradeAccess(entry,false).Limits==TradeLimit.Points,"trade wallet");
            f.PlayerTradePoints=20;
            Check(ReadTradeAccess(entry,false).Limits==TradeLimit.None,"exact wallet");
            ship.proxy.ProxyFactionId=f.Id;
            var proxy=ReadTradeAccess(entry,true);
            Check(proxy.Limits==TradeLimit.Proxy && proxy.ColorRelation(0)==0,"only shuttle barter is blocked");
            _compatAssemblySha256="unknown";
            Check(ReadTradeAccess(entry,false).Limits==TradeLimit.Unknown,"unverified contract");
        }

        public static string CrossCheckModes(string[] tsv)
        {
            var weapons=Rows("items","rangeweapons").ToDictionary(x=>x[0]);
            var ammo=Rows("items","ammo").ToDictionary(x=>x[0]);
            var modes=Rows("items_properties","firemodes").ToDictionary(x=>x[0]);
            int seen=0, mismatches=0;
            var inv=CultureInfo.InvariantCulture;
            float Number(string v) => float.Parse(v, inv);
            foreach(string line in tsv.Skip(1).Where(x=>!string.IsNullOrWhiteSpace(x)))
            {
                var v=line.Split('\t');var w=weapons[v[0]];int slot=int.Parse(v[3]);
                var charge=ammo[w[14]];var shot=ammo[Tokens(w[13])[slot]];
                var mode=modes[Tokens(w[18])[slot]];var damage=Tokens(w[16]);
                Check(w[9]==v[1] && mode[0]==v[2] && charge[0]==v[4] && shot[0]==v[5] && w[12].Length!=0,
                    "override selection "+v[0]);
                Check(damage[0]+"–"+damage[1]==v[6] && Number(damage.Last())==Number(v[7]),"damage range "+v[0]);
                string[] terms={mode[3],mode[6],mode[7],w[17],charge[19],shot[19],charge[18],shot[18],charge[17],shot[17]};
                for (int i=0;i<terms.Length;i++)
                    Check(Number(terms[i])==Number(v[8+i]),"parameter "+i+" "+v[0]);
                if(v[18]!=v[19] || v[20]!=v[21]) mismatches++;
                seen++;
            }
            Check(seen==112 && mismatches==13,"old regression counts "+seen+"/"+mismatches);
            return "Game export vs audit PASS ("+seen+" override modes, "+mismatches+" old damage/crit mismatches).";
        }

        public static string Run(string folder)
        {
            root=folder;
            LoadTables(); Recipes(); Rewards(); Trade(); RecipeAndLootCases();
            return "Campaign adapters PASS ("+assertions+" assertions, 118 workbench, 538 Magnum, 93 gated, 854 faction routes, "+_lootSpecialSourceLinks+" including general pools).";
        }
    }
}
