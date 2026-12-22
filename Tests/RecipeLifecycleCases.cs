// Exercise the production tick, chip-source builder and navigation/preview
// methods together. Inventory, tooltip renderer and index contents are fixtures.
namespace ItemIntelligence
{
    public static partial class ModMain
    {
        private sealed record BasePickupItem(string Id, string Unlock);
        private sealed class BasePickupItemRecord {}
        private sealed class PreviewImage
        {
            public object sprite;
            public bool enabled;
        }
        private static PreviewImage _browserPreviewImage = new();
        private static object TryResolveItemSmallIcon(string id) => id;
        private sealed class Preview
        {
            public BasePickupItem Item;
            public string Type;
            public void Initialize(BasePickupItem value, BasePickupItemRecord record) { Item = value; Type = value.Id; }
            public void Initialize(string id) { Item = null; Type = id; }
            public void InitializeSimpleTooltip(string id) { Initialize(id); }
        }
        private static Preview _browserPreviewTooltipHandler = new();
        private static string _browserPreviewTooltipItemId = "";
        private static BasePickupItem _browserPreviewLiveItem;
        private static object _lastItemPointerHandler, _lastItemSlot = null;
        private static object GetMember(object target, string name) => name == "_item" ? target : null;
        private static BasePickupItemRecord ResolveBrowserPreviewRecord(string id, BasePickupItem item) => new();
        private static BasePickupItem CreateBrowserTooltipPreviewItem(string id, string unlock) =>
            string.IsNullOrEmpty(unlock) ? null : new(id, unlock);
        private static string ResolveStaticRelationItemId(string id) => id;
        private static string Ui(string key) => key;
        private static string LocalizeItem(string id) => id;
        private static class BrowserLine
        {
            public static string Normal(string left, string right) => left + "=" + right;
            public static string Header(string left, string right) => left + ":";
            public static string RecipeChipSource(string chip, string label, string unlock) => chip + "/" + label + "/" + unlock;
        }

        private static bool _compatAmmo, _ammoWarmupActive, _ammoWarmupComplete;
        private static int _ammoWarmupPhase, _ammoWarmupIndex, _ammoFinalizeWeaponIndex;
        private static int _ammoMeleeDescriptorSuppressedWeapons = 0;
        private static readonly List<KeyValuePair<string,object>> AmmoWarmupItems = new();
        private static readonly List<int> AmmoWarmupWeapons = new(), AmmoWarmupKeysByItem = new(),
            ItemRecordsById = new(), WeaponsByItem = new(), CompatibleWeaponsByAmmo = new(),
            WeaponModeRecordsById = new(), WeaponModeStatsByRawId = new(), WeaponModeIconsByRawId = new(),
            ItemsUnlockedByDatadisk = new(), UnlockPoolSizeByDatadisk = new(), AmmoFinalizeCompatibleBuffer = new();
        private static readonly Dictionary<string,List<string>> DatadisksByUnlockedItem = new();
        private static readonly Dictionary<string,Dictionary<string,List<string>>> DatadiskVariants = new();
        private static bool PerformanceBudgetExceeded(long start, double milliseconds) => false;
        private static int CountWeaponsWithModes() => 0;
        private static int CountIndexedWeaponModes() => 0;
        private static void AuditAmmoRelationsAfterWarmup() {}
        private static void LogItemGraphDiagnostic(string id) {}
        private static void FinalizeAmmoWarmupWeapon(int weapon) {}
        private static void TripCompatibilityFeatureRuntime(string name, Exception error)
        {
            if (error.Message != "fixture abort") throw error;
            _compatAmmo = false;
        }
        private static void AnalyzeAmmoItemGraph(string key, object record)
        {
            if (key == "abort") throw new Exception("fixture abort");
            if (key != "low_chip") return;
            DatadisksByUnlockedItem["stationary_turret"] = new() {"low_chip"};
            DatadiskVariants["low_chip"] = new() {["stationary_turret"] = new() {"stationary_turret"}};
        }
        private static void ColdRecipe(string outcome)
        {
            _inspectorOpen = _compatAmmo = _ammoWarmupActive = true;
            _ammoWarmupComplete = false;
            DatadisksByUnlockedItem.Clear();
            DatadiskVariants.Clear();
            for (int i=0; i<18; i++) AmmoWarmupItems.Add(new("unrelated",i));
            AmmoWarmupItems.Add(new(outcome,18));
            _inspectorItemId = "stationary_turret";
            BrowserNavigation.Begin((int)BrowserTabId.Recipes);
            RenderBrowser(_inspectorItemId);
            CheckNavigationAdapter(BrowserLines.Count==1 && BrowserLines[0]=="ui.recipe_source=ui.recipe_source_loading",
                "cold card is pending, never unknown");
        }
        private static void OpenPhysical(BasePickupItem item)
        {
            _inspectorItemId = item.Id;
            _lastItemPointerHandler = item;
            _browserPreviewLiveItem = ResolveBrowserPreviewLiveItem(item.Id);
            BrowserNavigation.Begin(0);
            RenderBrowser(item.Id);
            PrepareBrowserPreviewTooltipHandler(item.Id);
            CheckNavigationAdapter(ReferenceEquals(_browserPreviewTooltipHandler.Item, item), "F2 uses this inventory instance");
        }
        private static void CheckGeneric(string scenario)
        {
            PrepareBrowserPreviewTooltipHandler("low_chip");
            CheckNavigationAdapter(_browserPreviewLiveItem == null && _browserPreviewTooltipHandler.Item == null &&
                _browserPreviewTooltipHandler.Type == "low_chip" && BrowserNavigation.RecipeUnlockId=="", scenario);
        }
        private static void RecipeLifecycleCases()
        {
            foreach (string end in new[] { "low_chip", "no_chip", "abort" })
            {
                ColdRecipe(end);
                int n=RenderedItems.Count;
                TickAmmoFeatureFrameWork();
                CheckNavigationAdapter(RenderedItems.Count==n && RecipeChipSourcesPending(), "first slice does not redraw");
                TickAmmoFeatureFrameWork();
                if (end!="abort")
                {
                    CheckNavigationAdapter(RenderedItems.Count==n && !RecipeChipSourcesReady(), "no partial graph");
                    TickAmmoFeatureFrameWork();
                }
                for (int i=0;i<5;i++) TickAmmoFeatureFrameWork();
                CheckNavigationAdapter(RenderedItems.Count==n+1 && !RecipeChipSourcesPending(), "one terminal refresh "+end);
                if (end=="low_chip")
                    CheckNavigationAdapter(BrowserLines.Count==2 && BrowserLines[1]=="low_chip/stationary_turret/stationary_turret",
                        "late source without station change, scroll or user input");
                else CheckNavigationAdapter(BrowserLines.Count==1 && BrowserLines[0]=="ui.recipe_source=ui.state_unknown",
                    "unresolved stays unknown after completion or fault");
            }
            // No link is inferred from a chip type or an unfinished variant.
            ColdRecipe("no_chip");
            DatadisksByUnlockedItem["stationary_turret"] = new() {"low_chip"};
            DatadiskVariants["low_chip"] = new() {["worker_pistol_1"] = new() {"worker_pistol_1"}};
            BrowserNavigation.SetScrollOffset(4);
            for (int i=0;i<5;i++) TickAmmoFeatureFrameWork();
            CheckNavigationAdapter(BrowserLines.Count==1 && BrowserLines[0]=="ui.recipe_source=ui.state_unknown" &&
                BrowserNavigation.ScrollOffset==4, "unrelated unlock is not the source, scroll stays in place");
            BrowserLines.Clear();
            AddRecipeChipSources("stationary_turret",true);
            CheckNavigationAdapter(BrowserLines.Count==0,"learned recipe with no known source needs no warning");
            foreach (int tab in new[] {-1, (int)BrowserTabId.Trade, (int)BrowserTabId.Ammo, (int)BrowserTabId.Overview})
            {
                ColdRecipe("low_chip");
                if (tab<0) _inspectorOpen=false; else BrowserNavigation.SwitchTab(tab);
                int n=RenderedItems.Count;
                for (int i=0;i<5;i++) TickAmmoFeatureFrameWork();
                int expected=(tab==(int)BrowserTabId.Ammo || tab==(int)BrowserTabId.Overview) ? 1 : 0;
                CheckNavigationAdapter(RenderedItems.Count==n+expected, "only the active dependent tab refreshes");
            }

            KnownItems.Add("low_chip"); KnownItems.Add("stationary_turret");
            var first=new BasePickupItem("low_chip","worker_pistol_1");
            var second=new BasePickupItem("low_chip","stationary_turret");
            OpenPhysical(first);
            CheckNavigationAdapter(!NavigateBrowserToItem("missing",false,"Search") &&
                ReferenceEquals(first,_browserPreviewLiveItem) && BrowserNavigation.HistoryCount==0,
                "an invalid target cannot discard the current origin");
            BrowserNavigation.SetScrollOffset(9);
            SelectBrowserCatalogItem("low_chip");
            CheckGeneric("same-ID generic catalog cannot borrow a physical unlock");
            CheckNavigationAdapter(NavigateBrowserBack() && BrowserNavigation.ScrollOffset==9, "same-ID origin has a Back entry");
            PrepareBrowserPreviewTooltipHandler("low_chip");
            CheckNavigationAdapter(ReferenceEquals(_browserPreviewTooltipHandler.Item,first),"only explicit Back restores origin");
            foreach (string src in new[] {"Search","Favorites","Recent"})
            {
                OpenPhysical(second);
                CheckNavigationAdapter(BrowserNavigation.HistoryCount==0, "new F2 clears old history");
                NavigateBrowserToItem("low_chip",false,src);
                CheckGeneric(src);
                NavigateBrowserToItem("stationary_turret",false,"Item icon");
                CheckNavigationAdapter(NavigateBrowserBack(), "generic snapshot is present");
                CheckGeneric("Back to generic does not revive instance");
                CheckNavigationAdapter(NavigateBrowserBack() && !NavigateBrowserBack(), "only current session's F2 entry");
                PrepareBrowserPreviewTooltipHandler("low_chip");
                CheckNavigationAdapter(ReferenceEquals(_browserPreviewTooltipHandler.Item,second),"new F2 restores second chip only");
            }
            OpenPhysical(first);
            NavigateBrowserToItem("low_chip",true,"Chip icon","stationary_turret");
            PrepareBrowserPreviewTooltipHandler("low_chip");
            CheckNavigationAdapter(_browserPreviewLiveItem==null && _browserPreviewTooltipHandler.Item.Unlock=="stationary_turret",
                "a recipe link binds its exact result");
            SelectBrowserCatalogItem("low_chip");
            CheckGeneric("recipe to generic clears the unlock");
            CheckNavigationAdapter(NavigateBrowserBack(),"recipe snapshot exists");
            PrepareBrowserPreviewTooltipHandler("low_chip");
            CheckNavigationAdapter(_browserPreviewLiveItem==null && _browserPreviewTooltipHandler.Item.Unlock=="stationary_turret",
                "recipe snapshot does not restore another physical chip");
            BrowserNavigation.Close();
            CheckNavigationAdapter(BrowserNavigation.HistoryCount==0 && BrowserNavigation.RecipeUnlockId=="",
                "a new session cannot revive this chip");
            var conflicting=new BrowserNavigationSnapshot("low_chip",0,0,"stationary_turret",first);
            CheckNavigationAdapter(conflicting.LiveOrigin==null,"recipe snapshots reject physical origins");
            GC.KeepAlive(first); GC.KeepAlive(second);
        }
    }
}
