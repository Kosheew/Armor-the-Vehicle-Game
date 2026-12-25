namespace ArmorRush.Gameplay
{
    /// <summary>Fixed perk numbers from the soft launch spec (not tuned remotely).</summary>
    public static class PerkConstants
    {
        /// <summary>Rerolls of a perk offer per run; a revive does not give a new one.</summary>
        public const int RerollsPerRun = 1;

        public const int CritMultiplier = 2;

        /// <summary>Damage share of each multishot bullet after the first.</summary>
        public const float ExtraBulletDamage = 0.5f;

        /// <summary>Angle between neighbouring bullets of the multishot fan, degrees.</summary>
        public const float FanStepAngle = 7f;

        public const float SplashRadius = 3f;

        /// <summary>Splash damage as a share of the bullet damage.</summary>
        public const float SplashDamage = 0.5f;

        /// <summary>Ricochet: how far a bullet jumps and what is left of its damage.</summary>
        public const float RicochetReach = 16f;
        public const float RicochetDamage = 0.6f;

        /// <summary>Point Blank works on zombies this near, metres.</summary>
        public const float PointBlankReach = 18f;

        /// <summary>Damage of one splinter of the Cluster perk, as a share of a machine gun bullet.</summary>
        public const float ClusterDamage = 0.6f;

        public const float BurnSeconds = 3f;

        /// <summary>Burn damage is dealt in chunks, so damage numbers and hit sounds do not fire every frame.</summary>
        public const float BurnTickSeconds = 0.5f;
    }
}
