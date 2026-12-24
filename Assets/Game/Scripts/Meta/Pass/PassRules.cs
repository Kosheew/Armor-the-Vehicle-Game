using System;

namespace ArmorRush.Meta
{
    /// <summary>The math of the season pass: tiers are counted from 1, bit i of a mask is tier i + 1.</summary>
    public static class PassRules
    {
        public static int Tier(int points, int perTier, int tierCount) => Math.Min(tierCount, points / perTier);

        public static bool IsClaimed(int mask, int tier) => (mask & (1 << (tier - 1))) != 0;

        public static int WithClaimed(int mask, int tier) => mask | (1 << (tier - 1));

        /// <summary>Everything reached and not taken on one track: what a finished season still owes.</summary>
        public static Reward Unclaimed(Reward[] track, int mask, int tier)
        {
            var total = new Reward();
            for (int i = 1; i <= tier; i++)
            {
                if (!IsClaimed(mask, i)) total += track[i - 1];
            }

            return total;
        }
    }
}
