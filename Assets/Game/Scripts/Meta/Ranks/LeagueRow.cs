namespace ArmorRush.Meta
{
    /// <summary>One line of the league table.</summary>
    public struct LeagueRow
    {
        public string Name;
        public int Points;
        /// <summary>Which bot it is (its place in the config), -1 for the player.</summary>
        public int Bot;

        public bool IsPlayer => Bot < 0;
    }
}
