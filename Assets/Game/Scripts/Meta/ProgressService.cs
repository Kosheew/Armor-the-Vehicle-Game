using System;
using ArmorRush.Gameplay;
using ArmorRush.Services;
using UnityEngine;

namespace ArmorRush.Meta
{
    public enum LevelDifficulty
    {
        Normal,
        Hard,
        SuperHard
    }

    /// <summary>Coins, level number and upgrades. Every change is saved at once.</summary>
    public class ProgressService
    {
        private readonly SaveService _save;
        private readonly MetaConfig _config;
        private readonly MetaClock _clock;

        public event Action Changed;
        public event Action UpgradeBought;

        public ProgressService(SaveService save, MetaConfig config, MetaClock clock)
        {
            _save = save;
            _config = config;
            _clock = clock;
        }

        public int Coins => _save.Data.coins;
        public int Level => _save.Data.level;
        public int ReviveCost => _config.reviveCost;

        /// <summary>The number of the current run on this level (set by <see cref="RegisterAttempt"/>), for analytics.</summary>
        public int Attempts => _save.Data.attempts;

        /// <summary>Counts a started run and returns its number on this level, starting from 1.</summary>
        public int RegisterAttempt(int level)
        {
            if (_save.Data.attemptsLevel != level)
            {
                _save.Data.attemptsLevel = level;
                _save.Data.attempts = 0;
            }

            _save.Data.attempts++;
            Commit();
            return _save.Data.attempts;
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0 || Coins < amount) return false;

            _save.Data.coins -= amount;
            Commit();
            return true;
        }

        /// <summary>
        /// What a boss win pays on top of the same win without the boss multiplier (before any rewarded double).
        /// Rounded like <see cref="FinishRun"/>, so it adds up to the paid total exactly.
        /// </summary>
        public int BossBonus(int level, int kills)
        {
            float win = _config.winReward + _config.winRewardPerLevel * (level - 1);
            float kill = kills * _config.coinsPerKill;
            float bonus = GetBonus(UpgradeType.CoinBonus);
            return Mathf.RoundToInt((kill + win * _config.bossRewardMul) * bonus) - Mathf.RoundToInt((kill + win) * bonus);
        }

        /// <summary>What a run pays, without paying it. <paramref name="share"/> is below one for a level played again.</summary>
        public int RunReward(int level, int kills, bool won, bool boss = false, float share = 1f)
        {
            float reward = kills * _config.coinsPerKill;
            if (won)
            {
                float win = _config.winReward + _config.winRewardPerLevel * (level - 1);
                reward += boss ? win * _config.bossRewardMul : win;
            }

            return Mathf.RoundToInt(reward * GetBonus(UpgradeType.CoinBonus) * share);
        }

        public int FinishRun(int level, int kills, bool won, bool boss = false, float share = 1f)
        {
            int paid = RunReward(level, kills, won, boss, share);
            if (won) _save.Data.level = Math.Max(_save.Data.level, level + 1);
            _save.Data.coins += paid;
            Commit();
            return paid;
        }

        public void AddCoins(int amount)
        {
            _save.Data.coins += Math.Max(0, amount);
            Commit();
        }

        public int GetUpgradeLevel(UpgradeType type)
        {
            var data = _save.Data;
            var car = data.FindCar(data.car);
            switch (type)
            {
                case UpgradeType.Armor: return car?.armor ?? data.armorLevel;
                case UpgradeType.Damage: return car?.damage ?? data.damageLevel;
                case UpgradeType.FireRate: return car?.fireRate ?? data.fireRateLevel;
                // The coin bonus belongs to the player: every car earns with it.
                default: return data.coinBonusLevel;
            }
        }

        public bool IsMaxed(UpgradeType type) => GetUpgradeLevel(type) >= Find(type).maxLevel;

        public float GetUpgradeProgress(UpgradeType type) => (float)GetUpgradeLevel(type) / Math.Max(1, Find(type).maxLevel);

        public int GetUpgradeCost(UpgradeType type)
        {
            var upgrade = Find(type);
            float cost = upgrade.baseCost * Mathf.Pow(upgrade.costGrowth, GetUpgradeLevel(type));
            bool extraCar = type != UpgradeType.CoinBonus && _save.Data.FindCar(_save.Data.car) != null;
            return Mathf.RoundToInt(extraCar ? cost * _config.extraCarCost : cost);
        }

        public float GetBonus(UpgradeType type, int extraLevels = 0)
        {
            return 1f + Find(type).bonusPerLevel * (GetUpgradeLevel(type) + extraLevels);
        }

        public bool TryUpgrade(UpgradeType type)
        {
            if (IsMaxed(type)) return false;

            int cost = GetUpgradeCost(type);
            if (Coins < cost) return false;

            _save.Data.coins -= cost;
            var car = _save.Data.FindCar(_save.Data.car);
            switch (type)
            {
                case UpgradeType.Armor when car != null: car.armor++; break;
                case UpgradeType.Damage when car != null: car.damage++; break;
                case UpgradeType.FireRate when car != null: car.fireRate++; break;
                case UpgradeType.Armor: _save.Data.armorLevel++; break;
                case UpgradeType.Damage: _save.Data.damageLevel++; break;
                case UpgradeType.FireRate: _save.Data.fireRateLevel++; break;
                default: _save.Data.coinBonusLevel++; break;
            }

            Commit();
            UpgradeBought?.Invoke();
            return true;
        }

        public static LevelDifficulty GetDifficulty(int level)
        {
            if (level % 10 == 0) return LevelDifficulty.SuperHard;
            return level % 5 == 0 ? LevelDifficulty.Hard : LevelDifficulty.Normal;
        }

        public bool CanClaimDaily => Today > _save.Data.lastDailyDay;

        public int[] DailyRewards => _config.dailyRewards;

        /// <summary>How many days of the strip are checked (today's too once it is claimed).</summary>
        public int DailyClaimedCount =>
            DailyGiftRules.ClaimedCount(Today, _save.Data.lastDailyDay, _save.Data.dailyStreak, _config.dailyRewards.Length);

        public int DailyReward =>
            _config.dailyRewards[DailyGiftRules.DayIndex(Today, _save.Data.lastDailyDay, _save.Data.dailyStreak,
                _config.dailyRewards.Length)];

        /// <summary>Takes today's gift; a watched ad gives it twice.</summary>
        public bool TryClaimDaily(int times = 1)
        {
            if (!CanClaimDaily) return false;

            int reward = DailyReward * times;
            _save.Data.dailyStreak = DailyGiftRules.StreakAfterClaim(Today, _save.Data.lastDailyDay, _save.Data.dailyStreak);
            _save.Data.lastDailyDay = Today;
            _save.Data.coins += reward;
            Commit();
            return true;
        }

        private int Today => _clock.Today;

        public RunModifiers BuildModifiers(int level)
        {
            int step = Math.Max(0, level - 1);
            var difficulty = GetDifficulty(level);
            if (difficulty == LevelDifficulty.Hard) step += 2;
            else if (difficulty == LevelDifficulty.SuperHard) step += 4;
            int curve = Math.Min(step, _config.enemyHealthSquaredSteps);
            return new RunModifiers
            {
                Level = level,
                CarHealth = GetBonus(UpgradeType.Armor),
                Damage = GetBonus(UpgradeType.Damage),
                FireRate = GetBonus(UpgradeType.FireRate),
                EnemyHealth = 1f + _config.enemyHealthPerLevel * step + _config.enemyHealthPerLevelSquared * curve * curve,
                EnemyDamage = 1f + _config.enemyDamagePerLevel * step,
                SpawnInterval = Mathf.Max(_config.minSpawnInterval, 1f - _config.spawnIntervalPerLevel * step)
            };
        }

        private MetaConfig.Upgrade Find(UpgradeType type)
        {
            foreach (var upgrade in _config.upgrades)
            {
                if (upgrade.type == type) return upgrade;
            }

            throw new InvalidOperationException($"MetaConfig has no upgrade {type}.");
        }

        private void Commit()
        {
            _save.Save();
            Changed?.Invoke();
        }
    }
}
