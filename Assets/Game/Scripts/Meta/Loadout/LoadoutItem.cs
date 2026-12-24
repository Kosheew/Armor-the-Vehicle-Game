using System;
using UnityEngine;

namespace ArmorRush.Meta
{
    /// <summary>Something bought once for coins and then put on in the garage.</summary>
    [Serializable]
    public class LoadoutItem
    {
        [Tooltip("Kept in saves. Never rename a shipped id")]
        public string id;
        public string title;
        public string text;
        public Sprite icon;
        [Min(0)] public int cost;
        [Min(1)] public int unlockLevel = 1;
    }
}
