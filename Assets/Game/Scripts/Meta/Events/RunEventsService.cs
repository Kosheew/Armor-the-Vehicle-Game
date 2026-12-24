using System;
using System.Collections.Generic;
using ArmorRush.Gameplay;
using ArmorRush.Services;
using UnityEngine;

namespace ArmorRush.Meta
{
    /// <summary>
    /// The runs beside the levels. Daily Run: the road, the waves and the gifted perk are made of the number of the day, so the
    /// challenge stays the same until midnight. Boss Rush: the three bosses in a row on Saturday and Sunday. One prize each.
    /// </summary>
    public class RunEventsService
    {
        public const int DailyUnlock = 6;
        public const int RushUnlock = 15;

        private const int PerkStacks = 2;
        private const int LastWaves = 49;
        private const int EasiestTopWaves = 14;
        // Coprime with every small count, so neighbouring days differ.
        private const int DayStep = 7919;
        // Day 0 was a Wednesday.
        private const int Saturday = 3;
        private const int Sunday = 4;

        private static readonly Reward DailyPrize = new Reward(0, 1);
        private static readonly Reward RushCoins = new Reward(1500);

        private readonly SaveService _save;
        private readonly ProgressService _progress;
        private readonly LoadoutService _loadout;
        private readonly RankService _ranks;
        private readonly RewardService _rewards;
        private readonly MetaClock _clock;
        private readonly PerkCatalog _perks;
        private readonly BiomeCatalog _biomes;

        public RunEventsService(SaveService save, ProgressService progress, LoadoutService loadout, RankService ranks,
            RewardService rewards, MetaClock clock, PerkCatalog perks, BiomeCatalog biomes)
        {
            _save = save;
            _progress = progress;
            _loadout = loadout;
            _ranks = ranks;
            _rewards = rewards;
            _clock = clock;
            _perks = perks;
            _biomes = biomes;
        }

        public static int UnlockLevel(RunMode mode) => mode == RunMode.BossRush ? RushUnlock : DailyUnlock;

        /// <summary>It is on today, won or not.</summary>
        public bool IsRunning(RunMode mode) => mode == RunMode.Daily || _clock.Today % 7 is Saturday or Sunday;

        /// <summary>The prize is still there.</summary>
        public bool IsOpen(RunMode mode) => _progress.Level >= UnlockLevel(mode) && IsRunning(mode) &&
                                            DoneKey(mode) < Key(mode);

        /// <summary>Until the next challenge, or until the weekend is over.</summary>
        public int SecondsLeft(RunMode mode) => _clock.SecondsToMidnight +
                                                (mode == RunMode.BossRush && _clock.Today % 7 == Saturday ? MetaClock.DaySeconds : 0);

        public BiomeConfig Biome(RunMode mode) => _biomes.Get(BiomeLevel(mode));

        public PerkConfig PerkOfDay
        {
            get
            {
                int level = EventLevel();
                var fit = new List<PerkConfig>();
                foreach (var perk in _perks.Perks)
                {
                    if (perk != null && perk.UnlockLevel <= level && perk.Weapon == WeaponKind.Any) fit.Add(perk);
                }

                return fit[_clock.Today * DayStep % fit.Count];
            }
        }

        /// <summary>The rare paint a Boss Rush gives next; null when all are owned and it pays coins.</summary>
        public LoadoutItem NextPaint
        {
            get
            {
                foreach (var paint in _loadout.Config.paints)
                {
                    if (paint.unlockLevel > 1 && !_loadout.IsOwned(LoadoutKind.Paint, paint)) return paint;
                }

                return null;
            }
        }

        public string PrizeText(RunMode mode)
        {
            if (mode == RunMode.Daily) return "WIN CHEST + RANK POINTS";

            var paint = NextPaint;
            return paint != null ? $"RARE PAINT: {paint.title}" : $"+{RushCoins.coins} COINS";
        }

        /// <summary>The modifiers of an event run: the player's own car against his own level, on another road.</summary>
        public RunModifiers Build(RunMode mode)
        {
            int level = EventLevel();
            var run = _loadout.BuildModifiers(level);
            run.Mode = mode;
            run.EventKey = Key(mode);
            run.BiomeLevel = BiomeLevel(mode);
            if (mode == RunMode.BossRush)
            {
                int bossLevel = level / BossConstants.EveryLevels * BossConstants.EveryLevels;
                run.WaveLevel = Mathf.Clamp(bossLevel, RushUnlock, LastWaves + 1);
                return run;
            }

            run.WaveLevel = DailyWaves(_clock.Today, level);
            var perk = PerkOfDay;
            run.StartPerk = perk.Id;
            run.StartStacks = Math.Min(PerkStacks, perk.MaxStacks);
            return run;
        }

        /// <summary>Pays the prize of a won run once and says what it was; null when it was paid before.</summary>
        public string Win(RunModifiers run)
        {
            // The key comes from the start of the run: midnight may have passed since.
            if (DoneKey(run.Mode) >= run.EventKey) return null;

            string prize = PrizeText(run.Mode);
            if (run.Mode == RunMode.Daily)
            {
                _save.Data.dailyRunDone = run.EventKey;
                _rewards.Grant("daily_run", DailyPrize);
                _ranks.AddWin(false);
                return prize;
            }

            _save.Data.rushDone = run.EventKey;
            var paint = NextPaint;
            if (paint != null) _loadout.Grant(LoadoutKind.Paint, paint);
            else _rewards.Grant("boss_rush", RushCoins);
            return prize;
        }

        /// <summary>Waves without a boss, from the levels the player has seen and a little ahead of a beginner.</summary>
        public static int DailyWaves(int day, int level)
        {
            int span = Mathf.Clamp(level, EasiestTopWaves, LastWaves) - DailyUnlock + 1;
            int waves = DailyUnlock + day * DayStep % span;
            return waves % BossConstants.EveryLevels == 0 ? waves - 1 : waves;
        }

        private int BiomeLevel(RunMode mode) => 1 + BiomeCatalog.LevelsEach * (Key(mode) % _biomes.biomes.Length);

        // One prize per day, one per weekend.
        private int Key(RunMode mode) => mode == RunMode.BossRush ? (_clock.Today - Saturday) / 7 : _clock.Today;

        private int DoneKey(RunMode mode) => mode == RunMode.BossRush ? _save.Data.rushDone : _save.Data.dailyRunDone;

        // Frozen for the day: levels won in the meantime must not change the challenge. Boss levels are harder, so one below.
        private int EventLevel()
        {
            var data = _save.Data;
            if (data.eventDay != _clock.Today)
            {
                data.eventDay = _clock.Today;
                data.eventLevel = _progress.Level;
                _save.Save();
            }

            int level = Mathf.Max(DailyUnlock, data.eventLevel);
            return level % BossConstants.EveryLevels == 0 ? level - 1 : level;
        }
    }
}
