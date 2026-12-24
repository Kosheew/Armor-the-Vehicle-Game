using System;
using UnityEngine;

namespace ArmorRush.Meta
{
    [Serializable]
    public class RankTier
    {
        public string name;
        public int points;
        [Tooltip("Coins paid once when the tier is reached")]
        public int coins;
    }
}
