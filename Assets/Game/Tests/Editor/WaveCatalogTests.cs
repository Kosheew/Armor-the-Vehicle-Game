using ArmorRush.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ArmorRush.Tests
{
    /// <summary>Lookup rules of WaveCatalog (in-memory) and the shipped Resources/Configs/WaveCatalog.asset.</summary>
    [Category("ShippedData")]
    public class WaveCatalogTests
    {
        private const string CatalogPath = "Assets/Game/Resources/Configs/WaveCatalog.asset";
        private static readonly int[] BossLevels = { 5, 10, 15, 20, 25, 30, 35, 40, 45, 50 };
        private static readonly float[] BossHpMuls = { 1.6f, 1.9f, 1.8f, 2.3f, 2.4f, 2.1f, 1.7f, 2.1f, 1.9f, 1.5f };

        private WaveCatalog _real;

        [SetUp]
        public void SetUp()
        {
            _real = AssetDatabase.LoadAssetAtPath<WaveCatalog>(CatalogPath);
            Assert.IsNotNull(_real, "WaveCatalog asset missing at " + CatalogPath);
        }

        [Test]
        public void FirstFiftyLevels_HaveTheirOwnWavesAndStartAtOnce()
        {
            for (int level = 1; level <= 50; level++)
            {
                var waves = _real.Get(level);
                Assert.AreEqual(level, waves.Level);
                Assert.AreEqual(0f, waves.Waves[0].startTime, "L" + level);
                Assert.LessOrEqual(waves.Waves[0].minDistance, 50f, "L" + level + " somebody near in the first second");
            }
        }

        [Test]
        public void Get_LevelAboveLast_GoesRoundTheFinalLevels()
        {
            Assert.AreEqual(31, _real.Get(51).Level);
            Assert.AreEqual(35, _real.Get(55).Level);
            Assert.AreEqual(50, _real.Get(70).Level);
            Assert.AreEqual(31, _real.Get(71).Level);
            for (int level = 51; level <= 150; level++)
            {
                Assert.AreEqual(level % 5 == 0, _real.Get(level).HasBoss, "L" + level);
                Assert.AreNotSame(_real.Get(level - 1), _real.Get(level), "L" + level + " repeats the level before");
            }
        }

        [Test]
        public void Get_ExactLevel_ReturnsThatLevel()
        {
            foreach (var l in _real.Levels) Assert.AreEqual(l.Level, _real.Get(l.Level).Level);
        }

        [Test]
        public void Get_LevelBelowLowest_ReturnsLowest()
        {
            Assert.AreEqual(1, _real.Get(0).Level);
        }

        [Test]
        public void Levels_AreSortedAndUnique()
        {
            var levels = _real.Levels;
            for (int i = 1; i < levels.Length; i++)
                Assert.Less(levels[i - 1].Level, levels[i].Level, "catalog order at index " + i);
        }

        [Test]
        public void Get_InMemoryCatalog_FallsBackAndSkipsNulls()
        {
            var a = Make(3);
            var b = Make(7);
            var catalog = ScriptableObject.CreateInstance<WaveCatalog>();
            catalog.Setup(new[] { b, null, a });
            try
            {
                Assert.AreSame(a, catalog.Get(6));
                Assert.AreSame(b, catalog.Get(7));
                Assert.AreSame(b, catalog.Get(99));
                Assert.AreSame(a, catalog.Get(1));
            }
            finally
            {
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(a);
                Object.DestroyImmediate(b);
            }
        }

        [Test]
        public void BossLevels_HaveBossAtTwentySeconds()
        {
            foreach (int level in BossLevels)
            {
                var waves = _real.Get(level);
                Assert.AreEqual(level, waves.Level, "own asset for boss level " + level);
                Assert.IsTrue(waves.HasBoss, "hasBoss L" + level);
                Assert.AreEqual(20f, waves.BossTime, 1e-4f, "bossTime L" + level);
            }
        }

        [Test]
        public void BossLevels_HaveExpectedBossHpMultiplier()
        {
            for (int i = 0; i < BossLevels.Length; i++)
                Assert.AreEqual(BossHpMuls[i], _real.Get(BossLevels[i]).BossHpMul, 1e-4f, "L" + BossLevels[i]);
        }

        [Test]
        public void BossLevels_HaveGatesAtFourNineFourteen()
        {
            foreach (int level in BossLevels)
            {
                var gates = _real.Get(level).Gates;
                Assert.AreEqual(3, gates.Length, "L" + level);
                Assert.AreEqual(4f, gates[0].startTime, 1e-4f);
                Assert.AreEqual(9f, gates[1].startTime, 1e-4f);
                Assert.AreEqual(14f, gates[2].startTime, 1e-4f);
            }
        }

        [Test]
        public void NormalLevels_HaveNoBoss()
        {
            foreach (var l in _real.Levels)
            {
                if (System.Array.IndexOf(BossLevels, l.Level) >= 0) continue;
                Assert.IsFalse(l.HasBoss, "L" + l.Level);
            }
        }

        private static LevelWaves Make(int level)
        {
            var waves = ScriptableObject.CreateInstance<LevelWaves>();
            waves.Setup(level, new WaveConfig[0]);
            return waves;
        }
    }
}
