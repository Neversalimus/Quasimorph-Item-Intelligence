using System;
using System.Collections.Generic;
using MGSC;

namespace ItemIntelligence
{
    public static partial class ModMain
    {
        // A repeated ID is another issue of the item. Never interpret dictionary
        // values, equipment slot weights or contents of an ammo pack as grants.
        private static Dictionary<string, int> CountGrantedItems(IEnumerable<string> entries)
        {
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            if (entries == null) return counts;
            foreach (string id in entries)
            {
                if (string.IsNullOrEmpty(id) || !KnownItemIds.Contains(id)) continue;
                int count;
                counts.TryGetValue(id, out count);
                counts[id] = count + 1;
            }
            return counts;
        }

        private static void IndexGrantedItems(string mobId, Dictionary<string, int> counts, int tech)
        {
            foreach (KeyValuePair<string, int> pair in counts)
            {
                // A custom grant can exist only in the catalog. A missing game
                // record must not abort the rest of the mob index.
                bool pack = false;
                try { pack = Data.Items != null && Data.Items.GetSimpleRecord<AmmoRecord>(pair.Key, true) != null; }
                catch { /* count of issued objects remains known */ }
                AddLootEnemySource(pair.Key, new LootEnemySource(
                    mobId, 100f, 100f, "Granted", pack ? "ammo-pack" : string.Empty,
                    pair.Value, pair.Value, tech));
            }
        }

        private static string EnemySourceLabel(LootEnemySource source, bool ru)
        {
            if (source.Kind == "Granted" && source.Detail == "ammo-pack") return Ui("ui.grant_packs");
            return GetEnemyLootKindLabel(source.Kind, ru);
        }
    }
}
