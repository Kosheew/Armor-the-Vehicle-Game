using ArmorRush.Gameplay;

namespace ArmorRush.Infrastructure
{
    /// <summary>How the game scene should open; written by the flow state that loads it.</summary>
    public class GameLaunch
    {
        public bool Fight { get; set; }

        /// <summary>A passed level picked on the road map; 0 = the next new one. Retry keeps it.</summary>
        public int ReplayLevel { get; set; }

        /// <summary>An event picked in the menu. Retry keeps it.</summary>
        public RunMode Mode { get; set; }

        /// <summary>The menu opens straight in the garage.</summary>
        public bool Garage { get; set; }
    }
}
