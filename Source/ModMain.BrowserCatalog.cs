using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using MGSC;

namespace ItemIntelligence
{
    /// <summary>
    /// Catalog controller and user-owned catalog data. Favorites persist in the mod
    /// configuration directory; recent items and Back navigation remain session-only.
    /// No game/save state is read through a mutation path or written by this owner.
    /// </summary>
    public static partial class ModMain
    {
        private static string BrowserFavoritesPath
        {
            get { return Path.Combine(ConfigDirectory, "favorites.txt"); }
        }

        private static void EnsureCatalogPreferencesLoaded()
        {
            if (_browserCatalogPreferencesLoaded) return;
            _browserCatalogPreferencesLoaded = true;
            BrowserFavoriteItemIds.Clear();

            try
            {
                Directory.CreateDirectory(ConfigDirectory);
                if (!File.Exists(BrowserFavoritesPath)) return;

                string[] lines = File.ReadAllLines(BrowserFavoritesPath, new UTF8Encoding(false, true));
                int limit = Math.Min(lines.Length, 4096);
                for (int i = 0; i < limit; i++)
                {
                    string itemId = (lines[i] ?? string.Empty).Trim();
                    if (itemId.Length == 0 || itemId.StartsWith("#", StringComparison.Ordinal)) continue;
                    if (itemId.Length > 256) continue;
                    BrowserFavoriteItemIds.Add(itemId);
                }

                VerboseLog("[ItemIntelligence] Catalog favorites loaded: " +
                    BrowserFavoriteItemIds.Count.ToString(CultureInfo.InvariantCulture) + ".");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ItemIntelligence] Catalog favorites load failed; in-memory favorites remain available: " +
                    ex.Message);
            }
        }

        private static void SaveCatalogFavorites()
        {
            EnsureCatalogPreferencesLoaded();
            string temporaryPath = BrowserFavoritesPath + ".tmp";

            try
            {
                Directory.CreateDirectory(ConfigDirectory);
                List<string> favorites = new List<string>(BrowserFavoriteItemIds);
                favorites.Sort(StringComparer.OrdinalIgnoreCase);

                List<string> lines = new List<string>(favorites.Count + 1);
                lines.Add("# Item Intelligence favorites - one stable item ID per line");
                lines.AddRange(favorites);

                if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
                File.WriteAllLines(temporaryPath, lines.ToArray(), new UTF8Encoding(false));

                if (File.Exists(BrowserFavoritesPath))
                {
                    try
                    {
                        File.Replace(temporaryPath, BrowserFavoritesPath, null);
                    }
                    catch
                    {
                        File.Copy(temporaryPath, BrowserFavoritesPath, true);
                        File.Delete(temporaryPath);
                    }
                }
                else
                {
                    File.Move(temporaryPath, BrowserFavoritesPath);
                }
            }
            catch (Exception ex)
            {
                try { if (File.Exists(temporaryPath)) File.Delete(temporaryPath); }
                catch { }
                Debug.LogWarning("[ItemIntelligence] Catalog favorites save failed; the current session still keeps the change: " +
                    ex.Message);
            }
        }

        private static bool IsBrowserFavorite(string itemId)
        {
            EnsureCatalogPreferencesLoaded();
            return !string.IsNullOrEmpty(itemId) && BrowserFavoriteItemIds.Contains(itemId);
        }

        private static void ToggleBrowserFavorite(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || !IsKnownItemId(itemId)) return;
            EnsureCatalogPreferencesLoaded();

            bool added;
            if (BrowserFavoriteItemIds.Contains(itemId))
            {
                BrowserFavoriteItemIds.Remove(itemId);
                added = false;
            }
            else
            {
                BrowserFavoriteItemIds.Add(itemId);
                added = true;
            }

            SaveCatalogFavorites();
            UpdateBrowserHeaderActions();
            if (_browserCatalogOpen) RefreshBrowserCatalog();
            VerboseLog("[ItemIntelligence] Catalog favorite " + (added ? "added: " : "removed: ") + itemId + ".");
        }

        private static void RecordBrowserItemVisit(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || !IsKnownItemId(itemId)) return;

            for (int i = BrowserRecentItemIds.Count - 1; i >= 0; i--)
            {
                if (string.Equals(BrowserRecentItemIds[i], itemId, StringComparison.OrdinalIgnoreCase))
                    BrowserRecentItemIds.RemoveAt(i);
            }

            BrowserRecentItemIds.Insert(0, itemId);
            while (BrowserRecentItemIds.Count > BrowserRecentItemLimit)
                BrowserRecentItemIds.RemoveAt(BrowserRecentItemIds.Count - 1);
        }

        private static void ClearBrowserRecentItems()
        {
            BrowserRecentItemIds.Clear();
            _browserCatalogScrollOffset = 0;
            RefreshBrowserCatalog();
            VerboseLog("[ItemIntelligence] Catalog session history cleared.");
        }

        private static void PushBrowserNavigationState()
        {
            BrowserNavigation.Push(_inspectorItemId, _browserPreviewLiveItem);
        }

        private static bool NavigateBrowserToItem(string itemId, bool resetToOverview, string source, string recipeUnlockId = "")
        {
            if (!_inspectorOpen || string.IsNullOrEmpty(itemId) || !IsKnownItemId(itemId))
                return false;

            float navigationStarted = Time.realtimeSinceStartup;
            bool changed = !string.Equals(_inspectorItemId, itemId, StringComparison.OrdinalIgnoreCase);
            bool wasLandingContext = BrowserNavigation.Tab == (int)BrowserTabId.Overview;
            bool previewChanged = _browserPreviewLiveItem != null ||
                !string.Equals(BrowserNavigation.RecipeUnlockId, recipeUnlockId ?? string.Empty, StringComparison.Ordinal);
            if (changed || previewChanged) PushBrowserNavigationState();

            CloseBrowserCatalog();
            HideBrowserPreviewTooltip();
            // Even a same-ID catalog, favorite or search result means a type,
            // not the instance that was under the pointer on the original F2.
            _browserPreviewLiveItem = null;
            _inspectorItemId = itemId;
            BrowserNavigation.StartItem(resetToOverview || (changed && wasLandingContext)
                ? (int)ResolveAdaptiveEntryTab(itemId) : BrowserNavigation.Tab, recipeUnlockId);
            _secretDataSelectedFactionId = string.Empty;
            _marketScanActive = false;
            _marketScanComplete = false;

            RecordBrowserItemVisit(itemId);
            if (BrowserNavigation.Tab == (int)BrowserTabId.Trade && (ShowSources || ShowTradeInformation))
                StartMarketScan(itemId);

            float renderStarted = Time.realtimeSinceStartup;
            RenderBrowser(itemId);
            float renderMs = (Time.realtimeSinceStartup - renderStarted) * 1000f;
            float navigationMs = (Time.realtimeSinceStartup - navigationStarted) * 1000f;
            ReportBrowserPerformanceBudget(itemId, false, navigationMs, renderMs);
            if (!string.IsNullOrEmpty(source))
                VerboseLog("[ItemIntelligence] " + source + " selected: " + itemId + ".");
            return true;
        }

        private static bool NavigateBrowserBack()
        {
            BrowserNavigationSnapshot snapshot;
            if (BrowserNavigation.TryBack(IsKnownItemId, out snapshot))
            {
                CloseBrowserCatalog();
                HideBrowserPreviewTooltip();
                _inspectorItemId = snapshot.ItemId;
                BasePickupItem origin = snapshot.LiveOrigin as BasePickupItem;
                _browserPreviewLiveItem = origin != null && origin.Id == snapshot.ItemId ? origin : null;
                BrowserNavigation.Restore(snapshot);
                _secretDataSelectedFactionId = string.Empty;
                _marketScanActive = false;
                _marketScanComplete = false;
                RecordBrowserItemVisit(_inspectorItemId);
                if (BrowserNavigation.Tab == (int)BrowserTabId.Trade && (ShowSources || ShowTradeInformation))
                    StartMarketScan(_inspectorItemId);
                RenderBrowser(_inspectorItemId);
                VerboseLog("[ItemIntelligence] Browser Back restored: " + _inspectorItemId + ".");
                return true;
            }

            UpdateBrowserHeaderActions();
            return false;
        }

        private static void ToggleBrowserCatalog()
        {
            if (_browserCatalogOpen) CloseBrowserCatalog();
            else OpenBrowserCatalog();
        }

        private static void OpenBrowserCatalog()
        {
            if (!_inspectorOpen) return;
            if (!_compatSearchCatalog)
            {
                Debug.LogWarning("[ItemIntelligence] Catalog unavailable: " +
                    GetCompatibilityReason("SearchCatalog"));
                return;
            }
            EnsureBrowserCatalogUi();
            if (_browserCatalogPanel == null) return;

            EnsureCatalogPreferencesLoaded();
            EnsureBrowserSearchIndexWarmup();
            HideBrowserSearchDropdown();
            if (_browserSearchInput != null) _browserSearchInput.DeactivateInputField();
            _browserCatalogOpen = true;
            _browserCatalogScrollOffset = 0;
            RefreshBrowserCatalog();
            _browserCatalogPanel.SetActive(true);
            _browserCatalogPanel.transform.SetAsLastSibling();
            UpdateBrowserCatalogButtonStyle();
        }

        private static void CloseBrowserCatalog()
        {
            CloseBrowserWeaponTypeChoices();
            _browserCatalogOpen = false;
            if (_browserCatalogPanel != null) _browserCatalogPanel.SetActive(false);
            UpdateBrowserCatalogButtonStyle();
        }

        private static void SetBrowserCatalogScope(int scope)
        {
            scope = Math.Max(0, Math.Min(BrowserCatalogScopeCount - 1, scope));
            _browserCatalogScope = (BrowserCatalogScope)scope;
            _browserCatalogScrollOffset = 0;
            RefreshBrowserCatalog();
        }

        private static void SetBrowserCatalogCategory(int category)
        {
            CloseBrowserWeaponTypeChoices();
            category = Math.Max(0, Math.Min(BrowserCatalogCategoryCount - 1, category));
            _browserCatalogCategory = category;
            _browserCatalogScrollOffset = 0;
            RefreshBrowserCatalog();
        }

        private static void CycleBrowserCatalogDataFilter()
        {
            int count = (int)BrowserCatalogDataFilter.Count;
            int current = (int)_browserCatalogDataFilter;
            for (int offset = 1; offset <= count; offset++)
            {
                BrowserCatalogDataFilter candidate = (BrowserCatalogDataFilter)((current + offset) % count);
                if (!IsBrowserCatalogDataFilterAvailable(candidate)) continue;
                _browserCatalogDataFilter = candidate;
                _browserCatalogScrollOffset = 0;
                RefreshBrowserCatalog();
                return;
            }
        }

        private static void CycleBrowserCatalogSortMode()
        {
            if (_browserCatalogScope == BrowserCatalogScope.Recent) return;
            int count = (int)BrowserCatalogSortMode.Count;
            _browserCatalogSortMode = (BrowserCatalogSortMode)(((int)_browserCatalogSortMode + 1) % count);
            _browserCatalogScrollOffset = 0;
            RefreshBrowserCatalog();
        }

        private static void ToggleBrowserCatalogSortDirection()
        {
            if (_browserCatalogScope == BrowserCatalogScope.Recent) return;
            _browserCatalogSortDescending = !_browserCatalogSortDescending;
            _browserCatalogScrollOffset = 0;
            RefreshBrowserCatalog();
        }

        private static void ResetBrowserCatalogFiltersOrHistory()
        {
            if (_browserCatalogScope == BrowserCatalogScope.Recent)
            {
                ClearBrowserRecentItems();
                return;
            }

            _browserCatalogCategory = 0;
            _browserCatalogWeaponClass = string.Empty;
            CloseBrowserWeaponTypeChoices();
            _browserCatalogDataFilter = BrowserCatalogDataFilter.Any;
            _browserCatalogSortMode = BrowserCatalogSortMode.Name;
            _browserCatalogSortDescending = false;
            _browserCatalogScrollOffset = 0;
            RefreshBrowserCatalog();
        }

        private static void ScrollBrowserCatalogRows(int delta)
        {
            if (!_browserCatalogOpen || delta == 0) return;
            int maxOffset = Math.Max(0, BrowserCatalogFilteredItemIds.Count - BrowserCatalogVisibleRows);
            int next = Mathf.Clamp(_browserCatalogScrollOffset + delta, 0, maxOffset);
            if (next == _browserCatalogScrollOffset) return;
            _browserCatalogScrollOffset = next;
            RenderBrowserCatalogRows();
        }

        private static bool IsBrowserCatalogDataFilterAvailable(BrowserCatalogDataFilter filter)
        {
            switch (filter)
            {
                case BrowserCatalogDataFilter.Recipes: return _compatRecipes && ShowRecipes;
                case BrowserCatalogDataFilter.Sources: return _compatRecipes && ShowRecipes;
                case BrowserCatalogDataFilter.Consumers: return _compatRecipes && ShowRecipes;
                case BrowserCatalogDataFilter.Magnum: return _compatMagnum && ShowMagnumUses;
                case BrowserCatalogDataFilter.Factions: return _compatFactions;
                case BrowserCatalogDataFilter.Ammo: return _compatAmmo && ShowAmmoRelations;
                case BrowserCatalogDataFilter.Disassembly: return _compatDisassembly;
                default: return true;
            }
        }

        private static bool BrowserCatalogItemPassesDataFilter(string itemId)
        {
            string relationId = ResolveStaticRelationItemId(itemId);
            switch (_browserCatalogDataFilter)
            {
                case BrowserCatalogDataFilter.Recipes:
                    return GetListCount(UsedInRecipes, relationId) > 0 ||
                           GetListCount(CraftedFromRecipes, relationId) > 0 ||
                           GetListCount(StationProductionByOutputItem, relationId) > 0 ||
                           GetListCount(StationProductionByInputItem, relationId) > 0;
                case BrowserCatalogDataFilter.Sources:
                    return GetListCount(StationProductionByOutputItem, relationId) > 0;
                case BrowserCatalogDataFilter.Consumers:
                    return GetListCount(StationProductionByInputItem, relationId) > 0;
                case BrowserCatalogDataFilter.Magnum:
                    return HasVisibleMagnumUses(itemId);
                case BrowserCatalogDataFilter.Factions:
                    return FactionTechUnlocksByItem.ContainsKey(itemId);
                case BrowserCatalogDataFilter.Ammo:
                    return WeaponsByItem.ContainsKey(relationId) ||
                           CompatibleWeaponsByAmmo.ContainsKey(relationId);
                case BrowserCatalogDataFilter.Disassembly:
                    return GetDisassemblyOutputCount(itemId) > 0 ||
                           GetDisassemblySourceCount(itemId) > 0;
                default:
                    return true;
            }
        }

        private static int CompareBrowserCatalogItems(string a, string b)
        {
            int result = 0;
            if (_browserCatalogSortMode == BrowserCatalogSortMode.Tech)
            {
                int techA, techB;
                bool hasTechA = TryGetExactItemTechLevel(a, out techA);
                bool hasTechB = TryGetExactItemTechLevel(b, out techB);
                if (hasTechA != hasTechB) result = hasTechA ? -1 : 1;
                else if (hasTechA) result = techA.CompareTo(techB);
            }
            else if (_browserCatalogSortMode == BrowserCatalogSortMode.ItemId)
            {
                result = string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
            }

            if (result == 0 && _browserCatalogSortMode != BrowserCatalogSortMode.ItemId)
            {
                string an;
                string bn;
                if (!BrowserSearchDisplayNames.TryGetValue(a, out an)) an = a;
                if (!BrowserSearchDisplayNames.TryGetValue(b, out bn)) bn = b;
                result = string.Compare(an, bn, StringComparison.CurrentCultureIgnoreCase);
            }

            if (result == 0)
                result = string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
            return _browserCatalogSortDescending ? -result : result;
        }

        private static readonly CatalogSortCache BrowserCatalogSort = new CatalogSortCache();

        private static void RefreshBrowserCatalog()
        {
            long refreshStarted = System.Diagnostics.Stopwatch.GetTimestamp();
            if (!IsBrowserCatalogDataFilterAvailable(_browserCatalogDataFilter))
                _browserCatalogDataFilter = BrowserCatalogDataFilter.Any;

            BrowserCatalogFilteredItemIds.Clear();
            IList<string> source = _browserCatalogScope == BrowserCatalogScope.Recent
                ? (IList<string>)BrowserRecentItemIds
                : (IList<string>)BrowserSearchIndexItemIds;

            for (int i = 0; i < source.Count; i++)
            {
                string itemId = source[i];
                if (string.IsNullOrEmpty(itemId) || !IsKnownItemId(itemId)) continue;
                if (_browserCatalogScope == BrowserCatalogScope.Favorites &&
                    !BrowserFavoriteItemIds.Contains(itemId)) continue;

                int category;
                if (!BrowserCatalogCategoryByItem.TryGetValue(itemId, out category)) category = 8;
                if (_browserCatalogCategory != 0 && category != _browserCatalogCategory) continue;
                if (!BrowserCatalogItemMatchesWeaponClass(itemId)) continue;
                if (!BrowserCatalogItemPassesDataFilter(itemId)) continue;

                string name;
                if (!BrowserSearchDisplayNames.TryGetValue(itemId, out name) || string.IsNullOrEmpty(name))
                    continue;
                BrowserCatalogFilteredItemIds.Add(itemId);
            }

            long sortStarted = System.Diagnostics.Stopwatch.GetTimestamp();
            bool sortReused = false;
            if (_browserCatalogScope != BrowserCatalogScope.Recent)
                sortReused = BrowserCatalogSort.Sort(BrowserCatalogFilteredItemIds, CompareBrowserCatalogItems,
                    _browserSearchIndexRevision, (int)_browserCatalogSortMode, _browserCatalogSortDescending,
                    CultureInfo.CurrentCulture.CompareInfo.Name,
                    _browserCatalogSortMode != BrowserCatalogSortMode.Tech);

            long rowsStarted = System.Diagnostics.Stopwatch.GetTimestamp();
            RenderBrowserCatalogRows();
            if (VerboseLogging)
            {
                long finished = System.Diagnostics.Stopwatch.GetTimestamp();
                double msPerTick = 1000d / System.Diagnostics.Stopwatch.Frequency;
                VerboseLog("[ItemIntelligence][CatalogPerf] items=" + BrowserCatalogFilteredItemIds.Count +
                    ", filter=" + ((sortStarted - refreshStarted) * msPerTick).ToString("0.00", CultureInfo.InvariantCulture) +
                    "ms, sort=" + ((rowsStarted - sortStarted) * msPerTick).ToString("0.00", CultureInfo.InvariantCulture) +
                    "ms, rows=" + ((finished - rowsStarted) * msPerTick).ToString("0.00", CultureInfo.InvariantCulture) +
                    "ms, reused=" + sortReused + ".");
            }
        }

        private static void SelectBrowserCatalogItem(string itemId)
        {
            NavigateBrowserToItem(itemId, false, "Catalog");
        }

        private static int ClassifyCatalogItem(string itemId)
        {
            object record;
            if (!ItemRecordsById.TryGetValue(itemId, out record) || record == null) return 8;

            List<object> graph = BuildRelevantItemGraph(record, 3, 48);
            bool weapon = false, armor = false, ammo = false, implant = false;
            bool consumable = false, chip = false, container = false;

            for (int i = 0; i < graph.Count; i++)
            {
                object node = graph[i];
                if (node == null) continue;
                ObserveCanonicalItemMetadataNode(itemId, node);
                string name = node.GetType().Name ?? string.Empty;

                if (name.IndexOf("AmmoRecord", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("AmmoDescriptor", StringComparison.OrdinalIgnoreCase) >= 0) ammo = true;
                else if (name.IndexOf("Implant", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("Augmentation", StringComparison.OrdinalIgnoreCase) >= 0) implant = true;
                else if (name.IndexOf("WeaponRecord", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("WeaponDescriptor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("ThrowingWeapon", StringComparison.OrdinalIgnoreCase) >= 0) weapon = true;
                else if (name.IndexOf("Armor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("Helmet", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("Vest", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("Backpack", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("Glasses", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("Boots", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("Leggings", StringComparison.OrdinalIgnoreCase) >= 0) armor = true;
                else if (name.IndexOf("Consumable", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("Food", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("Medkit", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("Medicine", StringComparison.OrdinalIgnoreCase) >= 0) consumable = true;
                else if (name.IndexOf("Datadisk", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("DataDisk", StringComparison.OrdinalIgnoreCase) >= 0) chip = true;
                else if (name.IndexOf("Container", StringComparison.OrdinalIgnoreCase) >= 0) container = true;
            }

            string raw = itemId ?? string.Empty;
            if (raw.IndexOf("container", StringComparison.OrdinalIgnoreCase) >= 0 ||
                raw.IndexOf("_box", StringComparison.OrdinalIgnoreCase) >= 0 ||
                raw.IndexOf("case", StringComparison.OrdinalIgnoreCase) >= 0) container = true;

            if (ammo) return 3;
            if (implant) return 4;
            if (weapon) return 1;
            if (armor) return 2;
            if (consumable) return 5;
            if (chip) return 6;
            if (container) return 7;
            return 8;
        }


    }
}
