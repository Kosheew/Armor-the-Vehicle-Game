using System.Reflection;
using ArmorRush.Gameplay;
using ArmorRush.Meta;
using ArmorRush.Services;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ArmorRush.Tests
{
    /// <summary>A won run is paid at once; on a boss level the win screen waits until the boss has fallen.</summary>
    public class GameSessionWinTests
    {
        private MetaWorld _world;
        private GameObject _object;
        private GameSettings _settings;
        private PoolsConfiguration _pools;
        private TimerModel _timer;
        private BossRun _boss;
        private GameSession _session;

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            Object.DestroyImmediate(_object);
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_pools);
            _world.Dispose();
        }

        [Test]
        public void BossFalls_PaysAtOnce_AndShowsTheWinLater()
        {
            StartRun(BossConstants.EveryLevels);
            int coins = _world.Progress.Coins;

            _boss.ReportDefeat();

            Assert.Greater(_session.Reward, 0);
            Assert.AreEqual(coins + _session.Reward, _world.Progress.Coins);
            _session.UpdateObject();
            Assert.AreEqual(GameState.Playing, _session.State, "the boss is still falling");

            _session.Pause();
            Assert.AreEqual(GameState.Playing, _session.State, "a won run cannot be paused and left");

            typeof(GameSession).GetField("_winTimer", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_session, 0f);
            _session.UpdateObject();
            Assert.AreEqual(GameState.Won, _session.State);
            Assert.AreEqual(coins + _session.Reward, _world.Progress.Coins, "paid once");
        }

        [Test]
        public void OrdinaryLevel_ShowsTheWinWithoutADelay()
        {
            StartRun(1);

            _timer.Update(_timer.Duration);
            _session.UpdateObject();

            Assert.AreEqual(GameState.Won, _session.State);
        }

        private void StartRun(int level)
        {
            _world = new MetaWorld(level);
            _world.Save.Data.vibration = false;
            var run = new RunModifiers { Level = level };
            var catalog = AssetDatabase.LoadAssetAtPath<WaveCatalog>("Assets/Game/Resources/Configs/WaveCatalog.asset");
            _timer = new TimerModel(30f);
            _boss = new BossRun(run, catalog);
            _settings = ScriptableObject.CreateInstance<GameSettings>();
            _pools = ScriptableObject.CreateInstance<PoolsConfiguration>();

            _object = new GameObject("Session");
            var car = _object.AddComponent<Car>();
            // Init needs the prefab of the car.
            typeof(Car).GetField("_health", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(car, new HealthModel(100));
            var enemies = _object.AddComponent<EnemyManager>();
            var pools = new PoolService(null, _pools, default);
            enemies.Construct(new EnemySpawner(pools, car, _settings, catalog, run, _boss, null), _timer);

            var analytics = new SilentAnalytics();
            _session = new GameSession(_timer, enemies, car, new RunStats(), _world.Progress, new SilentSound(),
                new VibrationService(_world.Save), new SimulatedRewardedAds(), analytics, new PerkService(null, run, car),
                _boss, new FtueService(_world.Save, analytics), run, _world.Run, null);
            _session.Play();
        }
    }
}
