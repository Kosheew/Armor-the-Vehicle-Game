namespace ArmorRush.Gameplay
{
    /// <summary>
    /// Multipliers for one run, built from the level and the bought upgrades; perks picked during the run change
    /// them further (see <see cref="PerkService"/>). Defaults mean "no effect".
    /// </summary>
    public class RunModifiers
    {
        public int Level = 1;
        public float CarHealth = 1f;
        public float Damage = 1f;
        public float FireRate = 1f;
        public float EnemyHealth = 1f;
        public float EnemyDamage = 1f;
        public float SpawnInterval = 1f;

        // Perk fields, all off by default.

        /// <summary>Bullets added to every shot, fanned out, each at a reduced damage.</summary>
        public int ExtraBullets;

        /// <summary>How many more zombies one bullet passes through.</summary>
        public int Pierce;

        /// <summary>0..1 chance that a hit explodes and hurts the zombies around it.</summary>
        public float SplashChance;

        /// <summary>Burn damage per second, as a share of the bullet damage.</summary>
        public float BurnDps;

        /// <summary>0..1 chance that a hit deals critical damage.</summary>
        public float CritChance;

        /// <summary>Car armor restored per second, as a share of its max armor.</summary>
        public float RegenPerSecond;

        /// <summary>Multiplier on the speed of ordinary zombies.</summary>
        public float EnemySpeed = 1f;

        /// <summary>Everything holds a reference to this object, so new values are copied into it.</summary>
        public void CopyFrom(RunModifiers other)
        {
            Level = other.Level;
            CarHealth = other.CarHealth;
            Damage = other.Damage;
            FireRate = other.FireRate;
            EnemyHealth = other.EnemyHealth;
            EnemyDamage = other.EnemyDamage;
            SpawnInterval = other.SpawnInterval;
            ExtraBullets = other.ExtraBullets;
            Pierce = other.Pierce;
            SplashChance = other.SplashChance;
            BurnDps = other.BurnDps;
            CritChance = other.CritChance;
            RegenPerSecond = other.RegenPerSecond;
            EnemySpeed = other.EnemySpeed;
        }
    }
}
