using System;

namespace ArmorRush.Meta
{
    /// <summary>A car with its passives: multipliers over the first car.</summary>
    [Serializable]
    public class CarItem : LoadoutItem
    {
        public float armor = 1f;
        public float damage = 1f;
        public float fireRate = 1f;
        public float bossDamage = 1f;
    }
}
