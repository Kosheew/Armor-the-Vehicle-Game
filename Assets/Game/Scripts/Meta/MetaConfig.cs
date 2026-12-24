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
            public float costGrowth = 1.42f;
            public int maxLevel = 20;
            [Tooltip("Bonus per level, 0.1 = +10%")]
            public float bonusPerLevel = 0.1f;
        }

        [Header("Level difficulty, growth per level after the first")]
        public float enemyHealthPerLevel = 0.06f;
        public float enemyDamagePerLevel = 0.03f;
        public float spawnIntervalPerLevel = 0.025f;
        [Tooltip("The spawn interval multiplier never drops below this")]
        public float minSpawnInterval = 0.6f;

        [Header("Economy")]
        public int coinsPerKill = 2;
        public int winReward = 70;
        public int winRewardPerLevel = 12;
        public int reviveCost = 100;
        [Tooltip("Boss levels: the win part of the reward is multiplied by this")]
        public float bossRewardMul = 1.5f;

        [Header("Daily reward, one entry per day of the streak; the last one repeats")]
        public int[] dailyRewards = { 80, 120, 160, 200, 260, 340, 500 };

        [Tooltip("Upgrades of every car after the first cost this many times more")]
        public float extraCarCost = 1.5f;

        public Upgrade[] upgrades =
        {
            new Upgrade { type = UpgradeType.Armor, baseCost = 50, bonusPerLevel = 0.15f },
            new Upgrade { type = UpgradeType.Damage, baseCost = 60, bonusPerLevel = 0.15f },
            new Upgrade { type = UpgradeType.FireRate, baseCost = 80, bonusPerLevel = 0.08f },
            new Upgrade { type = UpgradeType.CoinBonus, baseCost = 120, bonusPerLevel = 0.1f }
        };
    }
}
