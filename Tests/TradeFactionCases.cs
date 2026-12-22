// Game names are independent of QII's UI language. For the integration run,
// supply the game's exported language columns and Localization.cs. Only the
// two read-only getters and the enum are extracted, with no engine startup.
namespace MGSC
{
    public class Singleton<T> where T:new() { public static T Instance { get; } = new T(); }

    public class Localization
    {
        // LOCALIZATION READERS
        public Lang CurrentLang { get; set; }
        public Dictionary<Lang,Dictionary<string,string>> db = new();
        Dictionary<string,string> currentDict => db[CurrentLang];
        readonly List<string> _warningExclusionTags = new();
        static class Debug {
            public static void LogWarning(string msg) => throw new Exception(msg);
        }
    }
}

namespace ItemIntelligence
{
    public static partial class ModMain
    {
        static readonly string[] gameLanguages =
            {"en","ru","de","fr","es","pl","tr","pt-BR","ko","ja","zh-Hans"};
        static readonly string[] belt =
            {"Unchained Belt","Пираты","Piraten","Ceinture Déchaînée","Piratas",
             "Nieskrępowany Pas","Zincirsiz Kemer","Piratas","언체인드 벨트","アンチェインドベルト","不羁星环"};
        static readonly Localization game = Singleton<Localization>.Instance;
        static int fallbackReads;
        static object ResolveFactionById(string id) { fallbackReads++; return null; }
        static object FindDataFactionRecord(string id)=>null;
        static string GetStringMember(object value,string key)=>null;
        static string FirstNonEmpty(params string[] values)=>values.FirstOrDefault(s=>!string.IsNullOrEmpty(s));
        static string LocalizeGenericId(string id)=>id;
        static string NormalizeGameText(string s)=>s;
        // The old implementation is run as a negative control by the QA script.
        static bool IsRussian()=>game.CurrentLang==Localization.Lang.Russian;
        static bool ContainsCyrillic(string s)=>s.Any(c=>c>='\u0400'&&c<='\u04ff');
        static string InvokeLocalizationRaw(string key)=>Localization.HasKey(key)?Localization.Get(key,game.CurrentLang):"";

        static void CheckFactionNames(string path,string table)
        {
            const string key="faction.UnchainedBelt.name";
            string[][] raw=string.IsNullOrEmpty(table)
                ? new[]{new[]{key}.Concat(belt).ToArray(),new[]{"faction.SBN.name"}.Concat(Enumerable.Repeat("SBN",11)).ToArray()}
                : File.ReadLines(table).Where(z=>z.StartsWith("faction.",StringComparison.Ordinal))
                    .Select(z=>z.Split('\t')).Where(z=>z[0].EndsWith(".name",StringComparison.Ordinal)).ToArray();
            Check(raw.Length>1 && raw.All(r=>r.Length>=12),"faction export columns");
            if(!string.IsNullOrEmpty(table)) Check(raw.Length==33,"1.1 faction key count");
            foreach(var lang in Enum.GetValues<Localization.Lang>()) {
                var db=game.db[lang]=new(StringComparer.Ordinal);
                foreach(var r in raw) db.TryAdd(r[0],r[1+(int)lang]);
                db.Add("faction.ModCorp.name","ACME II");
            }
            var failures=new List<string>();
            for(int i=0;i<gameLanguages.Length;i++) {
                game.CurrentLang=(Localization.Lang)i;
                string expected=raw.Single(r=>r[0]==key)[i+1];
                Check(expected==belt[i],"vanilla language order "+gameLanguages[i]);
                foreach(var r in raw) {
                    string id=r[0].Substring(8,r[0].Length-13);
                    // The oracle is the original column, never a call to the resolver.
                    string actual=ResolveFactionDisplayName(id);
                    bool correct=r[i+1].Length>0 && actual==r[i+1];
                    if(r[0]==key) Console.WriteLine(gameLanguages[i]+" | "+r[i+1]+" | "+actual+" | "+(correct?"PASS":"FAIL"));
                    if(!correct) failures.Add(gameLanguages[i]+" "+r[0]);
                    checks++;
                }
                if(ResolveFactionDisplayName("ModCorp")!="ACME II") failures.Add(gameLanguages[i]+" mod key");
            }
            Check(failures.Count==0,"mismatched faction names: "+failures.Count+" "+string.Join(", ",failures.Take(3)));
            Check(fallbackReads==0,"exact faction names must not fall through, including acronyms");
            Check(ResolveFactionDisplayName("NoSuchOwner")=="Nosuchowner" && fallbackReads==1,"absent key");
            Check(ResolveFactionDisplayName("")=="" && ResolveFactionDisplayName(null)=="","no owner");
            game.CurrentLang=Localization.Lang.Russian;
            Console.WriteLine("Faction names PASS: "+raw.Length+" keys x 11 languages, plus mod and missing-key controls.");
        }

        static void CheckTradeOwnerText(string folder)
        {
            // Keep QII in English while the game changes and reverse the mismatch.
            UsePreviousTradeLayout=false; exact=true; ShowSources=true;
            BrowserNavigation.ScrollOffset=0;
            foreach(int i in Enumerable.Range(0,11).Concat(new[]{1,8,10,0})) {
                game.CurrentLang=(Localization.Lang)i;
                var uiFile=Path.Combine(folder,i==0?"ko.lang":"en.lang");
                labels=File.ReadAllLines(uiFile).Where(x=>x.StartsWith("ui.")&&x.Contains('\t'))
                    .Select(x=>x.Split('\t',2)).ToDictionary(x=>x[0],x=>x[1]);
                foreach(bool selling in new[]{true,false}) {
                    ShowSources=!selling; ShowTradeInformation=selling;
                    RenderBrowser("ammo");
                    int start=BrowserLines.FindIndex(x=>TradeRows.ContainsKey(x));
                    BrowserNavigation.ScrollOffset=start;
                    for(int slot=0;slot<=1;slot++) {
                        var binding=new TradeRowFocus{Slot=slot};
                        binding.OnPointerEnter(new());
                        string direction=labels[selling?"ui.trade_sell_blocked":"ui.trade_buy_blocked"];
                        string expected=MarketEntries[slot].Label+"  ·  "+belt[i]+"  ·  "+direction+"\n";
                        Check(_tradeDetail.text.StartsWith(expected,StringComparison.Ordinal),
                            "trade owner / "+gameLanguages[i]+" / "+slot+" / "+selling);
                        binding.OnPointerExit(new());
                    }
                }
            }
            ShowSources=ShowTradeInformation=true;
            BrowserNavigation.ScrollOffset=0;
            game.CurrentLang=Localization.Lang.Russian;
            Console.WriteLine("Trade detail PASS: 60 checks, both stations and directions, mixed UI and game languages.");
        }
    }
}
