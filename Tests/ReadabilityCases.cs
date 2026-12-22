// Platform fixtures. Real configuration, row stamps and text wrapping are extracted
// from production. Synthetic glyph advances test wrapping, not a game's font atlas.
namespace UnityEngine
{
    public enum KeyCode { F2 }
    public static class Application { public static string persistentDataPath; }
    public static class Debug
    { public static void Log(object value) {} public static void LogWarning(object value) {} public static void LogError(object value) {} }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float red, float green, float blue, float alpha) { r = red; g = green; b = blue; a = alpha; }
        public static bool operator ==(Color x, Color y) { return x.Equals(y); }
        public static bool operator !=(Color x, Color y) { return !x.Equals(y); }
        public override bool Equals(object obj) { return obj is Color && r == ((Color)obj).r && g == ((Color)obj).g && b == ((Color)obj).b && a == ((Color)obj).a; }
        public override int GetHashCode() { return r.GetHashCode() ^ g.GetHashCode() ^ b.GetHashCode() ^ a.GetHashCode(); }
    }
    public class RectTransform { public Vector2 anchoredPosition, sizeDelta; }
    public struct Vector2 { public float x, y; public Vector2(float a, float b) { x = a; y = b; } }
    public class GameObject { public bool activeSelf; public void SetActive(bool value) { activeSelf = value; } }
}
namespace UnityEngine.UI
{
    public class Graphic { public Color color; public bool raycastTarget; }
    public class Selectable { public bool interactable; }
    public class Button : Selectable {}
}
namespace TMPro
{
    public enum FontStyles { Normal, Bold, Italic }
    public class TMP_Text : Graphic
    {
        public float fontSize, fontSizeMax, fontSizeMin;
        public string text = "";
        public GameObject gameObject = new GameObject { activeSelf=true };
        public RectTransform rectTransform = new RectTransform { sizeDelta=new Vector2(194,37) };
        public bool enableWordWrapping, enableAutoSizing, ThrowOnMeasure;
        public FontStyles fontStyle;
        public Vector2 GetPreferredValues(string text, float width, float height)
        {
            if (ThrowOnMeasure) throw new InvalidOperationException("Metric fixture failure");
            float units = 0f;
            TextElementEnumerator elements = StringInfo.GetTextElementEnumerator(text);
            while (elements.MoveNext()) units += elements.GetTextElement()[0] >= 0x3000 ? 1f : 0.55f;
            float run=units * fontSize * (fontStyle == FontStyles.Bold ? 1.2f : 1f);
            float lines=enableWordWrapping ? Math.Max(text.Split('\n').Length,(float)Math.Ceiling(run/width)) : 1f;
            return new Vector2(enableWordWrapping ? Math.Min(width,run):run, fontSize * 1.4f * lines);
        }
    }
}
namespace ItemIntelligence
{
    public static partial class ModMain
    {
        private struct BrowserRowRenderContext
        {
            public BrowserLine Line;
            public TMP_Text Left, Right, FactionReward, FactionUnlock, FactionCurrent, FactionState;
            public RectTransform LeftRt, RightRt;
        }
        private static void SetBrowserRectPositionIfChanged(RectTransform r,float x,float y) {r.anchoredPosition=new Vector2(x,y);}
        private static void SetBrowserRectSizeIfChanged(RectTransform r,float x,float y) {r.sizeDelta=new Vector2(x,y);}
        private const string Version = "fixture";
        private const float BrowserFullNoteWidth = 698f;
        private static BrowserViewportGeometry _browserViewport;
        private static bool BrowserExpanded;
        private static int BrowserWindowZoom = 100, BrowserExpandedZoom = 150, readabilityChecks, renderRequests;
        private static bool BrowserInterfaceIconLayoutEnabled { get { return ShowInterfaceIcons; } }
        private static void CheckReadability(bool value, string reason)
        { readabilityChecks++; if (!value) throw new Exception("Readability: " + reason); }
        private static string Ui(string key) { return key; }
        private static string NormalizeModUiText(string value) { return value; }
        private static int GetLanguageAwareWrapFallback(int ru, int en) { return Math.Min(ru, en); }
        private static void SetShowInspectorHint(bool value) { ShowInspectorHint = value; }
        private static void SetInspectorKey(string value, string origin) { InspectorKeyName = value; }
        private static void SetUiLanguagePreference(string value, string origin) { UiLanguagePreference = value; }
        private static void CloseInspector() { _inspectorOpen = false; }
        private static void HideHoverHint() {}
        private static void RefreshBrowserInterfaceIconSetting() {}
        private static void RenderBrowser(string itemId) { renderRequests++; }
        private static object GetMember(object value, string name)
        {
            var property = value.GetType().GetProperty(name);
            return property == null ? null : property.GetValue(value, null);
        }
        private sealed class WrappedBool { public bool Value { get; set; } }

        private static void RunRecipeLayoutCases(string localization)
        {
            string[] ranks={"Scholar 3","Высшее образование 3","Gelehrter 3","Scholar 3",
                "学者 3","Erudito 3","Scholar 3","Scholar 3","学者 3","학자 3","Scholar 3"};
            int n=0;
            foreach(string lang in new[]{"en","ru","de","pl","zh-Hans","es","pt-BR","fr","ja","ko","tr"})
            {
                var values=new Dictionary<string,string>();
                foreach(string line in File.ReadAllLines(Path.Combine(localization,lang+".lang")))
                {
                    int tab=line.IndexOf('\t');
                    if(tab>0) values[line.Substring(0,tab)]=line.Substring(tab+1);
                }
                // perk.scholar.name, from the 1.1 localization export, plus the required rank.
                string rank=ranks[n++];
                foreach(int width in new[]{800,1280,1920,3440})
                foreach(bool wide in new[]{false,true})
                foreach(bool glyphs in new[]{false,true})
                {
                    int height=width==800?600:width==1280?800:width==1920?1080:1440;
                    _browserViewport=CalculateBrowserViewport(width,height,wide,150,false);
                    ShowInterfaceIcons=glyphs;
                    foreach(string key in new[]{"ui.recipe_needs","ui.recipe_source","ui.recipe_stations",
                        "ui.recipe_source_loading","ui.recipe_duration",
                        "ui.recipe_not_learned","ui.trade_proxy","ui.recipe_queue_full","ui.grant_packs"})
                    {
                        bool chip=key=="ui.recipe_source";
                        string value=key=="ui.recipe_needs"?rank:values[key];
                        TMP_Text left=new TMP_Text {fontSize=18f,fontStyle=FontStyles.Bold,
                            text=chip?new string('W',42):values[key=="ui.recipe_source_loading"?"ui.recipe_source":"ui.recipe_needs"]};
                        TMP_Text right=new TMP_Text {fontSize=16f,text=value};
                        var context=new BrowserRowRenderContext { Left=left, Right=right, LeftRt=left.rectTransform,
                            RightRt=right.rectTransform,Line=chip?BrowserLine.RecipeChipSource("low_chip",value,"stationary_turret"):
                                BrowserLine.Normal(left.text,value) };
                        float x=BrowserColumnCoordinate(chip?36f:10f,_browserViewport.Width);
                        context.LeftRt.anchoredPosition=new Vector2(x,0);
                        FitBrowserRowText(ref context);
                        CheckReadability(context.LeftRt.anchoredPosition.x==x &&
                            x+context.LeftRt.sizeDelta.x+9f<=context.RightRt.anchoredPosition.x,"hit area "+lang);
                        CheckReadability(context.RightRt.anchoredPosition.x+context.RightRt.sizeDelta.x<=
                            BrowserColumnCoordinate(chip&&glyphs?660f:688f,_browserViewport.Width)+.01f,"action gutter "+lang);
                        CheckReadability(right.text==value && context.RightRt.sizeDelta.y==37f,"full value "+lang);
                        if(key=="ui.recipe_needs")
                            CheckReadability(!right.enableWordWrapping && context.RightRt.sizeDelta.x>=
                                right.GetPreferredValues(rank,4096f,4096f).x,"unabridged rank "+lang);
                        if(chip) CheckReadability(context.Line.Action.Payload=="low_chip" &&
                            context.Line.ChipUnlockId=="stationary_turret","source chip binding");
                    }
                    foreach(string title in new[]{"ui.station_production_used_to_produce","ui.station_production_produced_from"})
                    {
                        string caption=values[title]+"  /  101";
                        var label=new TMP_Text {fontSize=17f,fontStyle=FontStyles.Bold,text=caption};
                        label.rectTransform.sizeDelta=new Vector2(
                            BrowserColumnCoordinate(BrowserFullNoteWidth,_browserViewport.Width),37f);
                        var row=new BrowserRowRenderContext {Line=BrowserLine.FullSection(caption),
                            Left=label,LeftRt=label.rectTransform};
                        FitBrowserRowText(ref row);
                        CheckReadability(row.Line.RowKind==BrowserRowKind.FullSection && label.text==caption &&
                            BrowserRunWidth(label)<=label.rectTransform.sizeDelta.x,"full station heading "+lang);
                    }
                    var table=new TMP_Text {fontSize=14.5f,text="IbsaPrison\n"+values["ui.mission_defend"]};
                    FitBrowserCell(table,BrowserRunWidth(table));
                    CheckReadability(table.enableWordWrapping && table.enableAutoSizing,"two-line table cell "+lang);
                    table.text="x2";
                    FitBrowserCell(table,BrowserRunWidth(table));
                    CheckReadability(!table.enableWordWrapping && !table.enableAutoSizing,"pooled text reset");
                }
            }
        }

        public static int RunReadabilityCases(string fixture, string localization)
        {
            RunRowReuseCases();
            Application.persistentDataPath = Path.Combine(fixture, "game");
            Directory.CreateDirectory(ConfigDirectory);
            File.WriteAllText(ConfigPath, "[Inspector]\nBrowserWindowZoom=125\nBrowserExpanded=true\n");
            EnsureConfigLoaded();
            CheckReadability(!EnhancedReadability && !VerboseLogging && BrowserWindowZoom == 125 && BrowserExpanded,
                "legacy config defaults to standard/normal logging without resetting viewport");
            ApplyConfigValue("enhancedreadability", true);
            ApplyConfigValue("verboselogging", true);
            CheckReadability(SaveConfig(), "save enhanced profile and verbose logging");
            EnhancedReadability = false; VerboseLogging = false; _configLoaded = false; EnsureConfigLoaded();
            CheckReadability(EnhancedReadability && VerboseLogging && BrowserWindowZoom == 125,
                "restart restores profile, verbose logging and zoom");
            File.WriteAllText(ConfigPath, "EnhancedReadability=invalid\n");
            _configLoaded = false; EnsureConfigLoaded();
            CheckReadability(EnhancedReadability, "invalid value does not silently disable preference");
            string feedback;
            _inspectorOpen = true; _inspectorItemId = "powder";
            CheckReadability(OnMcmConfigSaved(new Dictionary<string, object> {
                { "EnhancedReadability", new WrappedBool { Value = false } },
                { "VerboseLogging", new WrappedBool { Value = false } } }, out feedback), "MCM wrapper accepted");
            CheckReadability(!EnhancedReadability && !VerboseLogging && renderRequests == 1,
                "MCM refreshes existing page and applies normal logging");
            EnhancedReadability = true; _configLoaded = false; EnsureConfigLoaded();
            CheckReadability(!EnhancedReadability, "MCM persists standard on restart");
            OnMcmConfigSaved(new Dictionary<string, object> {
                { "EnhancedReadability", "true" }, { "VerboseLogging", "true" } }, out feedback);
            OnMcmConfigSaved(new Dictionary<string, object>(), out feedback);
            CheckReadability(EnhancedReadability && VerboseLogging && BrowserWindowZoom == 125 && BrowserExpanded,
                "missing MCM key preserves profile, logging mode and independent zoom");

            _browserHelpText = new TMP_Text();
            EnhancedReadability = false; ApplyBrowserHelpReadability();
            float standardHelp = _browserHelpText.fontSize;
            Color standardColor = _browserHelpText.color;
            float standardTab = GetBrowserInterfaceTabFontSize();
            EnhancedReadability = true; ApplyBrowserHelpReadability();
            CheckReadability(_browserHelpText.fontSize > standardHelp && _browserHelpText.color.g > standardColor.g,
                "existing footer responds to enhanced profile");
            CheckReadability(GetBrowserInterfaceTabFontSize() > standardTab && GetBrowserInterfaceTabFontSize() > BrowserHelpFontSize,
                "tab retains priority over supporting footer");
            EnhancedReadability = false; ApplyBrowserHelpReadability();
            CheckReadability(_browserHelpText.fontSize == standardHelp && _browserHelpText.color == standardColor,
                "standard footer restored on same object");

            BrowserRowRoots[0] = new GameObject(); BrowserRowRight[0] = new TMP_Text();
            TMP_Text measure = BrowserRowLeft[0] = new TMP_Text {
                fontSize = 18f, fontStyle = FontStyles.Bold, enableAutoSizing = true, enableWordWrapping = true };
            BrowserLine note = BrowserLine.FullNote("Note");
            CaptureBrowserRowRenderStamp(0, note, "en");
            CheckReadability(CanReuseBrowserRowRender(0, note, "en"), "unchanged row is reused");
            EnhancedReadability = true;
            CheckReadability(!CanReuseBrowserRowRender(0, note, "en"), "profile change rejects stale row style");
            CaptureBrowserRowRenderStamp(0, note, "en"); EnhancedReadability = false;
            CheckReadability(!CanReuseBrowserRowRender(0, note, "en"), "return to standard rejects enhanced cache");

            _browserViewport = CalculateBrowserViewport(1366, 768, false, 150, false);
            string word = new string('m', 90);
            List<string> standard = WrapBrowserFullWidthText(word, 100);
            EnhancedReadability = true;
            List<string> enhanced = WrapBrowserFullWidthText(word, 100);
            CheckReadability(standard.Count == 1 && enhanced.Count > standard.Count && string.Concat(enhanced) == word,
                "long words wrap at larger size without losing characters");
            CheckReadability(measure.fontSize == 18f && measure.fontStyle == FontStyles.Bold &&
                measure.enableAutoSizing && measure.enableWordWrapping, "measurement restores pooled text state");
            measure.ThrowOnMeasure = true;
            try { WrapBrowserFullWidthText("text", 100); } catch (InvalidOperationException) {}
            CheckReadability(measure.fontSize == 18f && measure.fontStyle == FontStyles.Bold &&
                measure.enableAutoSizing && measure.enableWordWrapping, "measurement failure also restores pooled state");
            measure.ThrowOnMeasure = false;

            string cjk = "成功截肢后的基础概率，不计入Magnum升级。汉😀字e\u0301汉字。";
            CheckReadability(string.Concat(WrapBrowserFullWidthText(cjk + cjk + cjk, 100)) == cjk + cjk + cjk,
                "CJK text elements preserved");
            string koreanNote = "함선 연구를 모두 마친 뒤에도 이 재료가 필요할 수 있습니다. 필요한 수량은 선택한 강화에 따라 달라지며 남은 연구의 총 필요량에는 포함되지 않습니다.";
            List<string> koreanRows = WrapBrowserFullWidthText(koreanNote, 100);
            CheckReadability(koreanRows.Count > 1 && string.Join(" ", koreanRows) == koreanNote,
                "Korean wraps at word boundaries and preserves word spacing");
            string unspacedKorean = new string('한', 120);
            CheckReadability(string.Concat(WrapBrowserFullWidthText(unspacedKorean, 100)) == unspacedKorean,
                "long unspaced Korean still wraps without text loss");
            BrowserLines.Clear();
            BrowserLine section = BrowserLine.FullSection("Section");
            BrowserLine action = BrowserLine.ItemAction("powder", "Open");
            BrowserLines.Add(section); BrowserLines.Add(BrowserLine.FullNote(word)); BrowserLines.Add(action);
            WrapBrowserNoteRows();
            CheckReadability(object.ReferenceEquals(BrowserLines[0], section) &&
                object.ReferenceEquals(BrowserLines[BrowserLines.Count - 1], action), "wrapping preserves surrounding rows and actions");
            int wrappedCount = BrowserLines.Count; WrapBrowserNoteRows();
            CheckReadability(BrowserLines.Count == wrappedCount, "normalizing prewrapped notes is idempotent");
            BrowserRowLeft[0] = null;
            List<string> fallbackRows = WrapBrowserFullWidthText(word, 100);
            CheckReadability(fallbackRows.Count > 1 && string.Concat(fallbackRows) == word,
                "no-font fallback preserves long text at the selected profile");
            BrowserRowLeft[0] = measure;

            // All shipped long notes, both profiles and both viewport modes. These
            // assertions concern the wrapping algorithm under declared metrics.
            foreach (string language in new string[] { "en", "ru", "de", "pl", "zh-Hans", "es", "pt-BR", "fr", "ja", "ko", "tr" })
            foreach (string entry in File.ReadAllLines(Path.Combine(localization, language + ".lang")))
            {
                int separator = entry.IndexOf('\t');
                if (separator < 0 || !entry.Substring(0, separator).Contains("note")) continue;
                string value = entry.Substring(separator + 1);
                if (entry.StartsWith("ui.trade_repricing_note\t") || entry.StartsWith("ui.trade_previous_note\t"))
                {
                    BrowserLines.Clear();
                    AddTradePriceNote(value);
                    var parts = new List<string>();
                    foreach (var row in BrowserLines)
                    {
                        CheckReadability(row.RowKind == BrowserRowKind.FullNote && row.Left.Length <= 90,
                            "short trade paragraphs: " + language);
                        parts.Add(row.Left);
                    }
                    CheckReadability(string.Join(" ", parts.ToArray()) == value, "trade meaning retained: " + language);
                }
                for (int mode = 0; mode < 2; mode++)
                for (int profile = 0; profile < 2; profile++)
                {
                    EnhancedReadability = profile != 0;
                    _browserViewport = CalculateBrowserViewport(mode == 0 ? 1366 : 1920, mode == 0 ? 768 : 1080, mode != 0, 150, false);
                    List<string> rows = WrapBrowserFullWidthText(value, 100);
                    CheckReadability(string.Concat(rows).Replace(" ", "") == value.Replace(" ", ""), "all note content retained: " + language);
                    float limit = BrowserColumnCoordinate(BrowserFullNoteWidth, _browserViewport.Width) - 4f;
                    measure.fontSize = BrowserNoteFontSize; measure.fontStyle = FontStyles.Normal;
                    foreach (string row in rows)
                        CheckReadability(measure.GetPreferredValues(row, 4096f, 0f).x <= limit, "note fits declared width: " + language);
                }
            }
            RunRecipeLayoutCases(localization);
            return readabilityChecks;
        }
    }
}
