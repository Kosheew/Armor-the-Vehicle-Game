using System;
using UnityEngine;

namespace ArmorRush.Services
{
    public static class AnalyticsExtensions
    {
        /// <summary>Analytics must never break the game: a failed event is a warning, not an exception.</summary>
        public static void TrackSafely(this IAnalytics analytics, string name, params (string key, object value)[] parameters)
        {
            try
            {
                analytics.Track(name, parameters);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Analytics] {name} was lost: {exception.Message}");
            }
        }
    }
}
