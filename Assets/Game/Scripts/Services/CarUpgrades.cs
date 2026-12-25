using System;

namespace ArmorRush.Services
{
    /// <summary>Upgrade levels of a car bought in the garage.</summary>
    [Serializable]
    public class CarUpgrades
    {
        public string id;
        public int armor;
        public int damage;
        public int fireRate;
    }
}
