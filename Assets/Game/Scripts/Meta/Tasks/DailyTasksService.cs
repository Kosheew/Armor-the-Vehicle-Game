using System;
using System.Collections.Generic;
using ArmorRush.Services;

namespace ArmorRush.Meta
{
    /// <summary>Three tasks a day: progress from play, a claim each, a bonus for all of them, new ones at local midnight.</summary>
    public class DailyTasksService
    {
        private readonly SaveService _save;
        private readonly DailyTasksConfig _config;
        private readonly RewardService _rewards;
        private readonly ProgressService _progress;
        private readonly SeasonPassService _pass;
        private readonly MetaClock _clock;
        private readonly IAnalytics _analytics;

        public DailyTasksService(SaveService save, DailyTasksConfig config, RewardService rewards, ProgressService progress,
            SeasonPassService pass, MetaClock clock, IAnalytics analytics)
        {
            _save = save;
            _config = config;
            _rewards = rewards;
            _progress = progress;
            _pass = pass;
            _clock = clock;
            _analytics = analytics;
            _progress.UpgradeBought += () => Add(DailyTaskKind.BuyUpgrades, 1);
        }

        public DailyTasksConfig Config => _config;
        public bool IsUnlocked => _progress.Level >= _config.unlockLevel;
        public int SecondsToReset => _clock.SecondsToMidnight;
        public bool IsBonusClaimed => _save.Data.tasksBonusClaimed;

        /// <summary>Today's tasks; empty until the feature is unlocked.</summary>
        public IReadOnlyList<DailyTaskState> Today
        {
            get
            {
                Refresh();
                return _save.Data.tasks;
            }
        }

        public int ClaimedCount
        {
            get
            {
                int count = 0;
                foreach (var task in Today) count += task.claimed ? 1 : 0;
                return count;
            }
        }

        public bool IsBonusReady => Today.Count > 0 && !IsBonusClaimed && ClaimedCount == Today.Count;

        /// <summary>Rewards waiting for a tap: the badge on the menu button.</summary>
        public int ReadyCount
        {
            get
            {
                int count = IsBonusReady ? 1 : 0;
                foreach (var task in Today) count += CanClaim(task) ? 1 : 0;
                return count;
            }
        }

        public DailyTaskDefinition Find(string id) => Array.Find(_config.pool, task => task.id == id);

        public bool IsDone(DailyTaskState task) => task.progress >= Find(task.id).goal;

        public bool CanClaim(DailyTaskState task) => !task.claimed && IsDone(task);

        public void Add(DailyTaskKind kind, int amount)
        {
            if (amount <= 0 || !IsUnlocked) return;

            bool changed = false;
            foreach (var task in Today)
            {
                var definition = Find(task.id);
                if (definition.kind != kind || task.progress >= definition.goal) continue;

                task.progress = Math.Min(definition.goal, task.progress + amount);
                changed = true;
                if (task.progress == definition.goal) _analytics.TrackSafely("daily_task_complete", ("id", task.id));
            }

            if (changed) _save.Save();
        }

        /// <summary>The coins of a finished task, 0 when there is nothing to take.</summary>
        public int Claim(int index)
        {
            var tasks = Today;
            if (index < 0 || index >= tasks.Count || !CanClaim(tasks[index])) return 0;

            var definition = Find(tasks[index].id);
            tasks[index].claimed = true;
            _pass.AddTaskPoints(ClaimedCount == tasks.Count);
            _rewards.Grant("daily_task", new Reward(definition.coins));
            _analytics.TrackSafely("daily_task_claim", ("id", definition.id), ("coins", definition.coins));
            return definition.coins;
        }

        public int ClaimBonus()
        {
            if (!IsBonusReady) return 0;

            _save.Data.tasksBonusClaimed = true;
            _rewards.Grant("daily_task_bonus", new Reward(_config.allDoneCoins));
            _analytics.TrackSafely("daily_task_claim", ("id", "all"), ("coins", _config.allDoneCoins));
            return _config.allDoneCoins;
        }

        private void Refresh()
        {
            var data = _save.Data;
            if (!IsUnlocked) return;

            int today = _clock.Today;
            // A task dropped from the config would break the list, so the day is dealt again.
            bool broken = data.tasks.Exists(task => Find(task.id) == null);
            if (today <= data.tasksDay && data.tasks.Count > 0 && !broken) return;

            data.tasksDay = today;
            data.tasksBonusClaimed = false;
            data.tasks.Clear();
            foreach (var task in DailyTaskRules.Pick(_config.pool, today, _progress.Level, _config.perDay))
                data.tasks.Add(new DailyTaskState { id = task.id });
            _save.Save();
        }
    }
}
