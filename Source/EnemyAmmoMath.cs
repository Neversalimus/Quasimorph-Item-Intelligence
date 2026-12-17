namespace ItemIntelligence
{
    // Pure, independently testable. Random.Range takes an exclusive upper bound.
    internal static class EnemyAmmoMath
    {
        internal static int Rate(long sum, int count)
        {
            if (count < 0 || sum < 0 || sum > int.MaxValue) return -1;
            if (count == 0) return 1;
            double factor = System.Math.Ceiling((float)sum / count);
            return factor >= int.MaxValue ? -1 : (int)factor;
        }

        internal static bool TryRange(int min, int max, int rate, out int low, out int high, out double positive)
        {
            low = high = 0;
            positive = 0.0;
            if (min < 0 || max < min || rate < 0 || (long)max * rate >= int.MaxValue) return false;
            low = min * rate;
            high = max * rate;
            positive = low > 0 ? 1.0 : high / (high + 1.0);
            return true;
        }

        // Repeated granted items are separate potential weapon slots. Additional
        // choices are mutually exclusive inside a roll, then independent by roll.
        internal static double Union(double prior, double next, int copies)
        {
            return copies == 0 ? prior + next :
                1.0 - (1.0 - prior) * System.Math.Pow(1.0 - next, copies);
        }
    }
}
