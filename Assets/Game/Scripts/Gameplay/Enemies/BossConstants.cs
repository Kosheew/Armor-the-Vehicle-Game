namespace ArmorRush.Gameplay
{
    /// <summary>The numbers of the boss fight in one place.</summary>
    public static class BossConstants
    {
        /// <summary>Every this many levels there is a boss (when the level's waves have one).</summary>
        public const int EveryLevels = 5;

        /// <summary>Distance ahead of the car where the boss appears, and where it stops to fight.</summary>
        public const float SpawnDistance = 112f;
        public const float HoldDistance = 16f;
        public const float EntrySpeed = 32f;

        /// <summary>The spawn rate of the ordinary zombies before and during the fight (1 = the wave's own).</summary>
        public const float DensityBefore = 0.7f;
        public const float DensityDuring = 0.5f;

        public const float SlamSeconds = 1.2f;
        public const float SlamCooldown = 4f;

        /// <summary>The first attack comes soon after the boss takes its place, or a strong car never sees one.</summary>
        public const float FirstAttackDelay = 0.6f;

        /// <summary>The share of damage it takes while still running in: the fight belongs to the fighting distance.</summary>
        public const float EntryDamageShare = 0.35f;

        public const float SlamZoneRadius = 9f;

        /// <summary>Share of the car's armor one slam takes, and the cap on the level's damage multiplier.</summary>
        public const float SlamArmorShare = 0.2f;
        public const float SlamDamageCap = 1.15f;

        /// <summary>Damage dealt during the telegraph, as a share of the boss's health, that cancels the slam:
        /// more than a car of that level deals without the weak spot.</summary>
        public const float StaggerShare = 0.13f;
        public const float StaggerSeconds = 1.5f;

        /// <summary>Damage to the weak spot, times the bullet's.</summary>
        public const int WeakSpotMultiplier = 2;

        /// <summary>The other attacks: times, speeds and the armor share they take. A barrel breaks at a share of boss health.</summary>
        public const float WindUpSeconds = 1f;
        public const float ThrowArmorShare = 0.18f;
        public const float ThrowFlight = 1.9f;
        public const float ThrowHealthShare = 0.05f;
        public const int VolleyShots = 3;
        public const float VolleyGap = 0.32f;
        public const float VolleyFlight = 1.1f;
        public const float VolleyArmorShare = 0.055f;
        public const int SummonCount = 5;
        public const float ChargeSpeed = 26f;
        public const float RetreatSpeed = 14f;
        public const float ChargeReach = 6.5f;
        public const float ChargeArmorShare = 0.18f;
        public const float JumpHeight = 3.2f;

        public const float ReviveStunSeconds = 2.5f;

        /// <summary>After this long the slams come twice as often.</summary>
        public const float EnrageSeconds = 60f;

        /// <summary>Boss Rush: the health of each boss next to the same boss of a level, and the wait for the next one.</summary>
        public const float RushHealth = 0.6f;
        public const float RushFirstTime = 3f;
        public const float RushPause = 4f;
    }
}
