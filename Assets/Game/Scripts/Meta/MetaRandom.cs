using System;
using System.Collections.Generic;

namespace ArmorRush.Meta
{
    /// <summary>The dice of chests and the wheel; tests replace it.</summary>
    public class MetaRandom
    {
        private readonly Random _random = new Random();

        /// <summary>A whole number from 0 to <paramref name="max"/> - 1.</summary>
        public virtual int Next(int max) => _random.Next(max);

        /// <summary>The entry a roll of 0..total-1 lands on.</summary>
        public static int PickIndex(IReadOnlyList<int> weights, int roll)
        {
            for (int i = 0; i < weights.Count; i++)
            {
                if (roll < weights[i]) return i;
                roll -= weights[i];
            }

            return weights.Count - 1;
        }

        public static int Total(IReadOnlyList<int> weights)
        {
            int total = 0;
            for (int i = 0; i < weights.Count; i++) total += weights[i];
            return total;
        }

        public int Pick(IReadOnlyList<int> weights) => PickIndex(weights, Next(Total(weights)));
    }
}
