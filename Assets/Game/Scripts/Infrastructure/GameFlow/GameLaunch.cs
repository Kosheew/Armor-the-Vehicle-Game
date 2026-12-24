namespace ArmorRush.Infrastructure
{
    /// <summary>How the game scene should open; written by the flow state that loads it.</summary>
    public class GameLaunch
    {
        public bool Fight { get; set; }

        /// <summary>The menu opens straight in the garage.</summary>
        public bool Garage { get; set; }
    }
}
