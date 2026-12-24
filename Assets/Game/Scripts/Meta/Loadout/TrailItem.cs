using System;
using UnityEngine;

namespace ArmorRush.Meta
{
    /// <summary>The colour of the bullet trails.</summary>
    [Serializable]
    public class TrailItem : LoadoutItem
    {
        public Color head = Color.white;
        public Color tail = Color.white;
    }
}
