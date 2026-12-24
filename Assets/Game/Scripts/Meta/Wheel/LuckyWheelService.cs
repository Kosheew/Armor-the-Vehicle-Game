using System;
using System.Linq;
using ArmorRush.Services;

namespace ArmorRush.Meta
{
    /// <summary>The lucky wheel: a free spin on a saved timer and a few spins a day for ads. The prize is paid before it turns.</summary>
    public class LuckyWheelService
    {
        private readonly SaveService _save;
        private readonly WheelConfig _config;
        private readonly RewardService _rewards;
        private readonly ProgressService _progress;
        private readonly DailyTasksService _tasks;
        private readonly MetaClock _clock;
        private readonly MetaRandom _random;
        private readonly IAnalytics _analytics;
        private readonly int[] _weights;

        public LuckyWheelService(SaveService save, WheelConfig config, RewardService rewards, ProgressService progress,
            DailyTasksService tasks, MetaClock clock, MetaRandom random, IAnalytics analytics)
        {
            _save = save;
            _config = config;
            _rewards = rewards;
            _progress = progress;
            _tasks = tasks;
            _clock = clock;
            _random = random;
            _analytics = analytics;
            _weights = config.segments.Select(segment => segment.weight).ToArray();
        }

        public WheelConfig Config => _config;
        public bool IsUnlocked => _progress.Level >= _config.unlockLevel;
        public int SecondsToFree => (int)Math.Max(0, _save.Data.wheelNextFreeUnix - _clock.Now);
        public bool IsFreeReady => IsUnlocked && SecondsToFree == 0;

        public int AdSpinsLeft =>
            Math.Max(0, _config.adSpinsPerDay - (_clock.Today > _save.Data.wheelAdDay ? 0 : _save.Data.wheelAdSpins));

        /// <summary>The segment the free spin landed on, -1 when it is not ready.</summary>
        public int SpinFree()
        {
            if (!IsFreeReady) return -1;

            _save.Data.wheelNextFreeUnix = _clock.Now + (long)(_config.freeEveryHours * 3600f);
            return Spin("free");
        }

        /// <summary>Call after the ad was watched. -1 when the day's spins are used up.</summary>
        public int SpinForAd()
        {
            if (!IsUnlocked || AdSpinsLeft == 0) return -1;

            var data = _save.Data;
            int today = _clock.Today;
            if (today > data.wheelAdDay)
            {
                data.wheelAdDay = today;
                data.wheelAdSpins = 0;
            }

            data.wheelAdSpins++;
            return Spin("ad");
        }

        private int Spin(string kind)
        {
            int index = _random.Pick(_weights);
            var reward = _config.segments[index].reward;
            _rewards.Grant("wheel", reward);
            _tasks.Add(DailyTaskKind.SpinWheel, 1);
            _analytics.TrackSafely("wheel_spin", ("kind", kind), ("segment", index), ("coins", reward.coins),
                ("chests", reward.chests));
            return index;
        }
    }
}
