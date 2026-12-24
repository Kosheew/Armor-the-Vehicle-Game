using System;
using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>A part every car grows when all its upgrades together reach this level.</summary>
    [Serializable]
    public class KitStage
    {
        public int fromTotalLevel;
        public GameObject part;
    }
}
