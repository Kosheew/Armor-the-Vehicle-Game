namespace ArmorRush.Gameplay
{
    /// <summary>Numbers of the perk gates in the world (spec: soft launch 1, section 1).</summary>
    public static class PerkGateConstants
    {
        /// <summary>The most gates on the road at once.</summary>
        public const int MaxGates = 3;

        /// <summary>Levels from this one have three gates, the earlier ones have two.</summary>
        public const int ThreeGatesFromLevel = 6;

        /// <summary>The reroll is offered only from this level on.</summary>
        public const int RerollFromLevel = 4;

        /// <summary>Up to this level a window with no hits still gives the first perk (the tutorial).</summary>
        public const int GuaranteedUntilLevel = 3;

        /// <summary>How far ahead of the car the gates stand, and how high their middle is.</summary>
        public const float Distance = 45f;
        public const float Height = 2f;

        public const float SideOfThree = 4.5f;
        public const float SideOfTwo = 3.5f;

        public const int BaseHits = 6;
        public const int HitsPerMoment = 2;
        public const int RareExtraHits = 2;

        public const string RerollPlacement = "reroll_perk";
    }
}
