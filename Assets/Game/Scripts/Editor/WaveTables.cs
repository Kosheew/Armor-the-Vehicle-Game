using System.Collections.Generic;
using ArmorRush.Gameplay;
using UnityEngine;

namespace ArmorRush.EditorTools
{
    /// <summary>
    /// The waves of levels 1-50, worked out from the rules below instead of typed in: a pack on the road from the first
    /// second, a thin stream all the time, a new pack every few seconds and one horde near the end. ConfigBuilder writes
    /// them into the assets. The same level always comes out the same.
    /// </summary>
    internal static class WaveTables
    {
        public const int LastLevel = 50;
        public const float BossSeconds = 20f;

        // The places in the list of kinds in the enemy settings.
        private const int Walker = 0;
        private const int Worker = 1;
        private const int Punk = 2;
        private const int Brute = 3;
        private const int Exploder = 4;
        private const int Spitter = 5;
        private const int Runner = 7;
        private const int Armored = 8;
        private const int Screamer = 9;
        private const int SwarmMother = 10;

        private const float PeakStart = 21f;
        private const float RoadFar = 96f;

        private static readonly int[] Newcomers = { Walker, Runner, Armored, Screamer, SwarmMother };

        public static List<WaveTableEntry> All()
        {
            var result = new List<WaveTableEntry>();
            for (int level = 1; level <= LastLevel; level++)
            {
                bool boss = level % 5 == 0;
                result.Add(new WaveTableEntry(level, boss ? BossWaves(level) : RunWaves(level), boss, GatesFor(level),
                    boss ? BossHealth(level) : 1f));
            }

            return result;
        }

        /// <summary>How crowded the level is: grows fast at first, then slowly; the level after a boss is a rest.</summary>
        private static float Crowd(int level)
        {
            float growth = 1f + 0.55f * (1f - Mathf.Exp(-(level - 1) / 8f)) + 0.006f * level;
            float beat = (level % 5) switch { 1 => 0.88f, 2 => 0.96f, 3 => 1.02f, 4 => 1.1f, _ => 0.95f };
            return level <= 3 ? 0.75f + level * 0.1f : growth * beat;
        }

        private static float BossHealth(int level)
        {
            // By turns: Butcher, Plague Queen (guarded half of the time, so less), Iron Jaw. Goes down at the end:
            // enemy health still grows there while the damage of the car is at its limit.
            float[] health = { 1.5f, 1.5f, 2.1f, 2.4f, 1.7f, 2.3f, 2.4f, 1.8f, 2f, 1.8f };
            return health[Mathf.Min(level / 5, health.Length) - 1];
        }

        private static GateWindow[] GatesFor(int level)
        {
            float[] starts = { 4f, 9f, 14f };
            int count = Mathf.Clamp(level - 1, 0, starts.Length);
            var gates = new GateWindow[count];
            for (int i = 0; i < count; i++) gates[i] = new GateWindow { startTime = starts[i], duration = 6f };
            return gates;
        }

        private static WaveConfig[] RunWaves(int level)
        {
            float crowd = Crowd(level);
            var random = new System.Random(level * 7919);
            var waves = new List<WaveConfig>
            {
                // Somebody to shoot in the first second, more of them down the road.
                Pack(0f, Walker, Count(4f, crowd), 0f, 1f, 44f, 9f),
                Stream(0f, 0f, Walker, 2.9f / crowd)
            };

            int newcomer = Newcomers[(level - 1) / 10];
            int stage = (level - 1) % 10;
            var guests = Guests(level);
            for (int i = 0; i < guests.Count; i++) waves.Add(Stream(1.5f + i * 1.7f, 0f, guests[i], Rarity(guests[i]) / crowd));

            // Packs come while the player chooses a perk too: the gates stand closer than they do.
            float[] times = { 3.5f, 7.5f, 11.5f, 16f };
            for (int i = 0; i < times.Length; i++)
            {
                int kind = i % 2 == 1 && guests.Count > 0 ? guests[random.Next(guests.Count)] : Walker;
                // The first two levels of a new place show its own zombie alone, then it mixes in.
                if (newcomer != Walker && (i == 1 || i == 3 || stage < 2 && i == 2)) kind = newcomer;
                waves.Add(Formation(times[i], kind, crowd, random));
            }

            waves.AddRange(Horde(level, crowd, newcomer, random));
            return waves.ToArray();
        }

        // Until the boss comes the road is busy; with it only a thin stream stays, the fight is with the boss.
        private static WaveConfig[] BossWaves(int level)
        {
            float crowd = Crowd(level);
            var random = new System.Random(level * 7919);
            int newcomer = Newcomers[(level - 1) / 10];
            var guests = Guests(level);
            var waves = new List<WaveConfig>
            {
                Pack(0f, Walker, Count(4f, crowd), 0f, 1f, 44f, 9f),
                Stream(0f, BossSeconds - 3f, Walker, 2.2f / crowd),
                Stream(BossSeconds + 1f, 0f, Walker, (level <= 5 ? 4.2f : 2.8f) / crowd)
            };
            for (int i = 0; i < guests.Count; i++)
                waves.Add(Stream(2f + i * 2f, BossSeconds - 5f - i * 2f, guests[i], Rarity(guests[i]) / crowd));
            if (guests.Count > 0) waves.Add(Stream(BossSeconds + 3f, 0f, guests[random.Next(guests.Count)], (level <= 5 ? 11f : 7f) / crowd));

            waves.Add(Formation(5f, newcomer, crowd, random));
            waves.Add(Formation(10f, Walker, crowd, random));
            waves.Add(Formation(14.5f, newcomer, crowd, random));
            return waves.ToArray();
        }

        /// <summary>The old zombies that share the level: two or three, another set on every level.</summary>
        private static List<int> Guests(int level)
        {
            var known = new List<int>();
            if (level >= 2) known.Add(Worker);
            if (level >= 3) known.Add(Punk);
            if (level >= 4) known.Add(Brute);
            if (level >= 6) known.Add(Exploder);
            if (level >= 8) known.Add(Spitter);
            // A newcomer of an earlier place comes back in the next ones.
            for (int place = 1; place < (level - 1) / 10; place++) known.Add(Newcomers[place]);

            // The two levels that show the new zombie keep the rest simple.
            int wanted = level <= 4 ? known.Count : level > 10 && (level - 1) % 10 < 2 ? 2 : 3;
            var guests = new List<int>();
            for (int i = 0; i < Mathf.Min(wanted, known.Count); i++) guests.Add(known[(level + i * 2) % known.Count]);
            var different = new List<int>();
            foreach (int kind in guests)
            {
                if (!different.Contains(kind)) different.Add(kind);
            }

            return different;
        }

        /// <summary>Seconds between two of the kind: the heavier, the rarer.</summary>
        private static float Rarity(int kind) => kind switch
        {
            Worker => 5.5f,
            Punk => 5f,
            Brute => 10f,
            Exploder => 8f,
            Spitter => 9f,
            Runner => 6f,
            Armored => 10f,
            Screamer => 12f,
            SwarmMother => 13f,
            _ => 4f
        };

        private static WaveConfig Formation(float time, int kind, float crowd, System.Random random)
        {
            float lane = (random.Next(3) - 1) * 0.45f;
            switch (kind)
            {
                // Lone or slow ones: a couple, wide apart.
                case Brute: return Pack(time, kind, Count(1.3f, crowd), 0f, 0.6f, 78f, 7f);
                case Exploder: return Pack(time, kind, Count(1.5f, crowd), 0f, 0.7f, 80f, 6f);
                case Spitter: return Pack(time, kind, Count(1.2f, crowd), 0f, 0.8f, 84f, 5f);
                case Armored: return Pack(time, kind, Count(1.6f, crowd), 0f, 0.55f, 76f, 3f);
                case Screamer: return Pack(time, kind, 1, lane, 0.1f, 92f, 0f);
                case SwarmMother: return Pack(time, kind, Count(1.1f, crowd), 0f, 0.4f, 80f, 9f);
                case Runner: return Pack(time, kind, Count(3.4f, crowd), lane, 0.5f, 90f, 2.6f);
            }

            return random.Next(3) switch
            {
                0 => Pack(time, kind, Count(3.6f, crowd), 0f, 0.95f, 74f, 0.8f), // a wall across the road
                1 => Pack(time, kind, Count(4f, crowd), lane, 0.08f, 70f, 4.2f), // a file in one lane
                _ => Pack(time, kind, Count(3.6f, crowd), lane, 0.45f, 72f, 2.4f) // a slanted line
            };
        }

        /// <summary>The peak of the run: waves of a crowd close together, then a few quiet seconds before the finish.</summary>
        private static IEnumerable<WaveConfig> Horde(int level, float crowd, int newcomer, System.Random random)
        {
            int rows = level <= 3 ? 2 : level < 12 ? 3 : 4;
            for (int row = 0; row < rows; row++)
            {
                int kind = row % 2 == 0 || level < 3 ? Walker : level < 6 ? Punk : row == 1 && newcomer != Walker ? newcomer : Worker;
                float time = PeakStart + row * 1.5f;
                yield return kind == Walker || kind == Punk || kind == Worker
                    ? Pack(time, kind, Count(4.4f, crowd), 0f, 1f, 66f, 1.1f)
                    : Formation(time, kind, crowd, random);
            }
        }

        private static int Count(float normal, float crowd) => Mathf.Max(1, Mathf.RoundToInt(normal * crowd));

        private static WaveConfig Pack(float time, int kind, int count, float lane, float spread, float distance, float step)
        {
            return new WaveConfig
            {
                startTime = time, kind = kind, count = count, lane = lane, spread = spread, minDistance = distance,
                maxDistance = distance + Mathf.Min(3f, step), distanceStep = step
            };
        }

        private static WaveConfig Stream(float start, float duration, int kind, float interval)
        {
            return new WaveConfig
            {
                startTime = start, duration = duration, kind = kind, interval = interval, paceStart = 1.1f, paceEnd = 0.8f,
                minDistance = RoadFar - 14f, maxDistance = RoadFar
            };
        }
    }
}
