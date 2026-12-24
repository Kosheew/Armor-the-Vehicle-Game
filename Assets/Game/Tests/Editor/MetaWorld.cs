using System;
using System.IO;
using ArmorRush.Meta;
using ArmorRush.Services;
using UnityEngine;

namespace ArmorRush.Tests
{
    /// <summary>All hub services on a temporary save file, with a clock and dice the test moves.</summary>
    internal class MetaWorld : IDisposable
    {
        public const long Start = 1_800_000_000;

        private readonly string _path;

        public long Time = Start;
        public readonly FixedRandom Random = new FixedRandom();

        public SaveService Save { get; private set; }
        public MetaClock Clock { get; private set; }
        public ProgressService Progress { get; private set; }
        public ChestService Chest { get; private set; }
        public SeasonPassService Pass { get; private set; }
        public DailyTasksService Tasks { get; private set; }
        public LuckyWheelService Wheel { get; private set; }
        public RankService Ranks { get; private set; }
        public RoadService Road { get; private set; }
        public StarterOfferService Starter { get; private set; }
        public ShopService Shop { get; private set; }
        public RunMetaService Run { get; private set; }

        public MetaWorld(int level = 1, string json = null)
        {
            _path = Path.Combine(Path.GetTempPath(), $"armor-meta-{Guid.NewGuid():N}.json");
            if (json != null) File.WriteAllText(_path, json);
            Restart();
            if (json == null) Save.Data.level = level;
        }

        /// <summary>Builds everything again from the file, like a new launch of the game.</summary>
        public void Restart()
        {
            var analytics = new SilentAnalytics();
            Save = new SaveService(_path);
            Clock = new MetaClock(Save, () => Time);
            Progress = new ProgressService(Save, Config<MetaConfig>(), Clock);
            var rewards = new RewardService(Save, Progress, analytics);
            Pass = new SeasonPassService(Save, Config<PassConfig>(), rewards, Progress, Clock, analytics);
            Tasks = new DailyTasksService(Save, Config<DailyTasksConfig>(), rewards, Progress, Pass, Clock, analytics);
            Chest = new ChestService(Save, Config<ChestConfig>(), rewards, Progress, Random, analytics);
            Wheel = new LuckyWheelService(Save, Config<WheelConfig>(), rewards, Progress, Tasks, Clock, Random, analytics);
            Ranks = new RankService(Save, Config<RankConfig>(), rewards, Progress, Clock, analytics);
            Road = new RoadService(Save, Config<RoadConfig>(), rewards, Progress, analytics);
            var shop = Config<ShopConfig>();
            Starter = new StarterOfferService(Save, shop, Progress, Clock, analytics);
            Shop = new ShopService(Save, shop, new SimulatedStore(), rewards, Progress, Starter, Pass, Clock, analytics);
            Run = new RunMetaService(Road, Chest, Tasks, Ranks, Pass);
        }

        public void Dispose()
        {
            File.Delete(_path);
            File.Delete(_path + ".bak");
        }

        private static T Config<T>() where T : ScriptableObject => ScriptableObject.CreateInstance<T>();
    }
}
