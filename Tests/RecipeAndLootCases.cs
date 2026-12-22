// Raw 1.1 tables, one small stand-in per game service. All indexing,
// selection, probability and formatting functions come from Source/.
namespace ItemIntelligence
{
    public static partial class ModMain
    {
        private static string _pendingStarmapTargetId = "";
        private sealed record StarmapScreen(string SelectedDestinationId,SpaceStationsWindow _spaceStationsWindow);
        private sealed class SpaceStationsWindow
        {
            public bool isActiveAndEnabled = true;
            public List<SpaceStationPanel> SpaceStationPanels = new();
        }
        private sealed class SpaceStationPanel
        {
            public bool isActiveAndEnabled = true;
            public Station Station;
            public bool Focus;
            public void Select() => Focus = true;
            public void Diselect() => Focus = false;
        }
        private readonly record struct Vector3(float sqrMagnitude)
        {
            public static Vector3 operator -(Vector3 a,Vector3 b) => new(a.sqrMagnitude-b.sqrMagnitude);
        }
        private static class Time { public static float unscaledTime = 0; }
        private static class Input { public static Vector3 mousePosition = new(0); }
        private static class MGSC
        {
            public static class UI
            {
                public static class Navigation
                {
                    public static SpaceStationPanel Selected;
                    public static bool Controller;
                    public static void Select(SpaceStationPanel target)
                    {
                        if(Controller) { Selected=target; target.Select(); }
                    }
                }
            }
        }
        private static void VerboseLog(string ignored) {}
        private sealed class SpaceObjects { public Dictionary<string,SpaceObject> Values = new(); }
        private sealed record SpaceObject(string ID, bool Available=true, bool IsDestroyed=false);
        private static SpaceObjects space = new();
        private static string LocalizeStation(string id) => id;
        private static string BuildStationLocationLabel(string id) => id;
        private static int ResolveFactionRelationState(string id, object f) => 0;
        private static bool expanded = false;
        private static bool GetLootSectionExpandedState(string key,int count) => expanded;
        private static class BrowserAction { public static string OpenStarmap(string id,string station,string receipt) => string.IsNullOrEmpty(id)?"":id+"/"+station+"/"+receipt; }

        private sealed class Difficulty { public object Preset = new(); }
        private static Difficulty difficulty = new();
        private class BasePickupItemRecord { public string Id = ""; }
        private sealed class ItemRecord : BasePickupItemRecord { public int TechLevel; public List<string> Categories; }
        private sealed record AmmoRecord(int MaxStack);
        private sealed class ItemsCollection
        {
            public List<BasePickupItemRecord> Records = new();
            public Dictionary<string,AmmoRecord> Bullets = new();
            public T GetSimpleRecord<T>(string id, bool quiet) where T:class => Bullets.GetValueOrDefault(id) as T;
        }
        private static class SingletonMonoBehaviour<T> where T:new() { public static T Instance = new(); }
        private sealed class ItemFactory
        {
            public int Multiplier = 1;
            public short GetMaxStackSize(AmmoRecord a) => (short)(a.MaxStack*Multiplier);
        }
        private static string FormatPercentValue(float f) => f.ToString(CultureInfo.InvariantCulture)+"%";
        private static object FindCanonicalItemRecord(object record) => record;
        private static string GetEnemyLootKindLabel(string kind,bool ru) => kind;
        private enum ProceduralMissionType { Sabotage, Defense, CEOElimination, BramfaturaInvasion }
        private sealed record Mission(string StationId,string StoryId,string VictimFactionId,string BeneficiaryFactionId,
            ProceduralMissionType ProcMissionType,bool IsStoryMission=false,bool IsBlocked=false);
        private sealed class Missions
        {
            public List<Mission> Values = new(), Reversed = new();
            public Mission Get(string station,bool reversed) => (reversed?Reversed:Values).FirstOrDefault(m=>m.StationId==station);
            public Mission Get(string station,string story,bool reversed) =>
                (reversed?Reversed:Values).FirstOrDefault(m=>m.StationId==station && m.StoryId==story);
        }
        private enum ScavengerRewardClass { ArmorWeapons }
        // This fixture loads only the six sections accepted by the ArmorWeapons predicate.
        private static bool MatchesScavengerRewardClass(CompositeItemRecord item,ScavengerRewardClass category) =>
            category==ScavengerRewardClass.ArmorWeapons && item!=null;

        private static void RecipeAndLootCases()
        {
            _compatAssemblySha256="fixture";
            StationCases();
            Console.WriteLine("Stations and MG-359 passed");
            GiftAndGrantCases();
            Console.WriteLine("Death gift and repeated grants passed");
            ScavengerCases();
        }

        private static void StationCases()
        {
            var stations=new Stations();
            _stationsState=stations;
            var owners=Rows("spacesandbox","factions").ToDictionary(x=>x[0],x=>x[5]);
            var recipes=Rows("barter","station_barter").ToDictionary(x=>x[0]);
            foreach(var s in Rows("spacesandbox","stations").Where(x=>x[1]=="TRUE"))
            {
                int col=owners.GetValueOrDefault(s[3]) switch { "Corp"=>1,"CivilRes"=>3,"Tezctlan" or "Xiomara" or "Shedu"=>5,"Pirates"=>7,_=>0 };
                var ids=col>0 && recipes.ContainsKey(s[0]) ? Tokens(recipes[s[0]][col]).ToList() : new List<string>();
                stations.Values.Add(new(s[0],s[3],ids,s[2]));
                space.Values[s[2]]=new(s[2]);
            }
            Check(stations.Values.Count==175 && RefreshRecipeStations() && !RefreshRecipeStations(),"stable campaign");
            Console.WriteLine("Station rows flagged at start: "+stations.Values.Count+"; with recipes: "+stations.Values.Count(s=>s.CurrentReceipts.Count>0));
            string selected="military_parts_container";
            var forward=StationProductionByOutputItem[selected];
            var reverse=StationProductionByInputItem[selected];
            Check(forward.Count==2 && reverse.Count==5,"2+5 recipes");
            var expected=new Dictionary<string,string>{
                ["factory_CR"]="Proyas TeslaRing", ["factory_military"]="ArcadisTerminal QiHelium RedTiangong",
                ["device_armor"]="Canaan Zephyr", ["device_CR"]="FlatObsidian RedThrone",
                ["device_tool"]="AliJinnah KrakensHub", ["device_weapon"]="Jinxing CenterDefense",
                ["lab_engineer"]="GammaHydra Fortuna Skylab"};
            int quantities=0,multiple=0;
            var growthWithoutProducts = new HashSet<string>();
            bool clothingUse = false;
            foreach(var raw in Rows("barter","barter_receipts"))
            {
                var inputs=Tokens(raw[1]).Chunk(2).ToDictionary(x=>x[0],x=>int.Parse(x[1]));
                var outputs=Tokens(raw[3]).Chunk(2).ToDictionary(x=>x[0],x=>int.Parse(x[1]));
                // Positive InputPopulation is a potential population gain. It
                // must never be turned into a cost, an item or a crafted output.
                bool growth = inputs.Count>0 && outputs.Count==0 &&
                    int.TryParse(raw[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int population) &&
                    population==700;
                if (growth)
                {
                    growthWithoutProducts.Add(raw[0]);
                    if (inputs.ContainsKey("regular_clothing_container")) clothingUse=true;
                }
                if(raw[0]=="device_armor") Check(inputs.GetValueOrDefault("prototype_schematics")==3,"real blueprint resource x3");
                quantities+=inputs.Count+outputs.Count;
                if(outputs.Count>1) multiple++;
                foreach(bool direct in new[]{true,false})
                foreach(string id in (direct?outputs:inputs).Keys)
                {
                    var relation=(direct?StationProductionByOutputItem:StationProductionByInputItem)[id].SingleOrDefault(r=>r.ReceiptId==raw[0]);
                    Check(relation!=null,"missing station relation "+id+" "+raw[0]);
                    BrowserLines.Clear(); AddBrowserStationProductionRelations(new(){relation},direct);
                    Check(BrowserLines.Count(s=>s.StartsWith("ui.recipe_duration="))==1,"time once "+raw[0]);
                    Check(BrowserLines.Contains("ui.recipe_no_inputs")== (inputs.Count==0),"empty "+raw[0]);
                    Check(BrowserLines.Contains("ui.station_consumption")== (outputs.Count==0),"consumption "+raw[0]);
                    if (growth)
                        Check(!direct && relation.Inputs.Count==inputs.Count && relation.Outputs.Count==0 &&
                            BrowserLines.Count(s=>s.Contains("=x"))==inputs.Count &&
                            !BrowserLines.Any(s=>s.StartsWith("ui.station_production_output")),
                            "population is not an item "+raw[0]);
                    foreach(var pair in inputs.Concat(outputs))
                        Check(BrowserLines.Contains((pair.Key==id?"*":"")+pair.Key+"=x"+pair.Value),"quantity "+raw[0]+"/"+pair.Key);
                    if(id!=selected) continue;
                    var names=Tokens(expected[raw[0]]);
                    Check(BrowserLines.Contains("ui.recipe_stations="+names.Length),"station count "+raw[0]+" "+string.Join(",",BrowserLines));
                    foreach(var name in names)
                    {
                        var s=stations.Get(name,false);
                        Check(s!=null && BrowserLines.Contains("station/"+name+"="+s.SpaceObjectId+"#"+s.SpaceObjectId+"/"+name+"/"+raw[0]+"#"+s.OwnerFactionId),"exact map "+name);
                    }
                }
            }
            Check(growthWithoutProducts.SetEquals(new[] {"growth_basic","growth_mine","growth_industrial",
                "growth_lab","growth_military","growth_luxury"}) && clothingUse, "growth and clothing control");
            Console.WriteLine("Quantities: "+quantities+"; multi-output: "+multiple);
            Check(quantities==245 && multiple==22 &&
                StationProductionByInputItem.Count(x=>x.Value.Any(v=>v.Outputs.Count>0))==22 &&
                StationProductionByInputItem.Values.SelectMany(x=>x).Where(v=>v.Outputs.Count==0).Select(v=>v.ReceiptId).Distinct().Count()==27,"full station matrix "+quantities);
            foreach(string name in new[]{"Proyas","TeslaRing"})
            {
                var source=stations.Get(name,false);
                var window=new SpaceStationsWindow();
                var map=new StarmapScreen(source.SpaceObjectId,window);
                var panel=new SpaceStationPanel {Station=source};
                var neighbour=new SpaceStationPanel {Station=source with {Id="neighbour"}};
                window.SpaceStationPanels.AddRange(new[]{neighbour,panel});
                _pendingStarmapTargetId=source.SpaceObjectId;
                _pendingStationId=name; _pendingReceiptId="factory_CR";
                MGSC.UI.Navigation.Controller=false;
                Check(FocusRecipeStation(map) && panel.Focus && !neighbour.Focus,"mouse station focus "+name);
                Time.unscaledTime+=5f; TickRecipeStationFocus();
                Check(!panel.Focus,"transient focus released");
                _pendingStationId=name; _pendingReceiptId="wrong";
                Check(!FocusRecipeStation(map),"station no longer has recipe");
                _pendingReceiptId="factory_CR";
                Check(!FocusRecipeStation(map with { SelectedDestinationId="wrong" }),"mismatched body");
                MGSC.UI.Navigation.Controller=true;
                Check(FocusRecipeStation(map) && MGSC.UI.Navigation.Selected==panel && panel.Focus && !neighbour.Focus,"controller station focus");
                MGSC.UI.Navigation.Selected=null;
                var owner=(Faction)ResolveFactionById(source.OwnerFactionId);
                bool saved=owner.Record.CanBeTraded;
                owner.Record.CanBeTraded=false;
                BrowserLines.Clear();
                AddTradeRestrictions(new(source.Id,source.OwnerFactionId,10),false);
                AddCurrentRecipeStations("factory_CR");
                Check(BrowserLines.Contains("ui.trade_closed") && BrowserLines.Any(x=>x.StartsWith("station/"+name+"=")),
                    "current receipt does not grant trading rights "+name);
                owner.Record.CanBeTraded=saved;
            }
            var ix=stations.Values.FindIndex(x=>x.Id=="Proyas");
            var old=stations.Values[ix];
            stations.Values[ix]=old with {OwnerFactionId="RealWare",CurrentReceipts=new(){"factory_military","factory_military"}};
            Check(RefreshRecipeStations(),"owner and receipt switch");
            BrowserLines.Clear(); AddCurrentRecipeStations("factory_CR");
            Check(BrowserLines.Contains("ui.recipe_stations=1") && !BrowserLines.Any(s=>s.Contains("Proyas")),"former recipe");
            BrowserLines.Clear(); AddCurrentRecipeStations("factory_military");
            Check(BrowserLines.Any(s=>s.StartsWith("+  ui.recipe_stations=4#")) && BrowserLines.Count(s=>s.StartsWith("station/"))==2,"disclosure");
            expanded=true; BrowserLines.Clear(); AddCurrentRecipeStations("factory_military");
            Check(BrowserLines.Count(s=>s.StartsWith("station/"))==4 && BrowserLines.Any(s=>s.Contains("Proyas") && s.EndsWith("#RealWare")),"owner and expansion");
            foreach(var body in new[]{new SpaceObject("wrong"),new SpaceObject(old.SpaceObjectId,false),new SpaceObject(old.SpaceObjectId,true,true),null})
            {
                space.Values[old.SpaceObjectId]=body; RefreshRecipeStations();
                BrowserLines.Clear(); AddCurrentRecipeStations("factory_military");
                Check(BrowserLines.Single(s=>s.Contains("Proyas")).EndsWith("##RealWare"),"unavailable map link");
            }
            _stationsState=null; RefreshRecipeStations(); BrowserLines.Clear(); AddCurrentRecipeStations("factory_military");
            Check(BrowserLines.Single()=="ui.station_list_is_unavailable_from_the_current_gam","no save");
            _stationsState=stations; _compatAssemblySha256="unknown"; RefreshRecipeStations();
            Check(_recipeStations==null,"shield rejects stale map");
            _compatAssemblySha256="fixture";
            var turret=CraftedFromRecipes["stationary_turret"];
            var alt=turret.Single(x=>x.Kind=="Production");
            Console.WriteLine("MG-359 found");
            Check(alt.BaseHours==52 && turret.Any(x=>x.RequiredPerks.GetValueOrDefault("IScholarCraft")==3),"MG-359");
            cargo.UnlockedProductionItems.Clear();
            DatadisksByUnlockedItem[alt.OutputItemId]=new(){"low_chip"};
            DatadiskVariants["low_chip"]=new(){[alt.OutputItemId]=new(){"stationary_turret"}};
            BrowserLines.Clear(); AddRecipeDetails(alt,2,true);
            Check(BrowserLines.Contains("ui.recipe_not_learned") && BrowserLines.Contains("low_chip->stationary_turret#stationary_turret"),"chip result");
            var field=turret.Single(x=>x.Kind=="Workbench");
            var pool=Tokens(Rows("items","datadisks").Single(r=>r[0]=="low_chip")[10]);
            Check(pool.Length==57 && pool.Count(s=>s=="stationary_turret")==1,"actual turret unlock");
            string other="worker_pistol_1";
            Check(pool.Contains(other),"the negative control is a real result of this chip");
            var savedCargo=cargo;
            var savedShip=ship;
            cargo=new MagnumCargo();
            ship=new MagnumProgression {HasProdlineDepartment=false};
            foreach(string roll in new[]{"",other,alt.OutputItemId})
            {
                var bag=new ItemStorage();
                if(roll!="") bag.Items.Add(new("low_chip",1,roll));
                cargo.ShipCargo=new(){bag};
                BrowserLines.Clear(); AddRecipeDetails(alt,2,false);
                Check(BrowserLines.Contains("ui.recipe_needs=ui.conveyor") &&
                    BrowserLines.Count(s=>s=="ui.recipe_not_learned")==1 &&
                    BrowserLines.Contains("low_chip->stationary_turret#stationary_turret") &&
                    (roll=="" ? bag.Items.Count==0 : bag.Items.Single().UnlockId==roll),
                    "owning a chip is not learning a recipe "+roll);
            }
            cargo.UnlockedProductionItems.Add(alt.OutputItemId);
            cargo.ShipCargo.Clear();
            BrowserLines.Clear(); AddRecipeDetails(alt,2,false);
            Check(BrowserLines.Contains("ui.recipe_needs=ui.conveyor") && !BrowserLines.Contains("ui.recipe_not_learned"),
                "learned and conveyor missing");
            ship.HasProdlineDepartment=true;
            cargo.ItemProduceOrders[0]=new(){new(),new()};
            BrowserLines.Clear(); AddRecipeDetails(alt,2,false);
            Check(BrowserLines.Contains("ui.recipe_queue_full") && !BrowserLines.Contains("ui.recipe_not_learned"),
                "learning does not empty the queue");
            cargo=null;
            BrowserLines.Clear(); AddRecipeDetails(alt,2,false);
            Check(BrowserLines.Contains("ui.recipe=ui.state_unknown") && !BrowserLines.Contains("ui.recipe_not_learned") &&
                BrowserLines.Contains("low_chip->stationary_turret#stationary_turret"), "no save, potential source only");
            cargo=savedCargo;ship=savedShip;
            foreach(bool learned in new[]{false,true})
            foreach(int rank in new[]{2,3,4})
            {
                party=new Creatures(); party.Player.CreatureData.Perks["IScholarCraft"]=rank;
                cargo.UnlockedProductionItems.Clear();
                cargo.UnlockedProductionItems.Add(learned?"stationary_turret":other);
                BrowserLines.Clear(); AddRecipeDetails(field,1,true);
                Check(BrowserLines.Contains("ui.recipe_needs=perk.scholar.name 3")== (rank<3) &&
                    !BrowserLines.Any(x=>x.Contains("low_chip")||x.Contains("ui.recipe_not_learned")),"independent field recipe");
                BrowserLines.Clear(); AddRecipeDetails(alt,2,true);
                Check(BrowserLines.Contains("ui.recipe_not_learned")!=learned && !BrowserLines.Any(x=>x.Contains("perk.scholar")) &&
                    BrowserLines.Single(x=>x.StartsWith("low_chip->"))=="low_chip->stationary_turret#stationary_turret","independent ship recipe");
            }
            party=null; cargo.UnlockedProductionItems.Clear();
            DatadiskVariants.Clear(); BrowserLines.Clear(); AddRecipeDetails(alt,2,false);
            Check(BrowserLines.Contains("ui.recipe_source=ui.state_unknown"),"no invented chip");
            cargo.UnlockedProductionItems.Add(alt.OutputItemId);
            BrowserLines.Clear(); AddRecipeDetails(alt,2,false);
            Check(!BrowserLines.Any(x=>x.Contains("ui.recipe_source")||x.Contains("ui.recipe_not_learned")),"starting recipe");
        }

        private static void GiftAndGrantCases()
        {
            foreach(string line in File.ReadLines(Path.Combine(root,"config_items.txt")))
            {
                var key=line.Split('\t')[0].TrimStart('*');
                if(key.Length>0 && !key.StartsWith("#")) KnownItemIds.Add(key);
            }
            foreach(var row in Rows("items","ammo")) Data.Items.Bullets[row[0]]=new(int.Parse(row[9]));
            _disassemblyDeathGiftItemId=File.ReadLines(Path.Combine(root,"config_globals.txt")).First(x=>x.StartsWith("DeathGiftId\t")).Split('\t')[1];
            Check(_disassemblyDeathGiftItemId=="items_box","death gift");
            var box=Rows("items","trash").Single(x=>x[0]=="items_box");
            IndexDisassemblyForItem(box[0],new { Disassembly=Quantities(box[11]) });
            Check(DisassemblyOutputsByItem[box[0]].Count==14,"all gift outputs");
            var factory=SingletonMonoBehaviour<ItemFactory>.Instance;
            foreach(int multiplier in new[]{1,2,3,4,0})
            {
                factory.Multiplier=multiplier;
                difficulty=multiplier==0 ? null : new();
                foreach(var gift in DisassemblyOutputsByItem[box[0]])
                {
                    string expected=gift.ItemId=="small_basic_ammo" ? "ui.full_stack"+(multiplier>0?" ("+(80*multiplier)+")":"") : "x1";
                    var reverse=DisassemblySourcesByOutputItem[gift.ItemId].Single();
                    Check(FormatDisassemblyOutput(gift,true)==expected && FormatDisassemblySource(reverse,false)==expected,"gift x"+multiplier+" "+gift.ItemId);
                }
            }
            _disassemblyRollChancePercent=50;
            IndexDisassemblyForItem("ordinary",new { Disassembly=Quantities("small_basic_ammo 2 small_basic_ammo 1") });
            Check(FormatDisassemblyOutput(DisassemblyOutputsByItem["ordinary"].Single(),false)=="0-3  /  50%ui.roll","normal rolls");
            int n=0,mobs=0,pairs=0,lost=0;
            foreach(var row in Rows("units","mobclasses"))
            {
                var entries=Tokens(row[17]);
                var counted=CountGrantedItems(entries);
                IndexGrantedItems(row[0],counted,1);
                n++;
                if(entries.Distinct().Count()!=entries.Length) mobs++;
                foreach(var group in entries.GroupBy(x=>x))
                {
                    int amount=group.Count();
                    if(amount>1){pairs++;lost+=amount-1;}
                    Check(counted.GetValueOrDefault(group.Key)==amount,"issue "+row[0]+"/"+group.Key);
                    var edge=LootEnemySourcesByItem[group.Key].Single(x=>x.MobClassId==row[0] && x.Kind=="Granted");
                    Check(FormatEnemyLootQuantity(edge,0,false)=="x"+amount && GetEnemyLootResultLabel(edge,true)=="ui.on_enemy","grant reverse");
                    Check((EnemySourceLabel(edge,false)=="ui.grant_packs")==Data.Items.Bullets.ContainsKey(group.Key),"ammo packets");
                }
            }
            Check(n==266 && mobs==18 && pairs==25 && lost==57,$"NPC totals {n} {mobs} {pairs} {lost}");
            foreach(var c in new[]{("grenadier","frag_grenade",2),("quest_rwa_ceo","rifle_plasma_ammo",10),
                ("quest_mars_baron","rifle_plasma_ammo",10),("quest_she_elite_4","mars_gas_ammo",13)})
                Check(LootEnemySourcesByItem[c.Item2].Single(s=>s.MobClassId==c.Item1).MaxCount==c.Item3,"NPC control "+c.Item1);
            Check(CountGrantedItems(null).Count==0 && CountGrantedItems(new string[]{"",null,"missing_id"}).Count==0,"grants absent");
        }

        private static void ScavengerCases()
        {
            var a=new Mission("IbsaPrison","a","Tezctlan","RealWare",ProceduralMissionType.Sabotage);
            var d=new Mission("IbsaPrison","b","RealWare","Tezctlan",ProceduralMissionType.Defense);
            var state=new Missions { Values=new(){a,a},Reversed=new(){d,d} };
            var sides=ScavengerSides(state);
            Check(sides.Count==2 && sides[0].Selected==a && sides[1].Defense && sides[1].Selected==d,"both playable sides once");
            foreach(var bad in new[]{a with {IsBlocked=true},a with {IsStoryMission=true}})
                Check(ScavengerSides(new(){Values=new(){bad},Reversed=new(){d}}).Count==0,"blocked original");
            foreach(var bad in new[]{a with {ProcMissionType=ProceduralMissionType.CEOElimination},a with {ProcMissionType=ProceduralMissionType.BramfaturaInvasion}})
                Check(ScavengerSides(new(){Values=new(){bad},Reversed=new(){d}}).Count==1,"no swap");
            foreach(var bad in new[]{d with {IsBlocked=true},d with {IsStoryMission=true},d with {StationId="Elsewhere"},d with {VictimFactionId="AnCom"}})
                Check(ScavengerSides(new(){Values=new(){a},Reversed=new(){bad,d}}).Count==(bad.StationId==a.StationId?1:2),"first reversed only");
            var byId=new Dictionary<string,CompositeItemRecord>();
            foreach(var section in new[]{"meleeweapons","rangeweapons","armors","helmets","leggings","boots"})
            foreach(var raw in Rows("items",section))
            {
                if(!byId.TryGetValue(raw[0],out var item)) byId[raw[0]]=item=new(){Id=raw[0]};
                item.Records.Add(new ItemRecord { Id=raw[0],Categories=Tokens(raw[2]).ToList(),TechLevel=int.Parse(raw[3]) });
            }
            Data.Items.Records.AddRange(byId.Values);
            var target=byId["rwa_shirt_1"];
            var station=Rows("spacesandbox","stations").Single(x=>x[0]==a.StationId);
            var stationCats=Tokens(Rows("spacesandbox","stationtypes").Single(x=>x[0]==station[4])[1]);
            var stats=new Dictionary<string,ScavengerPoolStats>();
            var results=new List<ScavengerMissionChanceRow>();
            foreach(var side in sides)
            {
                var victim=Rows("spacesandbox","factions").Single(x=>x[0]==side.Selected.VictimFactionId);
                int tech=int.Parse(victim[3]);
                Check(TryBuildExactScavengerWhitelist(stationCats,Tokens(victim[15]),out var whitelist),"pool");
                double miss=1; int rolls=0;
                AddExactScavengerClassChance(target,(ItemRecord)target.PrimaryRecord,ScavengerRewardClass.ArmorWeapons,
                    1,whitelist,tech,victim[0],victim[0],stats,ref miss,ref rolls);
                Check(Math.Abs(1-miss-(side.Defense?.04:0))<.000001,"IbsaPrison "+victim[0]+" "+(1-miss));
                results.Add(new(){Original=side.Original,Station=station[0],Opponent=victim[0],ChancePercent=side.Defense?4:2,
                    Direction=side.Defense?"defend":"attack",Rolls=1,ArrivalState=1,TechLevel=tech,SpaceObjectId=station[2],
                    TravelText="1h",RemainingText="2h",TravelHours=1,RemainingHours=2});
            }
            // Synthetic second positive row exercises the count and max, never a combined chance.
            BrowserLines.Clear(); AddBrowserScavengerMissionRows(results);
            Check(BrowserLines.Any(x=>x.StartsWith("ui.scavenger_current_missions1") && x.Contains("ui.scavenger_best_chance4%")) &&
                BrowserLines.Any(x=>x.Contains("defend=RealWare=4%")),"one mission, two alternatives");
        }
    }
}
