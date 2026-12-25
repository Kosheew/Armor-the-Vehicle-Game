using System;
using ArmorRush.Gameplay;
using ArmorRush.Services;
using UnityEngine;

namespace ArmorRush.Meta
{
    /// <summary>
    /// The tutorial markers. Each step is reported to analytics once per install: the flag is a bit of
    /// <see cref="SaveData.ftueSteps"/>, saved at once.
    /// </summary>
    public class FtueService
    {
        private readonly SaveService _save;
        private readonly IAnalytics _analytics;

        public FtueService(SaveService save, IAnalytics analytics)
        {
            _save = save;
            _analytics = analytics;

            if (_save.Data.firstOpenUnix > 0) return;

            _save.Data.firstOpenUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            _save.Save();
        }

        public bool IsDone(FtueStep step) => (_save.Data.ftueSteps & Bit(step)) != 0;

        /// <summary>Marks the step and reports it. Returns false when it was done before.</summary>
        public bool Complete(FtueStep step, int level)
        {
            if (IsDone(step)) return false;

            _save.Data.ftueSteps |= Bit(step);
            _save.Save();

            // Analytics must never break the game.
            try
            {
                int sinceOpen = (int)Math.Max(0, DateTimeOffset.UtcNow.ToUnixTimeSeconds() - _save.Data.firstOpenUnix);
                _analytics.Track("tutorial_step", ("step_id", FtueStepIds.Of(step)), ("step_index", (int)step + 1),
                    ("level", level), ("since_open_s", sinceOpen));
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Analytics] tutorial_step was lost: {exception.Message}");
            }

            return true;
        }

        private static int Bit(FtueStep step) => 1 << (int)step;
    }
}
