using System.Collections.Generic;
using ArmorRush.Services;

namespace ArmorRush.Meta
{
    /// <summary>Rank points that only grow, a reward for every new tier, and a weekly table against computer drivers.</summary>
    public class RankService
    {
        private readonly SaveService _save;
        private readonly RankConfig _config;
        private readonly RewardService _rewards;
        private readonly ProgressService _progress;
        private readonly MetaClock _clock;
        private readonly IAnalytics _analytics;

        public RankService(SaveService save, RankConfig config, RewardService rewards, ProgressService progress,
            MetaClock clock, IAnalytics analytics)
        {
            _save = save;
            _config = config;
            _rewards = rewards;
            _progress = progress;
            _clock = clock;
            _analytics = analytics;
        }

        public RankConfig Config => _config;
        public bool IsUnlocked => _progress.Level >= _config.unlockLevel;
        public int Points => _save.Data.rankPoints;
        public int Tier => RankRules.Tier(_config.tiers, Points);
        public RankTier Current => _config.tiers[Tier];

        /// <summary>Null at the last tier.</summary>
        public RankTier Next => Tier + 1 < _config.tiers.Length ? _config.tiers[Tier + 1] : null;

        public int SecondsToWeekEnd =>
            (RankRules.DaysToNextWeek(_clock.Today) - 1) * MetaClock.DaySeconds + _clock.SecondsToMidnight;

        /// <summary>A reached tier the player has not been congratulated on yet, -1 when there is none.</summary>
        public int UnseenTier => _save.Data.rankTierShown < _save.Data.rankTierPaid ? _save.Data.rankTierShown + 1 : -1;

        public void MarkTierSeen()
        {
            if (UnseenTier < 0) return;

            _save.Data.rankTierShown++;
            _save.Save();
        }

        /// <summary>Points for a win; a new tier is paid at once. Returns the points added.</summary>
        public int AddWin(bool boss)
        {
            if (!IsUnlocked) return 0;

            var data = _save.Data;
            int points = boss ? _config.bossPoints : _config.winPoints;
            StartWeek();
            data.rankPoints += points;
            data.leaguePoints += points;

            int coins = 0;
            while (data.rankTierPaid < Tier)
            {
                data.rankTierPaid++;
                coins += _config.tiers[data.rankTierPaid].coins;
                _analytics.TrackSafely("rank_up", ("tier", data.rankTierPaid));
            }

            if (coins > 0) _rewards.Grant("rank_up", new Reward(coins));
            else _save.Save();
            return points;
        }

        /// <summary>This week's table, best first.</summary>
        public List<LeagueRow> BuildTable()
        {
            StartWeek();
            int week = _save.Data.leagueWeek;
            float progress = 1f - (float)SecondsToWeekEnd / (7 * MetaClock.DaySeconds);
            var rows = new List<LeagueRow>
                { new LeagueRow { Name = "You", Points = _save.Data.leaguePoints, Bot = -1 } };
            int count = _config.botNames.Length;
            for (int i = 0; i < count; i++)
            {
                rows.Add(new LeagueRow
                {
                    Name = _config.botNames[i],
                    Points = RankRules.BotPoints(week, i, count, _config.botWeekMin, _config.botWeekMax, progress),
                    Bot = i
                });
            }

            rows.Sort(RankRules.Compare);
            return rows;
        }

        private void StartWeek()
        {
            int week = RankRules.Week(_clock.Today);
            if (week <= _save.Data.leagueWeek) return;

            _save.Data.leagueWeek = week;
            _save.Data.leaguePoints = 0;
        }
    }
}
