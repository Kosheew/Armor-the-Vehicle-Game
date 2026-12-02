using UnityEngine;

namespace ArmorRush.Core
{
    public static class GameLog
    {
        public static void Log(string tag, string message) => Debug.Log($"[{tag}] {message}");

        public static void Warning(string tag, string message) => Debug.LogWarning($"[{tag}] {message}");

        public static void Error(string tag, string message) => Debug.LogError($"[{tag}] {message}");
    }
}
