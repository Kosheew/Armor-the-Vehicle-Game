using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>All level waves. Asset: Resources/Configs/WaveCatalog.</summary>
    [CreateAssetMenu(fileName = "WaveCatalog", menuName = "Settings/WaveCatalog")]
    public class WaveCatalog : ScriptableObject
    {
        [SerializeField] private LevelWaves[] levels;

        public LevelWaves[] Levels => levels;

        /// <summary>The waves with the highest level not above <paramref name="level"/>; the lowest one if there is none.</summary>
        public LevelWaves Get(int level)
        {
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
