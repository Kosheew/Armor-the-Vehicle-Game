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
        public const float EntrySpeed = 56f;

        /// <summary>The spawn rate of the ordinary zombies before and during the fight (1 = the wave's own).</summary>
        public const float DensityBefore = 0.7f;
        public const float DensityDuring = 0.5f;

        /// <summary>The wind-up of a slam or a charge, the time to stop it, and of an attack that is answered later.</summary>
        public const float SlamSeconds = 1.2f;
        public const float WindUpSeconds = 0.6f;

        /// <summary>The wait between attacks in every phase; the first boss of the game waits longer.</summary>
        public static readonly float[] Pauses = { 1.8f, 1.4f, 1f };
        public const float TutorialPause = 0.8f;

        /// <summary>The roar between phases; nothing hurts the boss meanwhile.</summary>
        public const float RoarSeconds = 0.8f;

        /// <summary>Walking from side to side: how far from the middle of the road, and how fast in every phase.</summary>
        public const float StrafeReach = 4.2f;
        public static readonly float[] StrafeSpeeds = { 2.4f, 3.4f, 4.6f };

        /// <summary>The first attack comes soon after the boss takes its place, or a strong car never sees one.</summary>
        public const float FirstAttackDelay = 0.2f;

        /// <summary>The share of damage it takes while still running in: the fight belongs to the fighting distance.</summary>
        public const float EntryDamageShare = 0.35f;

        public const float SlamZoneRadius = 9f;

        /// <summary>Share of the car's armor one slam takes, and the cap on the level's damage multiplier.</summary>
        public const float SlamArmorShare = 0.2f;
        public const float SlamDamageCap = 1.15f;

        /// <summary>Damage to the weak spot during a wind-up, as a share of the boss's health, that breaks the attack.</summary>
        public const float BreakShare = 0.06f;

        /// <summary>A broken or returned attack opens the boss: it stands still and every bullet hurts it more.</summary>
        public const float OpenSeconds = 2f;
        public const float OpenDamage = 1.5f;

        /// <summary>Damage to the weak spot, times the bullet's, and how long it stays in one place.</summary>
        public const int WeakSpotMultiplier = 2;
        public const float WeakSpotSeconds = 1.7f;

        /// <summary>The share of a bullet's damage that gets into the body, past a shield, and past a living brood.</summary>
        public const float BodyDamage = 0.5f;
        public const float ShieldDamage = 0.35f;
        public const float GuardDamage = 0.25f;

        /// <summary>Projectiles in every phase, the gap between two, the time in the air and the widest side arc.
        /// Health is a share of the boss's, armor a share of the car's.</summary>
        public static readonly int[] ThrowShots = { 1, 2, 3 };
        public const float ThrowGap = 0.55f;
        public const float ThrowFlight = 2f;
        public const float ThrowSide = 5f;
        public const float ThrowHealthShare = 0.016f;
        public const float ThrowArmorShare = 0.12f;

        /// <summary>What a barrel shot back takes from the boss, before <see cref="BodyDamage"/>.</summary>
        public const float ReturnShare = 0.14f;

        /// <summary>The narrowest arc of a fan of projectiles, as a share of the widest.</summary>
        public const float FanInner = 0.7f;

        /// <summary>Projectiles stay this close to the middle of the road: a tall phone shows no more of it.</summary>
        public const float ShotReach = 5f;

        public static readonly int[] VolleyShots = { 3, 4, 5 };
        public const float VolleyGap = 0.22f;
        public const float VolleyFlight = 1.9f;
        public const float VolleySide = 5.5f;
        public const float VolleyHealthShare = 0.008f;
        public const float VolleyArmorShare = 0.05f;

        /// <summary>The brood guards the boss until it is dead or this time is over.</summary>
        public const int SummonCount = 4;
        public const float GuardSeconds = 6f;
        public const float ChargeSpeed = 15f;
        public const float RetreatSpeed = 14f;
        public const float ChargeReach = 6.5f;
        public const float ChargeArmorShare = 0.18f;
        public const float JumpHeight = 3.2f;

        public const float ReviveStunSeconds = 2.5f;

        /// <summary>After this long the attacks come twice as often.</summary>
        public const float EnrageSeconds = 60f;

        /// <summary>Boss Rush: the health of each boss next to the same boss of a level, and the wait for the next one.</summary>
        public const float RushHealth = 0.6f;
        public const float RushFirstTime = 3f;
        public const float RushPause = 4f;
    }
}
