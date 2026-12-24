namespace ArmorRush.Meta
{
    /// <summary>How a finished run went: everything the hub counts.</summary>
    public struct RunResult
    {
        public int Level;
        public bool Won;
        public bool Boss;
        /// <summary>A level passed before: no chest, rank or pass points for the win, so it can not be farmed.</summary>
        public bool Replay;
        /// <summary>Played beside the levels: only the daily tasks see it.</summary>
        public bool Event;
        public bool Revived;
        /// <summary>A boss slam hit the car.</summary>
        public bool Slammed;
        public float HealthShare;
        public int Kills;
        public int Coins;
    }
}
