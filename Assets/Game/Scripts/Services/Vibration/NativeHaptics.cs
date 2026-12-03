using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace ArmorRush.Services
{
    /// <summary>
    /// Android: VibrationEffect objects built once, labelled as media vibration so a phone with touch feedback
    /// switched off still plays them. iOS: Core Haptics transients, Taptic where that is missing. Editor: silent.
    /// </summary>
    internal static class NativeHaptics
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private static readonly Dictionary<VibrationPattern, AndroidJavaObject> Effects =
            new Dictionary<VibrationPattern, AndroidJavaObject>();
        private static AndroidJavaObject _vibrator;
        private static AndroidJavaObject _attributes;
        private static bool _ready, _failed, _amplitude;
        private static int _sdk;

        public static void Play(VibrationPattern pattern)
        {
            Init();
            if (!_ready) return;

            // Old devices only know "buzz for so long"; Handheld.Vibrate also makes Unity add the permission.
            if (_sdk < 26)
            {
                if (pattern.Strong) Handheld.Vibrate();
                return;
            }

            if (!Effects.TryGetValue(pattern, out var effect))
            {
                using var effects = new AndroidJavaClass("android.os.VibrationEffect");
                effect = _amplitude
                    ? effects.CallStatic<AndroidJavaObject>("createWaveform", pattern.Timings, pattern.Amplitudes, -1)
                    : effects.CallStatic<AndroidJavaObject>("createWaveform", pattern.Timings, -1);
                Effects.Add(pattern, effect);
            }

            Vibrate(effect);
        }

        public static void Stop()
        {
            if (_ready) _vibrator.Call("cancel");
        }

        private static void Vibrate(AndroidJavaObject effect)
        {
            if (_attributes == null)
            {
                _vibrator.Call("vibrate", effect);
                return;
            }

            try
            {
                _vibrator.Call("vibrate", effect, _attributes);
            }
            catch (Exception)
            {
                _attributes = null;
                _vibrator.Call("vibrate", effect);
            }
        }

        private static void Init()
        {
            if (_ready || _failed) return;

            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION")) _sdk = version.GetStatic<int>("SDK_INT");
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                if (_sdk >= 31)
                {
                    using var manager = activity.Call<AndroidJavaObject>("getSystemService", "vibrator_manager");
                    _vibrator = manager.Call<AndroidJavaObject>("getDefaultVibrator");
                }
                else _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");

                _amplitude = _sdk >= 26 && _vibrator.Call<bool>("hasAmplitudeControl");
                BuildAttributes();
                _ready = true;
            }
            catch (Exception exception)
            {
                _failed = true;
                Debug.LogWarning($"[Vibration] Android vibrator unavailable: {exception.Message}");
            }
        }

        private static void BuildAttributes()
        {
            try
            {
                if (_sdk >= 33)
                {
                    using var attributes = new AndroidJavaClass("android.os.VibrationAttributes");
                    _attributes = attributes.CallStatic<AndroidJavaObject>("createForUsage", 19); // USAGE_MEDIA
                }
                else if (_sdk >= 26)
                {
                    using var builder = new AndroidJavaObject("android.media.AudioAttributes$Builder");
                    builder.Call<AndroidJavaObject>("setUsage", 14).Dispose(); // USAGE_GAME
                    builder.Call<AndroidJavaObject>("setContentType", 4).Dispose(); // CONTENT_TYPE_SONIFICATION
                    _attributes = builder.Call<AndroidJavaObject>("build");
                }
            }
            catch (Exception exception)
            {
                _attributes = null;
                Debug.LogWarning($"[Vibration] Attributes unavailable: {exception.Message}");
            }
        }
#elif UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int ArmorRushHapticsAvailable();
        [DllImport("__Internal")] private static extern void ArmorRushHapticsTransient(float intensity, float sharpness);
        [DllImport("__Internal")] private static extern void ArmorRushHapticsPair(float first, float second, float gap, float sharpness);
        [DllImport("__Internal")] private static extern void ArmorRushHapticsStop();

        public static void Play(VibrationPattern pattern)
        {
            if (ArmorRushHapticsAvailable() == 1)
            {
                // A single pulse is one transient; a pattern is felt as its first and strongest beats.
                float first = pattern.Amplitudes[1] / 255f;
                if (pattern.Timings.Length < 4) ArmorRushHapticsTransient(first, 0.6f);
                else
                {
                    int last = pattern.Timings.Length - 1;
                    long gap = 0;
                    for (int i = 1; i < last; i++) gap += pattern.Timings[i];
                    ArmorRushHapticsPair(first, pattern.Amplitudes[last] / 255f, gap / 1000f, 0.5f);
                }

                return;
            }

            switch (pattern.Fallback)
            {
                case ImpactStyle.Selection: Taptic.Selection(); break;
                case ImpactStyle.Light: Taptic.Light(); break;
                case ImpactStyle.Medium: Taptic.Medium(); break;
                case ImpactStyle.Heavy: Taptic.Heavy(); break;
                case ImpactStyle.Success: Taptic.Success(); break;
                default: Taptic.Failure(); break;
            }
        }

        public static void Stop()
        {
            if (ArmorRushHapticsAvailable() == 1) ArmorRushHapticsStop();
        }
#else
        public static void Play(VibrationPattern pattern) { }

        public static void Stop() { }
#endif
    }
}
