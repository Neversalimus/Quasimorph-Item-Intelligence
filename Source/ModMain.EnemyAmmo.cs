using System;
using System.Collections.Generic;
using MGSC;

namespace ItemIntelligence
{
    public static partial class ModMain
    {
        // Only a weapon actually requiring ammo can contribute its default stack.
        // Never call SpawnAdditionalAmmo, RandomValue or the inventory factory here.
        private static int ReadNpcAmmoRate(string itemId, out string ammoId)
        {
            ammoId = string.Empty;
            try
            {
                WeaponRecord weapon = GetBaseWeaponRecord(itemId);
                if (weapon == null || string.IsNullOrEmpty(weapon.RequiredAmmo) ||
                    string.IsNullOrEmpty(weapon.DefaultAmmoId) ||
                    !KnownItemIds.Contains(weapon.DefaultAmmoId)) return -1;
                ammoId = weapon.DefaultAmmoId;
                if (Data.Items.GetSimpleRecord<AmmoRecord>(ammoId, true) == null)
                {
                    ammoId = string.Empty;
                    return -1;
                }
                if (!string.Equals(_compatAssemblySha256, Game11.Sha, StringComparison.OrdinalIgnoreCase))
                    return IsCurrentSourceFamilyAssembly() ? 1 : -1;
#if QII_UNITY_6000_6
                if (!Game11.Allows(_compatAssemblySha256, Game11.Feature.NpcAmmo) ||
                    weapon.Firemodes == null) return -1;
                long sum = 0;
                int count = 0;
                foreach (string id in weapon.Firemodes)
                {
                    FireModeRecord mode = Data.Firemodes.GetRecord(id, true);
                    if (mode == null) continue;
                    if (mode.AmmoPerShot < 0) return -1;
                    sum += mode.AmmoPerShot;
                    count++;
                }
                return EnemyAmmoMath.Rate(sum, count);
#else
                return -1;
#endif
            }
            catch (Exception ex)
            {
                LogRuntimeBoundaryWarningOnce("npc.ammo.rate", "Unreadable NPC ammunition record.", ex);
                return -1;
            }
        }

        private enum EnemyWeaponSlots { Unknown, Disabled, Mixed, Enabled }
        private static EnemyWeaponSlots _lootEnemyWeaponSlots;

        private static void ReadEnemyAmmoRange(MobClassRecord mob, out int min, out int max)
        {
            min = max = -1;
            _lootEnemyWeaponSlots = EnemyWeaponSlots.Unknown;
            if (mob == null) return;
            try
            {
                min = mob.AdditAmmo.Min;
                max = mob.AdditAmmo.Max;
#if QII_UNITY_6000_6
                if (!Game11.Allows(_compatAssemblySha256, Game11.Feature.NpcAmmo)) return;
                if (mob.BodyTypes == null || mob.BodyTypes.Count == 0) return;
                int enabled = 0;
                foreach (string id in mob.BodyTypes)
                {
                    BodyTypeRecord body = Data.BodyTypes.GetRecord(id, true);
                    if (body == null) return;
                    if (body.HasInventoryWeaponSlots) enabled++;
                }
                _lootEnemyWeaponSlots = enabled == 0 ? EnemyWeaponSlots.Disabled :
                    enabled == mob.BodyTypes.Count ? EnemyWeaponSlots.Enabled : EnemyWeaponSlots.Mixed;
#else
                if (IsCurrentSourceFamilyAssembly()) _lootEnemyWeaponSlots = EnemyWeaponSlots.Enabled;
#endif
            }
            catch (Exception ex)
            {
                LogRuntimeBoundaryWarningOnce("npc.ammo.range", "Unreadable NPC ammunition range.", ex);
            }
        }

        private sealed class NpcAmmoPool
        {
            private sealed class Entry
            {
                internal int Low = int.MaxValue;
                internal int High;
                internal double Probability;
                internal bool Unknown;
                internal readonly EnemyChanceAccumulator Chance = new EnemyChanceAccumulator();
            }
            private readonly int _min;
            private readonly int _max;
            private Dictionary<string, Entry> _rows;

            internal NpcAmmoPool(int min, int max) { _min = min; _max = max; }

            internal void Add(LootItemMeta meta, double weight, int grantedCopies)
            {
                if (meta == null || string.IsNullOrEmpty(meta.DefaultAmmoId) || weight <= 0 ||
                    _lootEnemyWeaponSlots == EnemyWeaponSlots.Disabled || (_min == 0 && _max == 0)) return;
                int low, high;
                double positive;
                bool known = EnemyAmmoMath.TryRange(_min, _max, meta.AmmoRate, out low, out high, out positive)
                    && _lootEnemyWeaponSlots != EnemyWeaponSlots.Unknown;
                if (known && positive <= 0) return;
                if (_rows == null) _rows = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
                Entry entry;
                if (!_rows.TryGetValue(meta.DefaultAmmoId, out entry))
                    _rows.Add(meta.DefaultAmmoId, entry = new Entry());
                if (!known) { entry.Unknown = true; return; }
                entry.Low = Math.Min(entry.Low, low);
                if (grantedCopies > 0)
                {
                    long upper = entry.High + (long)high * grantedCopies;
                    if (upper > int.MaxValue) entry.Unknown = true;
                    else entry.High = (int)upper;
                }
                else entry.High = Math.Max(entry.High, high);
                entry.Probability = EnemyAmmoMath.Union(entry.Probability, weight * positive, grantedCopies);
            }

            internal void EndContext(int index, int tech, int minRolls, int maxRolls)
            {
                if (_rows == null) return;
                foreach (Entry entry in _rows.Values)
                {
                    if (entry.Probability <= 0) continue;
                    double p = ProbabilityAtLeastOnceUniformCount(entry.Probability, minRolls, maxRolls);
                    if (p > 0.0) entry.Chance.Update((float)(p * 100.0), index, tech);
                    entry.Probability = 0;
                }
            }

            internal void Emit(string mob, string kind, int contexts, bool conditional, int maxRolls = 1)
            {
                if (_rows == null) return;
                conditional |= _lootEnemyWeaponSlots == EnemyWeaponSlots.Mixed;
                foreach (KeyValuePair<string, Entry> pair in _rows)
                {
                    Entry entry = pair.Value;
                    EnemyChanceAccumulator acc = entry.Chance;
                    long upper = (long)entry.High * maxRolls;
                    if (entry.Unknown || upper > int.MaxValue)
                    {
                        AddLootEnemySource(pair.Key, new LootEnemySource(mob, float.NaN, float.NaN,
                            kind, "unknown", -1, -1, 0));
                        continue;
                    }
                    if (acc.MaxPercent <= 0) continue;
                    float lower = conditional || acc.SeenContextCount < contexts ? 0f : acc.MinPercent;
                    AddLootEnemySource(pair.Key, new LootEnemySource(mob, lower, acc.MaxPercent, kind,
                        conditional ? "slot-dependent" : string.Empty, conditional ? 0 : entry.Low,
                        (int)upper, acc.MinRawTech == int.MaxValue ? 0 : acc.MinRawTech));
                }
            }
        }
    }
}
