using System;
using ArmorRush.Core;
using ArmorRush.Meta;
using ArmorRush.Services;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace ArmorRush.Gameplay
{
    public enum GameState
    {
        Menu,
        Playing,
        Paused,
        OutOfArmor,
        Won
    }

    /// <summary>The rules of one run: state changes, rewards and the revive offer.</summary>
    public class GameSession : IUpdatable
    {
        private const float DeathDelay = 1.2f;
        private const float BossFallDelay = 1.8f;
        private const float ReviveClearRadius = 35f;
        private const float ReviveHealth = 0.5f;

        private readonly TimerModel _timer;
        private readonly EnemyManager _enemies;
        private readonly Car _car;
        private readonly RunStats _stats;
        private readonly ProgressService _progress;
        private readonly ISoundService _sound;
        private readonly IVibrationService _vibration;
        private readonly PerkService _perks;
        private readonly BossRun _boss;
        private readonly FtueService _ftue;

        private readonly IRewardedAds _ads;
        private readonly IAnalytics _analytics;
        private readonly RunMetaService _meta;
        private readonly RunModifiers _run;
        private readonly RunEventsService _events;

        private float _deathTimer;
        private float _winTimer;
        private bool _rewardPaid;
        private bool _rewardDoubled;
        private bool _slammed;
        private int _attempt;

        public event Action<GameState> StateChanged;

        /// <summary>The reward of a finished run grew after it was shown.</summary>
        public event Action RewardChanged;

        public GameState State { get; private set; } = GameState.Menu;
        public int Level { get; private set; }
        public int Reward { get; private set; }

        /// <summary>A level passed before, picked on the road map: it pays less.</summary>
        public bool IsReplay { get; }

        public RunMode Mode => _run.Mode;

        private bool IsEvent => Mode != RunMode.Campaign;

        /// <summary>The prize a won event paid, or null.</summary>
        public string EventPrize { get; private set; }

        private float CoinShare => IsReplay ? _meta.ReplayCoins : 1f;

        /// <summary>What a won run added to the hub.</summary>
        public RunGains Gains { get; private set; }

        public bool ReviveUsed { get; private set; }
        public int ReviveCost => _progress.ReviveCost;
        public bool AdReady => _ads.IsReady;
        public bool CanReviveForAd => !ReviveUsed && _ads.IsReady;
        public bool CanReviveForCoins => !ReviveUsed && _progress.Coins >= ReviveCost;
        public bool CanDoubleReward => State == GameState.Won && !_rewardDoubled && Reward > 0 && _ads.IsReady;

        /// <summary>True while an ad is on screen: the run must not be left until it reports back.</summary>
        public bool IsShowingAd { get; private set; }

        /// <summary>What the boss added to the reward of this run, 0 when there was none.</summary>
        public int BossBonus { get; private set; }

        public GameSession(TimerModel timer, EnemyManager enemies, Car car, RunStats stats, ProgressService progress,
            ISoundService sound, IVibrationService vibration, IRewardedAds ads, IAnalytics analytics, PerkService perks,
            BossRun boss, FtueService ftue, RunModifiers modifiers, RunMetaService meta,
            RunEventsService events)
        {
            _run = modifiers;
            _events = events;
            _meta = meta;
            _ftue = ftue;
            _boss = boss;
            _perks = perks;
            _analytics = analytics;
            _ads = ads;
            _timer = timer;
            _enemies = enemies;
            _car = car;
            _stats = stats;
            _progress = progress;
            _sound = sound;
            _vibration = vibration;

            Level = modifiers.Level;
            IsReplay = !IsEvent && Level < _progress.Level;
            _timer.Completed += Win;
            _stats.Changed += OnKill;

            // On a boss level the boss decides the end of the run, not the clock.
            _timer.Endless = _boss.IsBossLevel;
            _boss.Beaten += Win;
            _boss.Failed += () => _timer.Endless = false;
            _boss.Hit += () => _slammed = true;
            // The perk an event begins with was not picked by the player.
            _perks.Picked += (_, _) =>
            {
                if (State == GameState.Playing) _meta.PerkPicked();
            };
        }

        public void Play()
        {
            if (State != GameState.Menu) return;

            _car.Invulnerable = false;
            _perks.StartRun();
            for (int i = 0; i < _run.StartStacks; i++) _perks.Pick(_run.StartPerk);
            _timer.Start();
            _attempt = IsEvent ? 1 : _progress.RegisterAttempt(Level);
            Track("level_start");
            if (Level == 1) _ftue.Complete(FtueStep.Run1Start, Level);
            else if (Level == 2) _ftue.Complete(FtueStep.Run2Start, Level);
            SetState(GameState.Playing);
        }

        public void Pause()
        {
            // A won run only waits for the boss to fall.
            if (State != GameState.Playing || !_car.TargetAlive || _rewardPaid) return;

            Time.timeScale = 0f;
            SetState(GameState.Paused);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;

            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }

        public void ReviveForAd()
        {
            if (State == GameState.OutOfArmor && CanReviveForAd) WatchAd("revive", ContinueRun);
        }

        public void ReviveForCoins()
        {
            if (State != GameState.OutOfArmor || ReviveUsed || IsShowingAd) return;

            if (_progress.TrySpend(ReviveCost)) ContinueRun();
        }

        /// <summary>Shows a rewarded ad; the reward runs only when it was watched to the end.</summary>
        public void WatchAd(string placement, Action reward)
        {
            if (!IsShowingAd && _ads.IsReady) ShowAd(placement, reward).Forget();
        }

        public void DoubleReward()
        {
            if (!CanDoubleReward || IsShowingAd) return;

            ShowAd("double_reward", () =>
            {
                _rewardDoubled = true;
                _progress.AddCoins(Reward);
                Reward *= 2;
                BossBonus *= 2;
                _sound.Play(SoundId.Coin);
                _vibration.Play(VibrationId.Coin);
                RewardChanged?.Invoke();
            }).Forget();
        }

        private async UniTaskVoid ShowAd(string placement, Action reward)
        {
            IsShowingAd = true;
            bool earned;
            try
            {
                earned = await _ads.ShowAsync(placement);
            }
            finally
            {
                IsShowingAd = false;
            }

            if (earned) reward();
        }

        private void ContinueRun()
        {
            ReviveUsed = true;
            Track("level_revive");
            _deathTimer = 0;
            _enemies.DespawnAround(_car.TargetPosition.position, ReviveClearRadius);
            _car.Revive(ReviveHealth);
            _car.Invulnerable = false;
            _timer.Start();
            SetState(GameState.Playing);

            // The boss may have fallen while the car was going down.
            if (_boss.Defeated) Win();
            else _boss.Revive();
        }

        /// <summary>Pays whatever an unfinished run earned. Called before the scene is left.</summary>
        public void Abandon()
        {
            if (State != GameState.Playing && State != GameState.Paused && State != GameState.OutOfArmor) return;
            if (_rewardPaid) return;

            // A lost run was already reported as failed.
            if (State != GameState.OutOfArmor) Track("level_abandon");
            PayReward(false);
        }

        public void UpdateObject()
        {
            if (State != GameState.Playing) return;

            if (_rewardPaid)
            {
                // A boss falls in slow motion; the wait for the win screen is in real seconds.
                _winTimer -= Time.deltaTime / Time.timeScale;
                if (_winTimer <= 0f) ShowWin();
                return;
            }

            if (_car.TargetAlive)
            {
                _timer.Update(Time.deltaTime);
                return;
            }

            // Let the explosion play before the popup covers it.
            _timer.Stop();
            _deathTimer += Time.deltaTime;
            if (_deathTimer < DeathDelay) return;

            _car.Invulnerable = true;
            _enemies.StopAll();
            _sound.Duck(0.2f, 2.5f);
            _sound.Play(SoundId.Lose);
            _vibration.Play(VibrationId.Failure);
            Track("level_fail");
            // Shown in the popup; it is paid when the run is left.
            Reward = _progress.RunReward(Level, _stats.Kills, false, false, CoinShare);
            SetState(GameState.OutOfArmor);
        }

        // Paid at once, so nothing that happens before the win screen can lose the reward.
        private void Win()
        {
            if (State != GameState.Playing || !_car.TargetAlive || _rewardPaid) return;

            _car.Invulnerable = true;
            _timer.Stop();
            PayReward(true);
            Track("level_complete");
            if (Level == 1) _ftue.Complete(FtueStep.Run1Win, Level);
            else if (Level == 3) _ftue.Complete(FtueStep.Run3Win, Level);
            _winTimer = _boss.IsBossLevel ? BossFallDelay : 0f;
        }

        private void ShowWin()
        {
            _enemies.StopAll();
            _sound.Duck(0.15f, 3f);
            _sound.Play(SoundId.Win);
            _vibration.Play(VibrationId.Triumph);
            SetState(GameState.Won);
        }

        private void OnKill() => _ftue.Complete(FtueStep.FirstKill, Level);

        /// <summary>Analytics must never break a run.</summary>
        private void Track(string name)
        {
            try
            {
                _analytics.Track(name, ("level", Level), ("attempt", _attempt), ("time", Mathf.RoundToInt(_timer.Elapsed)),
                    ("kills", _stats.Kills), ("mode", Mode.ToString().ToLowerInvariant()));
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Analytics] {name} was lost: {exception.Message}");
            }
        }

        private void PayReward(bool won)
        {
            if (_rewardPaid) return;

            _rewardPaid = true;
            bool boss = won && _boss.IsBossLevel;
            // An event pays for the zombies and gives its own prize; the level stays where it was.
            Reward = _progress.FinishRun(Level, _stats.Kills, won && !IsEvent, boss, CoinShare);
            if (won && IsEvent) EventPrize = _events.Win(_run);
            BossBonus = boss && !IsEvent ? Mathf.RoundToInt(_progress.BossBonus(Level, _stats.Kills) * CoinShare) : 0;
            Gains = _meta.Finish(new RunResult
            {
                Level = Level,
                Won = won,
                Boss = boss,
                Replay = IsReplay,
                Event = IsEvent,
                Revived = ReviveUsed,
                Slammed = _slammed,
                HealthShare = (float)_car.Health / _car.MaxHealth,
                Kills = _stats.Kills,
                Coins = Reward
            });
        }

        private void SetState(GameState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
