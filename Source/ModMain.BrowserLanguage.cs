namespace ItemIntelligence
{
    public static partial class ModMain
    {
        // GeneralPage changes this enum immediately. A cached localized label
        // is not a reliable signal when the user overrides QII's UI language.
        private static int _lastNativeLang = -1;

        private static bool CheckNativeLanguage()
        {
#if QII_UNITY_6000_6
            var localization = MGSC.Singleton<MGSC.Localization>.Instance;
            if (localization == null) return false;
            int current = (int)localization.CurrentLang;
            if (_lastNativeLang == current) return false;
            _lastNativeLang = current;
            GameText.Reset();
            return true;
#else
            return false;
#endif
        }

        private static void RefreshOpenBrowserLanguage()
        {
            if (!CheckNativeLanguage()) return;
            EnsureBrowserSearchIndexWarmup();
            if (BrowserNavigation.Tab == (int)BrowserTabId.Trade && !string.IsNullOrEmpty(_inspectorItemId))
                StartMarketScan(_inspectorItemId, true);
            RenderBrowser(_inspectorItemId);
            if (_browserCatalogOpen) RefreshBrowserCatalog();
            if (_browserSearchInput != null && _browserSearchInput.isFocused)
                RefreshBrowserSearchSuggestions(_browserSearchInput.text);
        }
    }
}
