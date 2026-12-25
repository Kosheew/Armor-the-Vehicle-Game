using System;
using UnityEngine;

namespace ArmorRush.Meta
{
    public enum UpgradeType
    {
        Armor,
        Damage,
        FireRate,
        CoinBonus
    }

    [CreateAssetMenu(fileName = "MetaConfig", menuName = "Settings/MetaConfig")]
    public class MetaConfig : ScriptableObject
    {
        [Serializable]
        public class Upgrade
        {
            public UpgradeType type;
            public int baseCost = 50;
            public float costGrowth = 1.18f;
            public int maxLevel = 20;
            [Tooltip("Bonus per level, 0.1 = +10%")]
            public float bonusPerLevel = 0.1f;
        }

        [Header("Level difficulty, growth per level after the first")]
        public float enemyHealthPerLevel = 0.06f;
        [Tooltip("Added on top as the square of the level steps: upgrades multiply each other, a straight line falls behind")]
        public float enemyHealthPerLevelSquared = 0.002f;
        [Tooltip("The square stops growing here, about where the upgrades run out")]
        public int enemyHealthSquaredSteps = 32;
        public float enemyDamagePerLevel = 0.03f;
        public float spawnIntervalPerLevel = 0.025f;
        [Tooltip("The spawn interval multiplier never drops below this")]
        public float minSpawnInterval = 0.6f;

        [Header("Economy")]
        public int coinsPerKill = 3;
        public int winReward = 80;
        public int winRewardPerLevel = 10;
        public int reviveCost = 100;
        [Tooltip("Boss levels: the win part of the reward is multiplied by this")]
        public float bossRewardMul = 1.5f;

        [Header("Daily reward, one entry per day of the streak; the last one repeats")]
        public int[] dailyRewards = { 80, 120, 160, 200, 260, 340, 500 };

        [Tooltip("Upgrades of every car after the first cost this many times more")]
        public float extraCarCost = 1.5f;

        public Upgrade[] upgrades =
        {
            new Upgrade { type = UpgradeType.Armor, baseCost = 40, bonusPerLevel = 0.15f },
            new Upgrade { type = UpgradeType.Damage, baseCost = 50, bonusPerLevel = 0.15f },
            new Upgrade { type = UpgradeType.FireRate, baseCost = 70, bonusPerLevel = 0.08f },
            new Upgrade { type = UpgradeType.CoinBonus, baseCost = 100, bonusPerLevel = 0.1f }
        };
    }
}
