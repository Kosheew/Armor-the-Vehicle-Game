using ArmorRush.Meta;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// Multipliers for one run, built from the level and the bought upgrades; perks picked during the run change
    /// them further (see <see cref="PerkService"/>). Defaults mean "no effect".
    /// </summary>
    public class RunModifiers
    {
        public int Level = 1;
        public RunMode Mode;

        // An event plays the player's own level on another road; zero means the road of the level.
        private int _waveLevel;
        private int _biomeLevel;

        /// <summary>Whose waves, perk gates and boss come.</summary>
        public int WaveLevel
        {
            get => _waveLevel > 0 ? _waveLevel : Level;
            set => _waveLevel = value;
        }

        /// <summary>Whose biome the road is in.</summary>
        public int BiomeLevel
        {
            get => _biomeLevel > 0 ? _biomeLevel : Level;
            set => _biomeLevel = value;
        }

        /// <summary>The day or the weekend of the event, so its prize is paid once.</summary>
        public int EventKey;

        /// <summary>A perk the run begins with, or null.</summary>
        public string StartPerk;
        public int StartStacks;

        public float CarHealth = 1f;
        public float Damage = 1f;
        public float FireRate = 1f;
        public float EnemyHealth = 1f;
        public float EnemyDamage = 1f;
        public float SpawnInterval = 1f;

        /// <summary>Damage the car takes from bosses.</summary>
        public float BossDamage = 1f;

        public WeaponItem Weapon = new WeaponItem();

        /// <summary>Null keeps the trail of the bullet prefab.</summary>
        public TrailItem Trail;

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

        // Perks of one weapon.

        /// <summary>Machine gun: fire rate gained while the barrel holds its direction.</summary>
        public float SpinUp;

        /// <summary>Machine gun: how many times a bullet jumps to another zombie.</summary>
        public int Ricochet;

        /// <summary>Shotgun: damage gained on a zombie close to the car.</summary>
        public float PointBlank;

        /// <summary>Shotgun: pellets added to every shot.</summary>
        public int ExtraPellets;

        /// <summary>Rocket: multiplier on the blast radius.</summary>
        public float BlastRadius = 1f;

        /// <summary>Rocket: bullets that fly out of every blast.</summary>
        public int Cluster;

        /// <summary>Everything holds a reference to this object, so new values are copied into it.</summary>
        public void CopyFrom(RunModifiers other)
        {
            Level = other.Level;
            Mode = other.Mode;
            _waveLevel = other._waveLevel;
            _biomeLevel = other._biomeLevel;
            EventKey = other.EventKey;
            StartPerk = other.StartPerk;
            StartStacks = other.StartStacks;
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
            BossDamage = other.BossDamage;
            Weapon = other.Weapon;
            Trail = other.Trail;
            SpinUp = other.SpinUp;
            Ricochet = other.Ricochet;
            PointBlank = other.PointBlank;
            ExtraPellets = other.ExtraPellets;
            BlastRadius = other.BlastRadius;
            Cluster = other.Cluster;
        }
    }
}
