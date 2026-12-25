using ArmorRush.Services;

namespace ArmorRush.Meta
{
    /// <summary>Chests: earned by wins, bought or found in other rewards, and opened one at a time.</summary>
    public class ChestService
    {
        private readonly SaveService _save;
        private readonly ChestConfig _config;
        private readonly RewardService _rewards;
        private readonly ProgressService _progress;
        private readonly MetaRandom _random;
        private readonly IAnalytics _analytics;

        public ChestService(SaveService save, ChestConfig config, RewardService rewards, ProgressService progress,
            MetaRandom random, IAnalytics analytics)
        {
            _save = save;
            _config = config;
            _rewards = rewards;
            _progress = progress;
            _random = random;
            _analytics = analytics;
        }

        public ChestConfig Config => _config;
        public int Pending => _save.Data.chestsPending;
        public int Wins => _save.Data.chestWins;
        public int WinsNeeded => _save.Data.chestsEarned == 0 ? _config.firstWins : _config.nextWins;
        public bool CanOfferDouble => _progress.Level >= _config.doubleFromLevel;

        /// <summary>Counts a win. True when it filled the bar and a chest is waiting.</summary>
        public bool AddWin()
        {
            var data = _save.Data;
            data.chestWins++;
            bool full = data.chestWins >= WinsNeeded;
            _analytics.TrackSafely("chest_progress", ("wins", data.chestWins), ("needed", WinsNeeded));
            if (full)
            {
                data.chestWins = 0;
                data.chestsEarned++;
                data.chestsPending++;
            }

            _save.Save();
            return full;
        }

        /// <summary>Opens a waiting chest and pays it at once. Returns the coins, 0 when there is no chest.</summary>
        public int Open()
        {
            var data = _save.Data;
            if (data.chestsPending <= 0) return 0;

            int coins = _config.coins[_random.Pick(_config.weights)];
            data.chestsPending--;
            data.chestsOpened++;
            _rewards.Grant("chest", new Reward(coins));
            _analytics.TrackSafely("chest_open", ("coins", coins), ("opened", data.chestsOpened));
            return coins;
        }

        /// <summary>Pays the same coins once more after a watched ad.</summary>
        public void Double(int coins) => _rewards.Grant("chest_double", new Reward(coins));
    }
}
