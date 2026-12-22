using System;
using System.Globalization;
using MGSC;
using UnityEngine;

namespace ItemIntelligence
{
    public static partial class ModMain
    {
        // Roll count is stable. The amount in each stack depends on the current save.
        private static string FormatDisassemblyYield(string sourceId, string outputId, int rolls,
            float chancePercent, bool possible)
        {
            if (string.IsNullOrEmpty(sourceId) ||
                !string.Equals(sourceId, _disassemblyDeathGiftItemId, StringComparison.Ordinal))
                return FormatDisassemblyRolls(rolls, chancePercent, possible);

            AmmoRecord ammo;
            try
            {
                if (Data.Items == null) return Ui("ui.state_unknown");
                ammo = Data.Items.GetSimpleRecord<AmmoRecord>(outputId, true);
            }
            catch { return Ui("ui.state_unknown"); }
            if (ammo == null) return "x" + rolls.ToString(CultureInfo.InvariantCulture);

            string stack = Ui("ui.full_stack");
            if (rolls > 1) stack += " x" + rolls.ToString(CultureInfo.InvariantCulture);
            if (!Game11.Allows(_compatAssemblySha256, Game11.Feature.GiftStack)) return stack;
            try
            {
                Difficulty difficulty = ResolveStateModule(typeof(Difficulty)) as Difficulty;
                if (difficulty == null || difficulty.Preset == null) return stack;
                ItemFactory factory = SingletonMonoBehaviour<ItemFactory>.Instance;
                if (factory == null) return stack;
                int size = factory.GetMaxStackSize(ammo);
                if (size <= 0 || (long)size * rolls > short.MaxValue) return stack;
                return stack + " (" + (size * rolls).ToString(GetUiNumberCulture()) + ")";
            }
            catch { return stack; }
        }

        private static string FormatDisassemblyRolls(int rolls, float chancePercent, bool possible)
        {
            rolls = Math.Max(1, rolls);
            if (chancePercent < 0f && possible && _disassemblyRollChancePercent >= 0f)
                chancePercent = _disassemblyRollChancePercent;

            if (chancePercent >= 99.999f)
                return "x" + rolls.ToString(CultureInfo.InvariantCulture) + "  /  100%" + Ui("ui.roll");

            if (chancePercent >= 0f)
            {
                string chance = FormatPercentValue(chancePercent);
                if (rolls <= 1)
                    return "x1  |  " + chance + Ui("ui.roll");

                return "0-" + rolls.ToString(CultureInfo.InvariantCulture) + "  /  " + chance + Ui("ui.roll");
            }

            // Unknown means unknown: never show a bare chance label without a number.
            return "0-" + rolls.ToString(CultureInfo.InvariantCulture) + "  /  ?";
        }
    }
}
