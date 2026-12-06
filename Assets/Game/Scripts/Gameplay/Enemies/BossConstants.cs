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

        /// <summary>The spawn rate of the ordinary zombies before and during the fight (1 = the wave's own).</summary>
        public const float DensityBefore = 0.7f;
        public const float DensityDuring = 0.5f;

        public const float SlamSeconds = 1.2f;
        public const float SlamCooldown = 5f;
        public const float SlamZoneRadius = 9f;

        /// <summary>Share of the car's armor one slam takes, and the cap on the level's damage multiplier.</summary>
        public const float SlamArmorShare = 0.2f;
        public const float SlamDamageCap = 1.5f;

        /// <summary>Damage dealt during the telegraph, as a share of the boss's health, that cancels the slam.</summary>
        public const float StaggerShare = 0.08f;
        public const float StaggerSeconds = 1.5f;

        public const float ReviveStunSeconds = 2.5f;

        /// <summary>After this long the slams come twice as often.</summary>
        public const float EnrageSeconds = 60f;
    }
}
