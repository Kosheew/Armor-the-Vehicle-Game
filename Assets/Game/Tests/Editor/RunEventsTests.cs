using ArmorRush.Gameplay;
using ArmorRush.Meta;
using ArmorRush.Services;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ArmorRush.Tests
{
    /// <summary>The Daily Run and the Boss Rush: the same for a whole day, one prize, and the level never moves.</summary>
    public class RunEventsTests
    {
        private const long Day = 86400;

        private MetaWorld _world;
        private LoadoutService _loadout;
        private RunEventsService _events;

        [SetUp]
        public void SetUp()
        {
            _world = new MetaWorld(23);
            _loadout = new LoadoutService(_world.Save, _world.Progress, Asset<LoadoutConfig>("LoadoutConfig"));
            _events = new RunEventsService(_world.Save, _world.Progress, _loadout, _world.Ranks,
                new RewardService(_world.Save, _world.Progress, new SilentAnalytics()), _world.Clock,
                Asset<PerkCatalog>("PerkCatalog"), Asset<BiomeCatalog>("BiomeCatalog"));
        }

        [TearDown]
        public void TearDown() => _world.Dispose();

        private static T Asset<T>(string name) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>($"Assets/Game/Resources/Configs/{name}.asset");

        private void GoTo(int weekday)
        {
            while (_world.Clock.Today % 7 != weekday) _world.Time += Day;
        }

        [Test]
        public void DailyRun_StaysTheSame_WhenLevelsAreWonOnTheWay()
        {
            var before = _events.Build(RunMode.Daily);
            _world.Save.Data.level = 40;
            var after = _events.Build(RunMode.Daily);

            Assert.AreEqual(before.WaveLevel, after.WaveLevel);
            Assert.AreEqual(before.BiomeLevel, after.BiomeLevel);
            Assert.AreEqual(before.StartPerk, after.StartPerk);
            Assert.AreEqual(before.Level, after.Level);
        }

        [Test]
        public void DailyRun_ChangesEveryDay()
        {
            var today = _events.Build(RunMode.Daily);
            _world.Time += Day;
            var tomorrow = _events.Build(RunMode.Daily);

            Assert.AreNotEqual(today.BiomeLevel, tomorrow.BiomeLevel);
            Assert.AreNotEqual(today.WaveLevel, tomorrow.WaveLevel);
        }

        [Test]
        public void DailyWaves_AreNeverABossLevel()
        {
            for (int day = 20000; day < 20400; day++)
            {
                int waves = RunEventsService.DailyWaves(day, 6 + day % 60);
                Assert.That(waves, Is.InRange(4, 49));
                Assert.AreNotEqual(0, waves % BossConstants.EveryLevels);
            }
        }

        [Test]
        public void DailyRun_PaysOnce_AndTheLevelStays()
        {
            int chests = _world.Save.Data.chestsPending;
            var run = _events.Build(RunMode.Daily);

            Assert.IsNotNull(_events.Win(run));
            Assert.IsNull(_events.Win(run));
            Assert.AreEqual(chests + 1, _world.Save.Data.chestsPending);
            Assert.AreEqual(23, _world.Progress.Level);
            Assert.IsFalse(_events.IsOpen(RunMode.Daily));

            _world.Time += Day;
            Assert.IsTrue(_events.IsOpen(RunMode.Daily));
        }

        [Test]
        public void BossRush_RunsOnWeekendsOnly_WithOnePrizeForBothDays()
        {
            GoTo(2);
            Assert.AreEqual(System.DayOfWeek.Friday, System.DateTimeOffset.FromUnixTimeSeconds(_world.Time).DayOfWeek);
            Assert.IsFalse(_events.IsOpen(RunMode.BossRush));

            _world.Time += Day;
            Assert.IsTrue(_events.IsOpen(RunMode.BossRush));
            var paint = _events.NextPaint;
            Assert.IsNotNull(_events.Win(_events.Build(RunMode.BossRush)));
            Assert.IsTrue(_loadout.IsOwned(LoadoutKind.Paint, paint));

            _world.Time += Day;
            Assert.IsTrue(_events.IsRunning(RunMode.BossRush));
            Assert.IsFalse(_events.IsOpen(RunMode.BossRush));

            _world.Time += Day;
            Assert.IsFalse(_events.IsRunning(RunMode.BossRush));
            GoTo(3);
            Assert.IsTrue(_events.IsOpen(RunMode.BossRush));
        }

        [Test]
        public void BossRush_BringsThreeBosses_AndEndsWithTheLast()
        {
            GoTo(3);
            var boss = new BossRun(_events.Build(RunMode.BossRush), Asset<WaveCatalog>("WaveCatalog"));
            int fell = 0, beaten = 0;
            boss.Fell += () => fell++;
            boss.Beaten += () => beaten++;

            float time = BossConstants.RushFirstTime;
            foreach (var profile in BossRoster.All)
            {
                Assert.AreEqual(0, beaten);
                Assert.IsTrue(boss.ShouldSpawn(time));
                Assert.AreEqual(profile.Title, boss.Profile.Title);
                boss.ReportDefeat();
                Assert.IsFalse(boss.ShouldSpawn(time + 0.1f));
                time += 0.1f + BossConstants.RushPause;
            }

            Assert.AreEqual(3, fell);
            Assert.AreEqual(1, beaten);
        }

        [Test]
        public void EventRun_KeepsItsRoad_WhenCopied()
        {
            var run = _events.Build(RunMode.Daily);
            var copy = new RunModifiers();
            copy.CopyFrom(run);

            Assert.AreEqual(RunMode.Daily, copy.Mode);
            Assert.AreEqual(run.WaveLevel, copy.WaveLevel);
            Assert.AreEqual(run.BiomeLevel, copy.BiomeLevel);
            Assert.AreEqual(run.StartPerk, copy.StartPerk);
        }
    }
}
