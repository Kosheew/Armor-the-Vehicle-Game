using System;
using ArmorRush.Services;

namespace ArmorRush.Meta
{
    /// <summary>The one-time starter pack. Its timer is a saved moment: it is never restarted and the pack never returns.</summary>
    public class StarterOfferService
    {
        private readonly SaveService _save;
        private readonly ShopConfig _config;
        private readonly ProgressService _progress;
        private readonly MetaClock _clock;
        private readonly IAnalytics _analytics;

        private bool _shownThisLaunch;

        public StarterOfferService(SaveService save, ShopConfig config, ProgressService progress, MetaClock clock,
            IAnalytics analytics)
        {
            _save = save;
            _config = config;
            _progress = progress;
            _clock = clock;
            _analytics = analytics;
        }

        public StarterOfferState State => (StarterOfferState)_save.Data.starterState;
        public bool IsActive => State == StarterOfferState.Active && SecondsLeft > 0;
        public int SecondsLeft => (int)Math.Max(0, _save.Data.starterEndUnix - _clock.Now);

        /// <summary>It may open by itself: once per launch and a few times ever.</summary>
        public bool ShouldAutoShow =>
            IsActive && !_shownThisLaunch && _save.Data.starterShownCount < _config.starterAutoShows;

        /// <summary>Starts the offer when its level is reached and ends it when the time is up.</summary>
        public void Refresh()
        {
            if (State == StarterOfferState.NotOffered && _progress.Level >= _config.starterLevel)
            {
                _save.Data.starterEndUnix = _clock.Now + (long)(_config.starterHours * 3600f);
                ChangeState(StarterOfferState.Active);
            }
            else if (State == StarterOfferState.Active && SecondsLeft == 0)
            {
                ChangeState(StarterOfferState.Expired);
                _analytics.TrackSafely("offer_expired", ("offer", ShopConfig.StarterId));
            }
        }

        public void MarkAutoShown()
        {
            _shownThisLaunch = true;
            _save.Data.starterShownCount++;
            _save.Save();
        }

        /// <summary>Only a confirmed purchase may call it.</summary>
        public void MarkPurchased() => _save.Data.starterState = (int)StarterOfferState.Purchased;

        private void ChangeState(StarterOfferState state)
        {
            _save.Data.starterState = (int)state;
            _save.Save();
        }
    }
}
