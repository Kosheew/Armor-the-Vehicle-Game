using System;
using ArmorRush.Services;

namespace ArmorRush.Meta
{
    /// <summary>
    /// The season pass. A season starts for the player when the pass unlocks, so nobody buys the last day of one.
    /// When it ends, rewards that were reached but not taken are paid at once and a new season begins.
    /// </summary>
    public class SeasonPassService
    {
        private readonly SaveService _save;
        private readonly PassConfig _config;
        private readonly RewardService _rewards;
        private readonly ProgressService _progress;
        private readonly MetaClock _clock;
        private readonly IAnalytics _analytics;

        public SeasonPassService(SaveService save, PassConfig config, RewardService rewards, ProgressService progress,
            MetaClock clock, IAnalytics analytics)
        {
            _save = save;
            _config = config;
            _rewards = rewards;
            _progress = progress;
            _clock = clock;
            _analytics = analytics;
        }

        public PassConfig Config => _config;
        public bool IsUnlocked => _progress.Level >= _config.unlockLevel;
        public int Points => _save.Data.passSp;
        public bool HasPremium => _save.Data.passPremiumOwned;
        public int Tier => PassRules.Tier(Points, _config.pointsPerTier, _config.TierCount);
        public int PointsInTier => Tier >= _config.TierCount ? _config.pointsPerTier : Points % _config.pointsPerTier;
        public int DaysLeft => Math.Max(0, _save.Data.passStartDay + _config.seasonDays - _clock.Today);

        /// <summary>What the last finished season paid by itself; the pass screen shows it once.</summary>
        public Reward LastPayout { get; private set; }

        public int AdsLeft =>
            Math.Max(0, _config.adsPerDay - (_clock.Today > _save.Data.passAdDay ? 0 : _save.Data.passAdToday));

        /// <summary>Rewards waiting for a tap.</summary>
        public int ReadyCount
        {
            get
            {
                if (!IsUnlocked) return 0;

                int count = 0;
                for (int tier = 1; tier <= Tier; tier++)
                {
                    if (CanClaim(tier, false)) count++;
                    if (CanClaim(tier, true)) count++;
                }

                return count;
            }
        }

        /// <summary>Starts the first season or replaces a finished one. Call before the pass is shown or gets points.</summary>
        public void Refresh()
        {
            if (!IsUnlocked) return;

            var data = _save.Data;
            if (data.passSeason > 0 && DaysLeft > 0) return;

            var owed = PassRules.Unclaimed(_config.free, data.passClaimedFree, Tier);
            if (HasPremium) owed += PassRules.Unclaimed(_config.premium, data.passClaimedPremium, Tier);

            data.passSeason++;
            data.passStartDay = _clock.Today;
            data.passSp = 0;
            data.passClaimedFree = 0;
            data.passClaimedPremium = 0;
            data.passPremiumOwned = false;
            LastPayout = owed;
            if (owed.IsEmpty) _save.Save();
            else _rewards.Grant("pass_season_end", owed);
        }

        public void ClearLastPayout() => LastPayout = new Reward();

        /// <summary>Points for a won run. Returns what was added.</summary>
        public int AddWinPoints(bool boss, bool firstThreeStars, bool replay)
        {
            int points = replay ? 0 : boss ? _config.bossPoints : _config.winPoints;
            return AddPoints(points + (firstThreeStars ? _config.threeStarPoints : 0), "run");
        }

        public int AddTaskPoints(bool allDone) =>
            AddPoints(_config.taskPoints + (allDone ? _config.allTasksPoints : 0), "task");

        /// <summary>Call after the ad was watched.</summary>
        public int AddAdPoints()
        {
            if (AdsLeft == 0) return 0;

            var data = _save.Data;
            int today = _clock.Today;
            if (today > data.passAdDay)
            {
                data.passAdDay = today;
                data.passAdToday = 0;
            }

            data.passAdToday++;
            return AddPoints(_config.adPoints, "ad");
        }

        public bool IsClaimed(int tier, bool premium) =>
            PassRules.IsClaimed(premium ? _save.Data.passClaimedPremium : _save.Data.passClaimedFree, tier);

        public bool CanClaim(int tier, bool premium) =>
            tier >= 1 && tier <= Tier && (!premium || HasPremium) && !IsClaimed(tier, premium);

        public Reward RewardOf(int tier, bool premium) => (premium ? _config.premium : _config.free)[tier - 1];

        public Reward Claim(int tier, bool premium)
        {
            // The season may have ended while the screen was open: then the rollover has paid this reward.
            Refresh();
            if (!CanClaim(tier, premium)) return new Reward();

            var data = _save.Data;
            if (premium) data.passClaimedPremium = PassRules.WithClaimed(data.passClaimedPremium, tier);
            else data.passClaimedFree = PassRules.WithClaimed(data.passClaimedFree, tier);

            var reward = RewardOf(tier, premium);
            _rewards.Grant(premium ? "pass_premium" : "pass_free", reward);
            _analytics.TrackSafely("pass_tier_claim", ("tier", tier), ("premium", premium));
            return reward;
        }

        /// <summary>Opens the premium track. Only a confirmed purchase may call it; the caller saves.</summary>
        public void GivePremium()
        {
            Refresh();
            _save.Data.passPremiumOwned = true;
        }

        private int AddPoints(int points, string source)
        {
            if (!IsUnlocked || points <= 0) return 0;

            Refresh();
            _save.Data.passSp += points;
            _save.Save();
            _analytics.TrackSafely("pass_sp_gain", ("points", points), ("source", source), ("tier", Tier));
            return points;
        }
    }
}
