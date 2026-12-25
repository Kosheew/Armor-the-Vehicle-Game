using System;
using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>What the player feels and hears for shots and kills: camera shake, sound pitch and vibration.</summary>
    public class RunFeedback : IInitializable, IDisposable
    {
        private const float ShotShake = 0.03f;
        private const float KillShake = 0.09f;
        private const float MilestoneShake = 0.22f;

        // The kill sound climbs with the streak and stops before it gets shrill.
        private const float PitchPerKill = 0.025f;
        private const int PitchKills = 14;

        private readonly RunStats _stats;
        private readonly KillStreak _streak;
        private readonly Turret _turret;
        private readonly CameraRig _camera;
        private readonly BossRun _boss;
        private readonly ISoundService _sound;
        private readonly IVibrationService _vibration;

        public RunFeedback(RunStats stats, KillStreak streak, Turret turret, CameraRig camera, BossRun boss, ISoundService sound,
            IVibrationService vibration)
        {
            _stats = stats;
            _streak = streak;
            _turret = turret;
            _camera = camera;
            _boss = boss;
            _sound = sound;
            _vibration = vibration;
        }

        public void Initialize()
        {
            _stats.Changed += OnKill;
            _streak.MilestoneReached += OnMilestone;
            _turret.Fired += OnShot;
            _boss.Appeared += OnBossRoar;
            _boss.Enraged += OnBossRoar;
            _boss.SlamStarted += OnBossWindUp;
            _boss.Staggered += OnBossStaggered;
        }

        public void Dispose()
        {
            _stats.Changed -= OnKill;
            _streak.MilestoneReached -= OnMilestone;
            _turret.Fired -= OnShot;
            _boss.Appeared -= OnBossRoar;
            _boss.Enraged -= OnBossRoar;
            _boss.SlamStarted -= OnBossWindUp;
            _boss.Staggered -= OnBossStaggered;
        }

        private void OnBossRoar()
        {
            _sound.Play(SoundId.BossRoar);
            _camera.Shake(MilestoneShake);
        }

        private void OnBossWindUp(float seconds) => _sound.Play(SoundId.BossWindUp);

        private void OnBossStaggered() => _sound.Play(SoundId.BossStagger);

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
