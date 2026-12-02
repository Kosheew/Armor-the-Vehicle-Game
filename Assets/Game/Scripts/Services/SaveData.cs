using System;

namespace ArmorRush.Services
{
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int coins;
        public int level = 1;
        /// <summary>Runs started on <see cref="attemptsLevel"/>.</summary>
        public int attempts;
        public int attemptsLevel;
        public int armorLevel;
        public int damageLevel;
        public int fireRateLevel;
        public int coinBonusLevel;
        public int lastDailyDay;
        public int dailyStreak;
        public bool sound = true;
        public bool music = true;
        public bool vibration = true;
    }
}
