using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>All level waves. Asset: Resources/Configs/WaveCatalog.</summary>
    [CreateAssetMenu(fileName = "WaveCatalog", menuName = "Settings/WaveCatalog")]
    public class WaveCatalog : ScriptableObject
    {
        /// <summary>Past the last level the waves of this many final levels go round; keeps the boss on every fifth level.</summary>
        public const int EndlessLevels = 20;

        [SerializeField] private LevelWaves[] levels;

        public LevelWaves[] Levels => levels;

        /// <summary>The highest level that has its own waves.</summary>
        public int LastLevel
        {
            get
            {
                int last = 0;
                foreach (var waves in levels)
                {
                    if (waves != null) last = Mathf.Max(last, waves.Level);
                }

                return last;
            }
        }

        /// <summary>The waves with the highest level not above <paramref name="level"/>; the lowest one if there is none.</summary>
        public LevelWaves Get(int level)
        {
            int last = LastLevel;
            if (level > last && last >= EndlessLevels) level = last - EndlessLevels + 1 + (level - last - 1) % EndlessLevels;

            LevelWaves best = null;
            LevelWaves lowest = null;
            foreach (var candidate in levels)
            {
                if (candidate == null) continue;
                if (lowest == null || candidate.Level < lowest.Level) lowest = candidate;
                if (candidate.Level <= level && (best == null || candidate.Level > best.Level)) best = candidate;
            }

            return best != null ? best : lowest;
        }

        public void Setup(LevelWaves[] list) => levels = list;
    }
}
