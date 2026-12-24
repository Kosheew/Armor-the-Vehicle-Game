using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// Which biome a level is in: ten levels each, and past the last one a mix that changes every five levels and never
    /// repeats the one before. Asset: Resources/Configs/BiomeCatalog.
    /// </summary>
    [CreateAssetMenu(fileName = "BiomeCatalog", menuName = "Settings/BiomeCatalog")]
    public class BiomeCatalog : ScriptableObject
    {
        public const int LevelsEach = 10;
        public const int MixLevelsEach = 5;

        public BiomeConfig[] biomes;

        public BiomeConfig Get(int level) => biomes[IndexFor(level, biomes.Length)];

        public static int IndexFor(int level, int count)
        {
            int planned = (Mathf.Max(1, level) - 1) / LevelsEach;
            if (planned < count) return planned;

            int block = (level - 1 - count * LevelsEach) / MixLevelsEach;
            int index = count - 1;
            if (count < 2) return index;

            // A step of 1..count-1 can never land on the same biome.
            for (int i = 0; i <= block; i++) index = (index + 1 + Scatter(i) % (count - 1)) % count;
            return index;
        }

        private static int Scatter(int value)
        {
            unchecked
            {
                uint x = (uint)value * 2654435761u + 12345u;
                x ^= x >> 15;
                x *= 2246822519u;
                x ^= x >> 13;
                return (int)(x & 0x7fffffff);
            }
        }
    }
}
