using ArmorRush.Gameplay;

namespace ArmorRush.EditorTools
{
    /// <summary>One LevelWaves asset to generate: the first level that uses it, its waves, boss flag, gate windows and boss health multiplier.</summary>
    internal readonly struct WaveTableEntry
    {
        public readonly int Level;
        public readonly WaveConfig[] Waves;
        public readonly bool HasBoss;
        public readonly GateWindow[] Gates;
        public readonly float BossHpMul;

        public WaveTableEntry(int level, WaveConfig[] waves, bool hasBoss, GateWindow[] gates, float bossHpMul)
        {
            Level = level;
            Waves = waves;
            HasBoss = hasBoss;
            Gates = gates;
            BossHpMul = bossHpMul;
        }
    }
}
