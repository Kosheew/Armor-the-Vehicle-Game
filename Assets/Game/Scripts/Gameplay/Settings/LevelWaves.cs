using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>Everything that spawns during one level. A level without its own asset uses the nearest lower one.</summary>
    [CreateAssetMenu(fileName = "LevelWaves", menuName = "Settings/LevelWaves")]
    public class LevelWaves : ScriptableObject
    {
        [SerializeField, Tooltip("The first level that uses these waves")]
        private int level = 1;

        [SerializeField] private WaveConfig[] waves;

        [Header("Boss (data only)")]
        [SerializeField] private bool hasBoss;

        [SerializeField, Tooltip("Seconds from the start of the run")]
        private float bossTime;

        [Header("Perk gates (data only)")]
        [SerializeField] private GateWindow[] gates;

        public int Level => level;
        public WaveConfig[] Waves => waves;
        public bool HasBoss => hasBoss;
        public float BossTime => bossTime;
        public GateWindow[] Gates => gates;

        public void Setup(int firstLevel, WaveConfig[] levelWaves)
        {
            level = firstLevel;
            waves = levelWaves;
        }
    }
}
