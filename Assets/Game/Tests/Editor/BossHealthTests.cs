using ArmorRush.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ArmorRush.Tests
{
    /// <summary>
    /// Boss max HP is Enemy.MaxHealth = Round(base * kind.health * run.EnemyHealth * BossRun.HealthMul), a private
    /// property of a MonoBehaviour. These tests check every input of that formula and recompute it here.
    /// Candidate to extract: a pure static EnemyHealthMath.Max(base, kindMul, runMul, bossMul).
    /// </summary>
    [Category("ShippedData")]
    public class BossHealthTests
    {
        private const string SettingsPath = "Assets/Game/Configs/Gameplay/Enemy Settings.asset";
        private const string CatalogPath = "Assets/Game/Resources/Configs/WaveCatalog.asset";

        private EnemySettings _settings;
        private WaveCatalog _waves;

        [SetUp]
        public void SetUp()
        {
            _settings = AssetDatabase.LoadAssetAtPath<EnemySettings>(SettingsPath);
            _waves = AssetDatabase.LoadAssetAtPath<WaveCatalog>(CatalogPath);
            Assert.IsNotNull(_settings);
            Assert.IsNotNull(_waves);
        }

        private static int MaxHealth(float baseHealth, float kindMul, float runMul, float bossMul) =>
            Mathf.RoundToInt(baseHealth * kindMul * runMul * bossMul);

        [Test]
        public void BossKind_Exists_WithHealthMultiplierForty()
        {
            int index = _settings.FindKind(EnemyBehavior.Boss);
            Assert.GreaterOrEqual(index, 0);
            Assert.AreEqual(40f, _settings.GetKind(index).health, 1e-4f);
        }

        [Test]
        public void BossKind_IsNeverSpawnedAsOrdinaryZombie()
        {
            var kind = _settings.GetKind(_settings.FindKind(EnemyBehavior.Boss));
            Assert.AreEqual(0f, kind.weight, 1e-4f);
        }

        [Test]
        public void BossMaxHealth_NoRunMultipliers_IsBaseTimesFortyTimesLevelMul()
        {
            float kindMul = _settings.GetKind(_settings.FindKind(EnemyBehavior.Boss)).health;
            int[] levels = { 5, 10, 15, 20, 25, 30 };
            foreach (int level in levels)
            {
                var run = new RunModifiers { Level = level };
                var boss = new BossRun(run, _waves);
                int expected = Mathf.RoundToInt(_settings.Health * 40f * _waves.Get(level).BossHpMul);
                Assert.AreEqual(expected, MaxHealth(_settings.Health, kindMul, run.EnemyHealth, boss.HealthMul),
                    "L" + level);
            }
        }

        [Test]
        public void BossRun_HealthMul_FollowsLevelWaves()
        {
            Assert.AreEqual(1.6f, new BossRun(new RunModifiers { Level = 5 }, _waves).HealthMul, 1e-4f);
            Assert.AreEqual(1.8f, new BossRun(new RunModifiers { Level = 15 }, _waves).HealthMul, 1e-4f);
            Assert.AreEqual(2.1f, new BossRun(new RunModifiers { Level = 30 }, _waves).HealthMul, 1e-4f);
        }

        [Test]
        public void BossRun_BossLevel_IsBossLevelAtTwentySeconds()
        {
            var boss = new BossRun(new RunModifiers { Level = 10 }, _waves);
            Assert.IsTrue(boss.IsBossLevel);
            Assert.AreEqual(20f, boss.SpawnTime, 1e-4f);
            Assert.IsFalse(boss.ShouldSpawn(19.9f));
            Assert.IsTrue(boss.ShouldSpawn(20f));
        }

        [Test]
        public void BossRun_PastLastLevel_HasBossOnEveryFifthNotTougherThanTheLast()
        {
            Assert.IsFalse(new BossRun(new RunModifiers { Level = 51 }, _waves).IsBossLevel);
            float last = new BossRun(new RunModifiers { Level = 50 }, _waves).HealthMul;
            for (int level = 55; level <= 100; level += 5)
            {
                var boss = new BossRun(new RunModifiers { Level = level }, _waves);
                Assert.IsTrue(boss.IsBossLevel, "L" + level);
                Assert.LessOrEqual(boss.HealthMul, last, "L" + level);
            }
        }

        [Test]
        public void BossRun_OrdinaryLevel_IsNotBossLevel()
        {
            var boss = new BossRun(new RunModifiers { Level = 6 }, _waves);
            Assert.IsFalse(boss.IsBossLevel);
            Assert.IsFalse(boss.ShouldSpawn(1000f));
            Assert.AreEqual(1f, boss.Density, 1e-4f);
        }
    }
}
