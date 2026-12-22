// Production row builders, trade access checks and focus code run against local
// API stand-ins. These tests do not start Quasimorph or emulate its font atlas.
using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using MGSC;

namespace UnityEngine
{
    public class MonoBehaviour {}
    public record struct Vector2(float x,float y) { public static Vector2 zero => default; }
    public class RectTransform { public Vector2 sizeDelta, anchoredPosition; }
    public class GameObject {
        public object transform=new();
        public bool activeSelf=true;
        public void SetActive(bool active)=>activeSelf=active;
        public T GetComponent<T>() where T:new()=>new T();
    }
    public class Outline { public Vector2 distance; }
    public class Search { public bool isFocused; }
    public static class Mathf { public static int Clamp(int x,int a,int b)=>Math.Clamp(x,a,b); }
    public static class Time { public static float unscaledTime; }
    public enum KeyCode { None, UpArrow, DownArrow, JoystickButton4, JoystickButton5 }
    public static class Input { public static KeyCode key; public static bool GetKeyDown(KeyCode k)=>key==k; }
}

namespace UnityEngine.EventSystems
{
    public class BaseEventData {}
    public class PointerEventData : BaseEventData {}
    public interface ISelectHandler { void OnSelect(BaseEventData e); }
    public interface IDeselectHandler { void OnDeselect(BaseEventData e); }
    public interface IPointerEnterHandler { void OnPointerEnter(PointerEventData e); }
    public interface IPointerExitHandler { void OnPointerExit(PointerEventData e); }
}

namespace TMPro
{
    public enum FontStyles { Normal }
    public enum TextAlignmentOptions { MidlineLeft }
    public class TMP_Text {
        public bool raycastTarget=true;
        public string text="";
        public float fontSize=13f, min, max;
        public RectTransform rectTransform=new();
        public GameObject gameObject=new();
        public Vector2 GetPreferredValues(string s,float w,float h) =>
            new(s.Sum(c=>c>=0x3000?1f:c==' '?0.32f:0.61f)*fontSize,1.3f*fontSize);
    }
}

namespace MGSC
{
    public class Settings {
        public int TradeMinReputationToExchange=-35, TradeMinReputationToSell=0, TradeMinReputationToBuy=0;
    }
    public static class Data { public static Settings Global=new(); }
    public enum StationStatus { Peaceful, LockedAfterCapture, Mission }
    public record Station(string Id,string OwnerFactionId,StationStatus State=StationStatus.Peaceful);
    public class Stations : Dictionary<string,Station> { public Station Get(string id,bool log)=>this.GetValueOrDefault(id); }
    public class Factions : Dictionary<string,Faction> { public Faction Get(string id,bool log)=>this.GetValueOrDefault(id); }
    public class FactionRecord { public bool CanBeTraded=true; }
    public class Faction {
        public string Id;
        public FactionRecord Record=new();
        public float PlayerReputation;
        public int PlayerTradePoints=50;
    }
    public class Missions {}
    public class SpaceTime {}
    public static class StationSystem {
        public static StationStatus GetStationStatus(Missions m,Factions f,SpaceTime t,Station s)=>s.State;
    }
    public class ProxyCorpDepartment { public string ProxyFactionId=""; }
    public class MagnumProgression {
        public bool HasTradeShuttleDepartment=true, TradeShuttleContraband;
        public ProxyCorpDepartment proxy=new();
        public T GetDepartment<T>() where T:class=>proxy as T;
    }
}

namespace ItemIntelligence
{
    public static partial class ModMain
    {
        // ACTUAL METHODS
        private sealed record LiveMarketEntry(string StationId, string Label, string SpaceObjectId,
            string OwnerFactionId, int OwnerRelation=-1, int? StationSellPrice=25, int? StationBuyPrice=19,
            int? Stock=12, int MissionArrivalState=1, int? StationBuyLastBatchPrice=15,
            int? StationSellLastBatchPrice=31, int? StationSellBatchPrice=140, int? StationBuyBatchPrice=88,
            int StationSellBatchQuantity=5, int StationBuyBatchQuantity=5);
        static class Game11 {
            public enum Feature { TradeAccess }
            public static bool Allows(string sha,Feature feature)=>sha=="fixture";
        }
        static class BrowserNavigation {
            public static int Tab=(int)BrowserTabId.Trade, ScrollOffset;
            public static void SetScrollOffset(int offset)=>ScrollOffset=offset;
        }
        static readonly Stations stations=new();
        static readonly Factions factions=new();
        static readonly MagnumProgression ship=new();
        static object _stationsState=stations, _factionsState=factions, _magnumProgression=ship,
            _tradeSpaceTimeState=new SpaceTime(), _tradeMissionsState=new Missions();
        static string _compatAssemblySha256="fixture", _inspectorItemId="ammo", _marketItemId="ammo";
        static bool _marketScanActive=false, _marketScanComplete=true, _runtimeFallbackResolveActive=false,
            _compatTrade=true, _inspectorOpen=true, _browserCatalogOpen=false, ShowSources=true,
            ShowTradeInformation=true, UsePreviousTradeLayout=false, exact=true;
        static int _marketStationIndex=9, refreshes=0, rescans=0, checks=0;
        static readonly List<LiveMarketEntry> MarketEntries=new(), TradeBuyEntries=new(), TradeSellEntries=new();
        static readonly List<int> MarketStations=new(){1};
        static readonly List<BrowserLine> BrowserLines=new();
        static readonly Dictionary<string,int> SpaceObjectRecordsById=new(){{"moon",1}};
        const int BrowserRowCapacity=32, BrowserCatalogRowCapacity=32;
        static int BrowserVisibleRows=5;
        static readonly TMP_Text _browserHelpText=new(),_browserScrollText=new();
        static readonly Search _browserSearchInput=new();
        static readonly GameObject _browserSearchDropdown=new(){activeSelf=false}, _inspectorRoot=new();
        static BrowserViewportGeometry _browserViewport=CalculateBrowserViewport(1280,800,false,100,false);
        static readonly Outline[] BrowserRowOutlines=Enumerable.Range(0,BrowserRowCapacity).Select(_=>new Outline()).ToArray();
        const float BrowserHelpFontSize=14f;
        const int BrowserHelpColor=0;
        static GameObject CreateBrowserText(string n,object parent,Vector2 a,Vector2 b,float fs,int c,FontStyles style,TextAlignmentOptions align)=>new();
        static void SetBrowserActiveIfChanged(GameObject g,bool active)=>g.SetActive(active);
        static void SetBrowserOutlineDistanceIfChanged(Outline o,Vector2 d)=>o.distance=d;
        static void SetBrowserTextIfChanged(TMP_Text t,string s)=>t.text=s;
        static void SetBrowserRectPositionIfChanged(RectTransform r,float x,float y)=>r.anchoredPosition=new(x,y);
        static void SetBrowserRectSizeIfChanged(RectTransform r,float x,float y)=>r.sizeDelta=new(x,y);
        static void SetBrowserFontSizeIfChanged(TMP_Text t,float x)=>t.fontSize=x;
        static void SetBrowserFontSizeMaxIfChanged(TMP_Text t,float x)=>t.max=x;
        static void SetBrowserFontSizeMinIfChanged(TMP_Text t,float x)=>t.min=x;
        static void SetBrowserWordWrappingIfChanged(TMP_Text t,bool x){}
        static void SetBrowserAutoSizingIfChanged(TMP_Text t,bool x){}
        static void AddCompatibilityUnavailableLine(string s)=>throw new Exception(s);
        static void EnsureTradeStateDependencies(){}
        static void BuildSpaceObjectIndex(){}
        static void StartMarketScan(string id,bool force=false) {
            rescans++;
            if(force) for(int i=0;i<MarketEntries.Count;i++) {
                var old=MarketEntries[i];
                MarketEntries[i]=old with {OwnerFactionId=stations[old.StationId].OwnerFactionId};
            }
        }
        static void PrepareTradePresentationEntries() {
            TradeSellEntries.Clear(); TradeBuyEntries.Clear();
            TradeSellEntries.AddRange(MarketEntries); TradeBuyEntries.AddRange(MarketEntries);
        }
        static void MarkTradeMissionCountdownUiRendered(){}
        static bool IsCurrent103TradeAssembly()=>exact;
        static void LogTradeLayoutDiagnostic(bool x,bool y){}
        static void AddTradePriceNote(string s)=>BrowserLines.Add(BrowserLine.Note(s));
        static string GetTradeMissionDisplay(LiveMarketEntry e)=>"6h";
        static string GetTradeTravelDisplay(LiveMarketEntry e)=>"9h";
        static string NormalizeModUiText(string s)=>s;
        static string LocalizeCandidates(string[] keys,string fallback)=>"Shuttle";
        static CultureInfo GetUiNumberCulture()=>CultureInfo.InvariantCulture;
        static Dictionary<string,string> labels=new();
        static string Ui(string key)=>labels[key];
        static void Check(bool success,string msg) {
            if(!success) throw new InvalidOperationException(msg);
            checks++;
        }
        static void RenderBrowserRowsOnly()=>RefreshTradeFocus();
        static void RenderBrowser(string id) {
            refreshes++; ClearTradeRows(); BrowserLines.Clear(); BuildBrowserTrade(id); RenderBrowserRowsOnly();
        }
        static void Key(KeyCode key) { Input.key=key; TickTradeFocus(); Input.key=KeyCode.None; }
        static void Boundaries(LiveMarketEntry entry,Faction f) {
            var settings=Data.Global;
            var saved=stations[entry.StationId];
            // Independent, deliberately asymmetric settings. The clamp and the
            // side must both be correct. These are not claimed game defaults.
            settings.TradeMinReputationToBuy=-60;
            foreach(float rep in new[]{-36f,-35.001f,-35f,-34f,-12f,-1f,-0.01f,0f,1f}) {
                f.PlayerReputation=rep;
                foreach(bool selling in new[]{false,true}) {
                    var r=new TradeRowInfo(entry,selling);
                    int limit=selling?0:-35;
                    bool failed=rep<limit;
                    Check(r.Access.Has(TradeLimit.Reputation)==failed,"threshold "+rep);
                    Check((r.Relation==-1)==failed,"red only when blocked "+rep);
                    if(failed) {
                        Check(r.Access.Minimum==limit && r.Badge.Contains(rep.ToString("R",CultureInfo.InvariantCulture)) &&
                            r.Badge.Contains(limit.ToString(CultureInfo.InvariantCulture)),"compact numbers");
                        Check(r.Detail("owner").Contains(Ui(selling?"ui.trade_sell_blocked":"ui.trade_buy_blocked")),"direction");
                    } else Check(r.Label("quote",true)=="quote" && r.Reasons=="","plain");
                }
            }
            f.PlayerReputation=-36;
            Check(ReadTradeAccess(entry,true).Has(TradeLimit.ShuttleReputation),"shuttle clamp");
            ship.TradeShuttleContraband=true;
            Check(ReadTradeAccess(entry,true).Limits==TradeLimit.Reputation,"contraband is separate");
            ship.TradeShuttleContraband=false;
            f.PlayerReputation=0;
            ship.proxy.ProxyFactionId=f.Id;
            var proxy=new TradeRowInfo(entry,true);
            Check(proxy.Relation!=-1 && proxy.Badge.Contains("Shuttle") &&
                !proxy.Detail("owner").Contains(Ui("ui.trade_sell_blocked")),"shuttle only");
            ship.proxy.ProxyFactionId="";
            f.Record.CanBeTraded=false;
            Check(ReadTradeAccess(entry,false).Limits==TradeLimit.Closed,"owner does not trade");
            f.Record.CanBeTraded=true;
            f.PlayerTradePoints=24;
            Check(ReadTradeAccess(entry,false).Limits==TradeLimit.Points &&
                ReadTradeAccess(entry,true).Limits==TradeLimit.None,"wallet side");
            f.PlayerTradePoints=25;
            Check(ReadTradeAccess(entry,false).Limits==TradeLimit.None,"exact payment");
            stations[saved.Id]=saved with {State=StationStatus.LockedAfterCapture};
            Check(ReadTradeAccess(entry,false).Limits==TradeLimit.Capture,"capture");
            stations[saved.Id]=saved with {State=StationStatus.Mission};
            f.PlayerTradePoints=23; f.PlayerReputation=-36;
            var combined=new TradeRowInfo(entry,false);
            Check(combined.Badge.EndsWith("+2") && combined.Reasons.Contains(Ui("ui.trade_mission_lock")) &&
                combined.Reasons.Contains("23 / 25") && combined.Reasons.Contains("-35"),"three independent causes");
            stations[saved.Id]=saved; f.PlayerTradePoints=50;
            settings.TradeMinReputationToBuy=0;
            f.PlayerReputation=float.NaN;
            Check(ReadTradeAccess(entry,true).Limits==TradeLimit.Unknown,"not a real reputation");
            f.PlayerReputation=-12;
            _tradeMissionsState=null;
            Check(ReadTradeAccess(entry,true).Limits==(TradeLimit.Unknown|TradeLimit.Reputation),"partial evidence");
            _tradeMissionsState=new Missions();
            _compatAssemblySha256="unknown";
            Check(ReadTradeAccess(entry,false).Limits==TradeLimit.Unknown,"shield");
            _compatAssemblySha256="fixture";
            _stationsState=null;
            var missing=new TradeRowInfo(entry,true);
            Check(missing.Relation==2 && !missing.Badge.Contains("0") && missing.Reasons.Contains(Ui("ui.state_unknown")),"no save");
            _stationsState=stations;
            _factionsState=null;
            Check(ReadTradeAccess(entry,false).Limits==TradeLimit.Unknown,"missing factions");
            _factionsState=factions;
            Check(ReadTradeAccess(entry with {OwnerFactionId="other"},false).Limits==TradeLimit.Unknown,"stale quote");
        }

        static void Layouts(string lang,Faction f) {
            f.PlayerReputation=-12;
            foreach(bool table in new[]{false,true})
            foreach(bool supported in new[]{false,true}) {
                UsePreviousTradeLayout=table; exact=supported;
                RenderBrowser("ammo");
                Check(TradeRows.Count==18 && BrowserLines.Count==21+(supported?1:0)+(table?2:0),
                    lang+" one quote per side and no unattached notes");
                foreach(var pair in TradeRows) {
                    var line=pair.Key; var r=pair.Value; bool selling=r.Access.StationBuys;
                    Check(line.Action.Kind==BrowserActionKind.OpenStarmap && line.Action.Payload==r.Entry.SpaceObjectId,"original route");
                    Check(line.FactionId==r.Entry.OwnerFactionId && (int)line.TradeArrivalState==1,"owner and mission");
                    bool limited=r.Entry.OwnerFactionId=="UnchainedBelt";
                    Check((line.FactionRelation==BrowserFactionRelation.Hostile)==limited,"per owner color");
                    Check(line.Left.StartsWith(r.Entry.Label) && line.Left.Count(c=>c=='\n')==(table&&!limited?0:1),"line count");
                    if(limited) {
                        Check(r.Badge.Contains("-12") && line.Left.EndsWith(r.Badge) && !r.Badge.Contains("{"),"bound status "+lang);
                        Check(r.Detail(ResolveFactionDisplayName(r.Access.Owner)).Contains("Пираты") && r.Detail(ResolveFactionDisplayName(r.Access.Owner)).Contains(r.Entry.Label),"owner and station");
                    } else Check(r.Badge=="" && r.Detail("owner")=="","normal row");
                    string price=selling?"19":"25";
                    if(table) {
                        Check(line.ColumnReward==price,"table price");
                        Check((supported?line.ColumnCurrent:line.ColumnUnlock)==(selling?"":"12"),"table stock");
                    } else {
                        Check(line.Left.Contains(price) && line.Right.Contains("9h") && line.Right.Contains("6h"),"card quote");
                        if(!selling) Check(line.ColumnReward.Contains("12"),"card stock");
                    }
                    if(limited) foreach(var screen in new[]{(1280,800),(1920,1080),(2560,1440)})
                    foreach(bool expanded in new[]{false,true}) foreach(int zoom in new[]{100,200}) {
                        _browserViewport=CalculateBrowserViewport(screen.Item1,screen.Item2,expanded,zoom,false);
                        float width=BrowserColumnCoordinate(table?(supported?250:324):390,_browserViewport.Width);
                        var cell=new TMP_Text{text=line.Left};
                        cell.rectTransform.sizeDelta=new(width,37f);
                        FitTradeBadge(line,cell);
                        Check(cell.text.Contains("-12") && cell.text.Contains("0") &&
                            (table||cell.text.Contains(price)),"compact values "+lang);
                        cell.fontSize=10.5f;
                        Check(cell.GetPreferredValues(cell.text.Split('\n')[1],32768,4096).x<=width,"synthetic width "+lang);
                    }
                }
            }
        }

        static void Interaction(Faction f) {
            _browserViewport=CalculateBrowserViewport(1280,800,false,100,false);
            UsePreviousTradeLayout=false; exact=true; ShowSources=false;
            RenderBrowser("ammo");
            int first=BrowserLines.FindIndex(x=>TradeRows.ContainsKey(x));
            BrowserNavigation.ScrollOffset=first;
            var binding=new TradeRowFocus {Slot=0};
            binding.OnPointerEnter(new());
            Check(_tradeDetail.text.Contains("Шверин") && _tradeDetail.text.Contains("Пираты") &&
                !_tradeDetail.raycastTarget && _tradeDetail.rectTransform.sizeDelta.x==700f,"pointer focus");
            ScrollBrowserRows(1);
            Check(_tradeDetail.text.Contains("Эхо-4") && !_tradeDetail.text.Contains("Шверин"),"stationary pointer after scroll");
            ScrollBrowserRows(1);
            Check(!_tradeDetail.gameObject.activeSelf && _browserHelpText.gameObject.activeSelf,"normal row clears");
            binding.OnPointerExit(new());
            BrowserNavigation.ScrollOffset=first;
            binding.OnSelect(new());
            Check(_tradeDetail.text.Contains("Шверин"),"selection callback");
            binding.OnDeselect(new());
            Key(KeyCode.DownArrow);
            Check(_tradeDetail.text.Contains("Шверин") && _tradeMarkedSlot==0,"keyboard first");
            Key(KeyCode.JoystickButton5);
            Check(_tradeDetail.text.Contains("Эхо-4") && _tradeMarkedSlot==1,"controller next");
            Key(KeyCode.JoystickButton4);
            Check(_tradeDetail.text.Contains("Шверин") && _tradeMarkedSlot==0,"controller previous");
            UsePreviousTradeLayout=true;
            RenderBrowser("ammo");
            Check(_tradeDetail.text.Contains("Шверин") && _tradeMarkedSlot==1,"stable identity across layout");
            _browserSearchInput.isFocused=true; Key(KeyCode.UpArrow);
            Check(!_tradeDetail.gameObject.activeSelf,"no input in search");
            _browserSearchInput.isFocused=false;
            _browserCatalogOpen=true; Key(KeyCode.JoystickButton5);
            Check(!_tradeDetail.gameObject.activeSelf,"no input in catalog");
            _browserCatalogOpen=false;
            BrowserNavigation.Tab=(int)BrowserTabId.Recipes; Key(KeyCode.JoystickButton5);
            Check(!_tradeDetail.gameObject.activeSelf,"no input on other tab");
            BrowserNavigation.Tab=(int)BrowserTabId.Trade;
            UsePreviousTradeLayout=false; RenderBrowser("ammo");
            Time.unscaledTime=1; int before=refreshes;
            TickTradeAccess();
            Check(refreshes==before && rescans==0,"stable snapshot");
            f.PlayerReputation=0; Time.unscaledTime+=1; TickTradeAccess();
            Check(!_tradeHasLimits && refreshes==before+1 && rescans==0,"zero passes without reopening");
            f.PlayerReputation=-1; Time.unscaledTime+=1; TickTradeAccess();
            Check(_tradeHasLimits && refreshes==before+2 && rescans==0,"negative blocks");
            var id=MarketEntries[0].StationId;
            stations[id]=stations[id] with {OwnerFactionId="AnCom"};
            Time.unscaledTime+=1; TickTradeAccess();
            Check(rescans==1 && TradeInfoAt(first)==null && TradeInfoAt(first+1)!=null,"only captured station changes");
            Time.unscaledTime+=1; TickTradeAccess();
            Check(rescans==1,"capture does not trigger a scan loop");
        }

        public static string Run(string path,string table) {
            CheckFactionNames(path,table);
            var f=factions["UnchainedBelt"]=new(){Id="UnchainedBelt",PlayerReputation=-12};
            factions["AnCom"]=new(){Id="AnCom",PlayerReputation=10};
            for(int i=0;i<9;i++) {
                string id="station"+i, owner=i<2?f.Id:"AnCom";
                string label=i==0?"Гейст  —  Шверин":i==1?"Сатурн / Феба  —  Эхо-4":"Site "+i;
                stations[id]=new(id,owner);
                MarketEntries.Add(new(id,label,"body"+i,owner,i<2?-1:1));
            }
            var langFiles=Directory.GetFiles(path,"*.lang").Where(x=>Path.GetFileName(x)!="TranslationTemplate.lang").ToArray();
            Check(langFiles.Length==11,"languages");
            foreach(string file in langFiles) {
                labels=File.ReadAllLines(file).Where(x=>x.StartsWith("ui.") && x.Contains('\t'))
                    .Select(x=>x.Split('\t',2)).ToDictionary(x=>x[0],x=>x[1]);
                Boundaries(MarketEntries[0],f);
                Layouts(Path.GetFileName(file),f);
            }
            CheckTradeOwnerText(path);
            Interaction(f);
            return "PASS "+checks+" trade assertions (mock API, input callbacks and synthetic glyph metrics)";
        }
    }
}
