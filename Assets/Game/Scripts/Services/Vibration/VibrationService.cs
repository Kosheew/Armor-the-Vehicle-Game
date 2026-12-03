using System;
using UnityEngine;

namespace ArmorRush.Services
{
    /// <summary>
    /// Plays a pattern per moment. A strong pattern absorbs the taps that arrive while it lasts, and quick
    /// repeats of a tap are dropped so a burst of kills does not turn into one long buzz.
    /// </summary>
    public class VibrationService : IVibrationService
    {
        private readonly SaveService _save;
        private readonly float[] _lastPlayed = new float[32];
        private float _strongUntil;

        public VibrationService(SaveService save) => _save = save;

        public bool Enabled
        {
            get => _save.Data.vibration;
            set
            {
                _save.Data.vibration = value;
                _save.Save();
                if (!value) NativeHaptics.Stop();
            }
        }

        public void Play(VibrationId id)
        {
            if (id == VibrationId.None || !Enabled) return;

            var pattern = VibrationPatterns.Get(id);
            float now = Time.unscaledTime;
            int index = (int)id;

            if (!pattern.Strong && now < _strongUntil) return;
            if (_lastPlayed[index] > 0f && now - _lastPlayed[index] < pattern.MinInterval) return;
            _lastPlayed[index] = now;
            if (pattern.Strong) _strongUntil = now + pattern.Seconds;

            try
            {
                NativeHaptics.Play(pattern);
            }
            catch (Exception exception)
            {
                // A haptic must never break the moment that asked for it.
                Debug.LogWarning($"[Vibration] {id}: {exception.Message}");
            }
        }
    }
}
