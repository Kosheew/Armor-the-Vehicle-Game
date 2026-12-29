namespace ArmorRush.Gameplay
{
    /// <summary>What a boss can do; <see cref="BossProfile"/> says who does what in every phase.</summary>
    public enum BossAttack
    {
        /// <summary>Jumps and hits the ground under the car. The answer: the weak spot during the wind-up.</summary>
        Slam,

        /// <summary>Lobs barrels. The answer: shoot one, and it flies back into the boss.</summary>
        Throw,

        /// <summary>Several lumps of poison one after another. The answer: shoot all of them down.</summary>
        Volley,

        /// <summary>Calls a brood that guards it. The answer: kill the brood before it bites.</summary>
        Summon,

        /// <summary>Runs into the car and falls back. The answer: the weak spot while it winds up or runs.</summary>
        Charge
    }
}
