namespace ArmorRush.Gameplay
{
    /// <summary>What a boss can do; every boss has two of these and takes turns.</summary>
    public enum BossAttack
    {
        /// <summary>Jumps and hits the ground under the car.</summary>
        Slam,

        /// <summary>Lobs a barrel that can be shot down on its way.</summary>
        Throw,

        /// <summary>Several spits one after another.</summary>
        Volley,

        /// <summary>Calls a pack of zombies.</summary>
        Summon,

        /// <summary>Runs into the car and falls back.</summary>
        Charge
    }
}
