using System;
using UnityEngine;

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
        private int _left = 1;
        private float _elapsed;

        /// <summary>False when the boss could not be spawned: the level then ends like a normal one.</summary>
        public bool IsBossLevel { get; private set; }
        public float SpawnTime { get; private set; }

        /// <summary>Multiplier of the boss health on this level (1 when the level has no boss).</summary>
        public float HealthMul { get; }
        /// <summary>Which boss comes on this level.</summary>
        public BossProfile Profile { get; private set; }
        public bool Spawned { get; private set; }
        public bool Defeated { get; private set; }

        /// <summary>Boss health left, 0 to 1; 1 before it comes.</summary>
        public float HealthShare { get; private set; } = 1f;

        /// <summary>How close the slam is to being cancelled, 0 to 1; only meaningful during the wind-up.</summary>
        public float StaggerProgress { get; set; }

        public event Action Failed;
        public event Action Appeared;
        public event Action<float> HealthChanged;
        public event Action<float> SlamStarted;
        public event Action<bool> SlamEnded;
        public event Action Staggered;
        public event Action Enraged;
        /// <summary>A boss died; in a Boss Rush the next one may follow.</summary>
        public event Action Fell;
        /// <summary>The last boss of the run died.</summary>
        public event Action Beaten;

        public BossRun(RunModifiers run, WaveCatalog catalog)
        {
            _run = run;
            var waves = catalog.Get(run.WaveLevel);
            IsBossLevel = run.WaveLevel % BossConstants.EveryLevels == 0 && waves != null && waves.HasBoss;
            Profile = BossRoster.For(run.WaveLevel);
            SpawnTime = waves != null ? waves.BossTime : 0f;
            HealthMul = waves != null ? waves.BossHpMul : 1f;
            // Enemy health keeps growing past the last level, so a boss that comes back must not bring a bigger multiplier.
            if (run.WaveLevel > catalog.LastLevel && IsBossLevel)
                HealthMul = Mathf.Min(HealthMul, catalog.Get(catalog.LastLevel).BossHpMul);
            if (run.Mode != RunMode.BossRush) return;

            _left = BossRoster.All.Length;
            Profile = BossRoster.All[0];
            SpawnTime = BossConstants.RushFirstTime;
            HealthMul *= BossConstants.RushHealth;
        }

        /// <summary>The spawner calls this when it is time. Also true again when the boss vanished without being killed.</summary>
        public bool ShouldSpawn(float elapsed)
        {
            _elapsed = elapsed;
            return IsBossLevel && !Defeated && _boss == null && elapsed >= SpawnTime;
        }

        /// <summary>The boss cannot be spawned: the level stops being a boss level so it can still finish.</summary>
        public void Fail()
        {
            if (!IsBossLevel) return;

            IsBossLevel = false;
            Failed?.Invoke();
        }

        /// <summary>The boss left the road without being killed (fell, turned into another kind).</summary>
        public void Forget(BossBehaviour boss)
        {
            if (_boss == boss) _boss = null;
        }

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

            _left--;
            Defeated = _left <= 0;
            HealthShare = 0f;
            _boss = null;
            HealthChanged?.Invoke(0f);
            Fell?.Invoke();
            if (Defeated)
            {
                Beaten?.Invoke();
                return;
            }

            Profile = BossRoster.All[BossRoster.All.Length - _left];
            SpawnTime = _elapsed + BossConstants.RushPause;
        }
    }
}
