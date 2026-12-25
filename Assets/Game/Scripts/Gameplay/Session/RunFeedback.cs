using System;
using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>What the player feels and hears for shots, kills, bosses and perks: camera shake, sound pitch and vibration.</summary>
    public class RunFeedback : IInitializable, IDisposable
    {
        private const float ShotShake = 0.03f;
        private const float KillShake = 0.09f;
        private const float MilestoneShake = 0.22f;
        private const float HitShake = 0.16f;
        private const float HeavyShake = 0.45f;

        private const float EntryCameraIn = 0.6f;
        private const float EntryCameraOut = 0.6f;

        // The kill sound climbs with the streak and stops before it gets shrill.
        private const float PitchPerKill = 0.025f;
        private const int PitchKills = 14;

        private readonly RunStats _stats;
        private readonly KillStreak _streak;
        private readonly Turret _turret;
        private readonly CameraRig _camera;
        private readonly BossRun _boss;
        private readonly Car _car;
        private readonly PerkService _perks;
        private readonly ISoundService _sound;
        private readonly IVibrationService _vibration;
        private int _armor;
        private int _lost;

        public RunFeedback(RunStats stats, KillStreak streak, Turret turret, CameraRig camera, BossRun boss, Car car,
            PerkService perks, ISoundService sound, IVibrationService vibration)
        {
            _stats = stats;
            _streak = streak;
            _turret = turret;
            _camera = camera;
            _boss = boss;
            _car = car;
            _perks = perks;
            _sound = sound;
            _vibration = vibration;
        }

        public void Initialize()
        {
            _stats.Changed += OnKill;
            _streak.MilestoneReached += OnMilestone;
            _turret.Fired += OnShot;
            _boss.Appeared += OnBossAppeared;
            _boss.Landed += OnBossLanded;
            _boss.PhaseChanged += OnBossPhase;
            _boss.Enraged += OnBossRoar;
            _boss.SlamStarted += OnBossWindUp;
            _boss.Staggered += OnBossStaggered;
            _boss.Fell += OnBossFell;
            _car.HealthChanged += OnArmor;
            _car.Damaged += OnCarHit;
            _perks.Picked += OnPerk;
        }

        public void Dispose()
        {
            _stats.Changed -= OnKill;
            _streak.MilestoneReached -= OnMilestone;
            _turret.Fired -= OnShot;
            _boss.Appeared -= OnBossAppeared;
            _boss.Landed -= OnBossLanded;
            _boss.PhaseChanged -= OnBossPhase;
            _boss.Enraged -= OnBossRoar;
            _boss.SlamStarted -= OnBossWindUp;
            _boss.Staggered -= OnBossStaggered;
            _boss.Fell -= OnBossFell;
            _car.HealthChanged -= OnArmor;
            _car.Damaged -= OnCarHit;
            _perks.Picked -= OnPerk;
        }

        private void OnBossAppeared()
        {
            OnBossRoar();
            _camera.MoveTo(CameraShot.BossEntry, EntryCameraIn);
        }

        private void OnBossLanded()
        {
            _sound.Play(SoundId.Explosion);
            _vibration.Play(VibrationId.Heavy);
            _camera.Shake(HeavyShake);
            _camera.MoveTo(CameraShot.Chase, EntryCameraOut);
        }

        private void OnBossPhase(int phase)
        {
            OnBossRoar();
            _vibration.Play(VibrationId.Heavy);
        }

        private void OnBossRoar()
        {
            _sound.Play(SoundId.BossRoar);
            _camera.Shake(MilestoneShake);
        }

        private void OnBossWindUp(float seconds) => _sound.Play(SoundId.BossWindUp);

        private void OnBossStaggered()
        {
            _sound.Play(SoundId.BossStagger);
            _vibration.Play(VibrationId.Medium);
            _camera.Shake(MilestoneShake);
        }

        private void OnBossFell()
        {
            _vibration.Play(VibrationId.Heavy);
            _camera.Shake(HeavyShake);
        }

        // A bite nudges the view; a boss blow, a barrel or the end of the car shakes it.
        private void OnCarHit()
        {
            float share = (float)_lost / Mathf.Max(1, _car.MaxHealth);
            _camera.Shake(!_car.TargetAlive ? HeavyShake : Mathf.Lerp(HitShake, HeavyShake, share * 4f));
        }

        // Raised before Damaged, so the hit knows how much armor it took.
        private void OnArmor()
        {
            _lost = _armor - _car.Health;
            _armor = _car.Health;
        }

        private void OnPerk(PerkConfig perk, int count) => _vibration.Play(VibrationId.Upgrade);

        private void OnShot(float strength) => _camera.Shake(ShotShake * strength);

        private void OnKill()
        {
            _sound.Play(SoundId.Kill, 1f + PitchPerKill * Mathf.Min(_streak.Count, PitchKills));
            _vibration.Play(VibrationId.Kill);
            _camera.Shake(KillShake);
        }

        private void OnMilestone(int rank, int kills)
        {
            _vibration.Play(VibrationId.Medium);
            _camera.Shake(MilestoneShake);
        }
    }
}
