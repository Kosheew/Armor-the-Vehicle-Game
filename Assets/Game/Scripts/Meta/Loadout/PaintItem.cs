using System;
using UnityEngine;

namespace ArmorRush.Meta
{
    /// <summary>A paint job. Without a material the car keeps the paint its upgrades bring.</summary>
    [Serializable]
    public class PaintItem : LoadoutItem
    {
        public Material material;
        public Color color = Color.white;
    }
}
