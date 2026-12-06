using System.Collections.Generic;
using ArmorRush.Gameplay;

namespace ArmorRush.EditorTools
{
    /// <summary>
    /// The waves of levels 1-30 as data, typed in from Docs/Design/waves-1-30.md (one entry per LevelWaves asset;
    /// a level without its own entry uses the nearest lower one). ConfigBuilder writes them into the assets.
    /// Kinds: 0 Walker, 1 Worker, 2 Punk, 3 Brute, 4 Exploder, 5 Spitter.
    /// </summary>
    internal static class WaveTables
    {
        private const float BossSeconds = 20f;
        private const float RoadMin = 92f;
        private const float RoadMax = 112f;

        // Human decisions 2026-12-06: L22 and L27 peaks are +25% over the level before (not +40%), so their intervals
        // are the doc values divided by the factor below; L31 copies L27.
        private const float L22Slow = 1.15f;
        private const float L27Slow = 1.14f;

        public static List<WaveTableEntry> All()
        {
            var three = Gates(4, 6, 9, 6, 14, 6);
            return new List<WaveTableEntry>
            {
                new WaveTableEntry(1, new[] { Burst(0, 3, 60f, 64f, 12f, 0.5f), Stream(0, 0f, 0, 9, 3.3f, 1.2f, 0.85f, 0f) }, false, new GateWindow[0], 1f),
                new WaveTableEntry(2, Early(Burst(0, 3, 60f, 64f, 12f, 0.6f), 3.35f, 5.55f), false, Gates(4, 9), 1f),
                new WaveTableEntry(3, Early(Burst(0, 4, 62f, 66f, 12f, 0.8f), 4.2f, 7f, 8.4f), false, Gates(4, 6, 9, 6), 1f),
                new WaveTableEntry(4, Normal(5, 0.15f, 3.95f, 6.55f, 7.85f, 11f), false, three, 1f),
                new WaveTableEntry(5, Boss(new[] { 5.6f, 9.35f, 11.25f, 15.7f }, new[] { 7.85f, 13.1f, 15.7f, 22f }, 0, 0), true, three, 1f),
                new WaveTableEntry(6, Normal(5, 0.15f, 4.85f, 8.05f, 9.65f, 12.2f, 11.1f), false, three, 1f),
                new WaveTableEntry(7, Normal(5, 0.15f, 4.35f, 7.25f, 8.7f, 14f, 10f), false, three, 1f),
                new WaveTableEntry(8, Normal(5, 0.15f, 4.95f, 8.25f, 9.9f, 14f, 20.6f, 10f), false, three, 1f),
                new WaveTableEntry(10, Boss(new[] { 7.05f, 11.75f, 14.1f, 20f, 29.4f, 14.3f }, new[] { 9.9f, 16.45f, 19.75f, 28f }, 22f, 26f), true, three, 1f),
                new WaveTableEntry(11, Normal(5, 0.2f, 5f, 8.35f, 10f, 25.05f, 20.85f, 16.7f), false, three, 1f),
                new WaveTableEntry(12, Normal(5, 0.2f, 5.45f, 7.25f, 8.7f, 18.1f, 14.5f, 14.5f), false, three, 1f),
                new WaveTableEntry(15, Boss(new[] { 7.75f, 10.35f, 12.45f, 25.9f, 20.7f, 20.7f }, new[] { 10.85f, 14.5f, 17.4f, 36.25f }, 22f, 26f), true, three, 1.4f),
                new WaveTableEntry(16, Normal(5, 0.2f, 6.05f, 8.05f, 9.65f, 20.15f, 16.1f, 16.1f), false, three, 1f),
                new WaveTableEntry(17, Normal(5, 0.2f, 5.35f, 8.55f, 8.55f, 14.3f, 14.3f, 14.3f), false, three, 1f),
                new WaveTableEntry(20, Boss(new[] { 7.65f, 12.25f, 12.25f, 20.4f, 20.4f, 20.4f }, new[] { 10.7f, 17.15f, 17.15f, 28.55f }, 22f, 26f), true, three, 1.5f),
                new WaveTableEntry(21, Normal(5, 0.2f, 5.5f, 8.8f, 8.8f, 14.7f, 14.7f, 14.7f), false, three, 1f),
                new WaveTableEntry(22, Normal(5, 0.2f, Slow(L22Slow, 5.85f, 8.2f, 8.2f, 11.35f, 11.35f, 11.35f)), false, three, 1f),
                new WaveTableEntry(25, Boss(new[] { 8.35f, 11.7f, 11.7f, 16.2f, 16.2f, 16.2f }, new[] { 11.7f, 16.35f, 16.35f, 22.7f }, 22f, 26f), true, three, 1.6f),
                new WaveTableEntry(26, Normal(5, 0.2f, 6.5f, 9.1f, 9.1f, 12.6f, 12.6f, 12.6f), false, three, 1f),
                new WaveTableEntry(27, Normal(5, 0.2f, Slow(L27Slow, 5.85f, 8.2f, 8.2f, 11.35f, 11.35f, 11.35f)), false, three, 1f),
                new WaveTableEntry(30, Boss(new[] { 8.35f, 11.7f, 11.7f, 16.2f, 16.2f, 16.2f }, new[] { 11.7f, 16.35f, 16.35f, 22.7f }, 22f, 26f), true, three, 1.7f),
                new WaveTableEntry(31, Normal(5, 0.2f, Slow(L27Slow, 5.85f, 8.2f, 8.2f, 11.35f, 11.35f, 11.35f)), false, three, 1f)
            };
        }

        private static float[] Slow(float factor, params float[] intervals)
        {
            var result = new float[intervals.Length];
            for (int i = 0; i < intervals.Length; i++) result[i] = UnityEngine.Mathf.Round(intervals[i] * factor * 100f) / 100f;
            return result;
        }

        // Window list: start, duration pairs. A single number pair per window.
        private static GateWindow[] Gates(params float[] startDuration)
        {
            var result = new GateWindow[startDuration.Length / 2];
            for (int i = 0; i < result.Length; i++)
                result[i] = new GateWindow { startTime = startDuration[i * 2], duration = startDuration[i * 2 + 1] };
            return result;
        }

        private static WaveConfig[] Early(WaveConfig burst, params float[] intervals)
        {
            var result = new List<WaveConfig> { burst };
            for (int kind = 0; kind < intervals.Length; kind++) result.Add(Stream(0, 0f, kind, 0, intervals[kind], 1.2f, 0.85f, 0f));
            return result.ToArray();
        }

        // Levels without a boss: a burst of walkers, then one endless stream per kind (the index is the kind).
        // Pairs only for Walker, Worker and Punk.
        private static WaveConfig[] Normal(int burstCount, float pair, params float[] intervals)
        {
            var result = new List<WaveConfig> { Burst(0, burstCount, 62f, 67f, 13f, 1f) };
            for (int kind = 0; kind < intervals.Length; kind++)
                result.Add(Stream(0, 0f, kind, 0, intervals[kind], 1.3f, 0.75f, kind <= 2 ? pair : 0f));
            return result.ToArray();
        }

        // Boss levels: phase A streams run until the boss (0-20 s), phase B streams start with it and never end.
        // The late single Exploder and Spitter are added when exploderAt / spitterAt are above 0.
        private static WaveConfig[] Boss(float[] phaseA, float[] phaseB, float exploderAt, float spitterAt)
        {
            var result = new List<WaveConfig> { Burst(0, 4, 62f, 67f, 13f, 1f) };
            for (int kind = 0; kind < phaseA.Length; kind++)
            {
                result.Add(Stream(0, BossSeconds, kind, 0, phaseA[kind], 1f, 1f, 0f));
                if (kind < phaseB.Length) result.Add(Stream(BossSeconds, 0f, kind, 0, phaseB[kind], 1f, 1f, 0f));
                if (kind == 4 && exploderAt > 0f) result.Add(Stream(exploderAt, 0f, 4, 1, 2f, 1f, 1f, 0f));
                if (kind == 5 && spitterAt > 0f) result.Add(Stream(spitterAt, 0f, 5, 1, 2f, 1f, 1f, 0f));
            }

            return result.ToArray();
        }

        private static WaveConfig Burst(int kind, int count, float min, float max, float step, float spread)
        {
            return new WaveConfig
            {
                kind = kind, count = count, interval = 0f, minDistance = min, maxDistance = max, distanceStep = step,
                spread = spread
            };
        }

        private static WaveConfig Stream(float start, float duration, int kind, int count, float interval, float paceStart,
            float paceEnd, float pair)
        {
            return new WaveConfig
            {
                startTime = start, duration = duration, kind = kind, count = count, interval = interval,
                paceStart = paceStart, paceEnd = paceEnd, minDistance = RoadMin, maxDistance = RoadMax, pairChance = pair,
                pairFromProgress = 0.5f
            };
        }
    }
}
