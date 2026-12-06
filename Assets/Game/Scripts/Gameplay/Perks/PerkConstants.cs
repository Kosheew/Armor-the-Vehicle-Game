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

        public const float BurnSeconds = 3f;

        /// <summary>Burn damage is dealt in chunks, so damage numbers and hit sounds do not fire every frame.</summary>
        public const float BurnTickSeconds = 0.5f;
    }
}
