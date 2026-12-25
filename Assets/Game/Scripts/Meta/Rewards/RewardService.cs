using System;
using ArmorRush.Services;

namespace ArmorRush.Meta
{
    /// <summary>
    /// The only door for hub rewards. The caller first marks the reward as taken in the save data, then grants it:
    /// the mark and the reward are written by one save, before any animation, so a reward can neither be lost nor repeat.
    /// </summary>
    public class RewardService
    {
        private readonly SaveService _save;
        private readonly ProgressService _progress;
        private readonly IAnalytics _analytics;

        public RewardService(SaveService save, ProgressService progress, IAnalytics analytics)
        {
            _save = save;
            _progress = progress;
            _analytics = analytics;
        }

        public void Grant(string source, Reward reward)
        {
            _save.Data.chestsPending += Math.Max(0, reward.chests);
            _progress.AddCoins(reward.coins);
            _analytics.TrackSafely("reward_grant", ("source", source), ("coins", reward.coins), ("chests", reward.chests));
        }
    }
}
