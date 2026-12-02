using System;
using UnityEngine;

namespace ArmorRush.Services
{
    public enum HapticId
    {
        Selection,
        Light,
        Heavy,
        Success,
        Failure
    }

    /// <summary>Short native vibrations on Android; on iOS only the strong moments buzz.</summary>
    public class HapticsService
    {
        private const float MinInterval = 0.08f;

        private readonly SaveService _save;
        private float _lastPlayed;

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _vibrator;
        private int _sdk;
#endif

        public HapticsService(SaveService save)
        {
            _save = save;

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                _sdk = version.GetStatic<int>("SDK_INT");
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Haptics] Vibrator unavailable: {e.Message}");
            }
#endif
        }

        public bool Enabled
        {
            get => _save.Data.vibration;
            set { _save.Data.vibration = value; _save.Save(); }
        }

        public void Play(HapticId id)
        {
            if (!Enabled) return;

            bool strong = id == HapticId.Heavy || id == HapticId.Success || id == HapticId.Failure;
            if (!strong && Time.unscaledTime - _lastPlayed < MinInterval) return;
            _lastPlayed = Time.unscaledTime;

            try
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                Vibrate(id);
#elif UNITY_IOS && !UNITY_EDITOR
                if (strong) Handheld.Vibrate();
#endif
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Haptics] {e.Message}");
            }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void Vibrate(HapticId id)
        {
            if (_vibrator == null) return;

            long ms;
            int amplitude;
            switch (id)
            {
                case HapticId.Selection: ms = 10; amplitude = 60; break;
                case HapticId.Light: ms = 20; amplitude = 100; break;
                case HapticId.Success: ms = 80; amplitude = 180; break;
                case HapticId.Failure: ms = 150; amplitude = 200; break;
                default: ms = 220; amplitude = 255; break;
            }

            if (_sdk >= 26)
            {
                using var effects = new AndroidJavaClass("android.os.VibrationEffect");
                using var effect = effects.CallStatic<AndroidJavaObject>("createOneShot", ms, amplitude);
                _vibrator.Call("vibrate", effect);
            }
            else
            {
                // Also makes Unity add the VIBRATE permission to the manifest.
                Handheld.Vibrate();
            }
        }
#endif
    }
}
