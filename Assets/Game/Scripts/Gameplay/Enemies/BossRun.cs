using System;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// The boss of this run, if the level has one: when it comes, how it is doing, and what happened in the fight.
    /// The boss tells it, the HUD and the session listen.
    /// </summary>
    public class BossRun
    {
        private readonly RunModifiers _run;
        private BossBehaviour _boss;

        public bool IsBossLevel { get; }
        public float SpawnTime { get; }
        public bool Spawned { get; private set; }
        public bool Defeated { get; private set; }

        /// <summary>Boss health left, 0 to 1; 1 before it comes.</summary>
        public float HealthShare { get; private set; } = 1f;

        /// <summary>How close the slam is to being cancelled, 0 to 1; only meaningful during the wind-up.</summary>
        public float StaggerProgress { get; set; }

        public event Action Appeared;
        public event Action<float> HealthChanged;
        public event Action<float> SlamStarted;
        public event Action<bool> SlamEnded;
        public event Action Staggered;
        public event Action Enraged;
        public event Action Beaten;

        public BossRun(RunModifiers run, WaveCatalog catalog)
        {
            _run = run;
            var waves = catalog.Get(run.Level);
            IsBossLevel = run.Level % BossConstants.EveryLevels == 0 && waves != null && waves.HasBoss;
            SpawnTime = waves != null ? waves.BossTime : 0f;
        }

        /// <summary>The spawner calls this when it is time.</summary>
        public bool ShouldSpawn(float elapsed) => IsBossLevel && !Spawned && elapsed >= SpawnTime;

        /// <summary>Density of the ordinary zombies: lower around the boss. Higher means a longer wait between spawns.</summary>
        public float Density => !IsBossLevel ? 1f : Spawned ? BossConstants.DensityDuring : BossConstants.DensityBefore;

        /// <summary>The player has revived: the boss calms down for a moment.</summary>
        public void Revive() => _boss?.Revive();

        public void Appear(BossBehaviour boss)
        {
            _boss = boss;
            Spawned = true;
            HealthShare = 1f;
            Appeared?.Invoke();
        }

        public void ReportHealth(float share)
        {
            HealthShare = share;
            HealthChanged?.Invoke(share);
        }

        public void ReportSlamStart(float seconds) => SlamStarted?.Invoke(seconds);

        public void ReportSlamEnd(bool landed) => SlamEnded?.Invoke(landed);

        public void ReportStagger() => Staggered?.Invoke();

        public void ReportEnrage() => Enraged?.Invoke();

        public void ReportDefeat()
        {
            if (Defeated) return;

            Defeated = true;
            HealthShare = 0f;
            _boss = null;
            HealthChanged?.Invoke(0f);
            Beaten?.Invoke();
        }
    }
}
