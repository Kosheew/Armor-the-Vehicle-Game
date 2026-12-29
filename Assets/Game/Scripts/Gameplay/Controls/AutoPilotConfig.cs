#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// What the Editor's own player does, read from Recordings/AutoPilot/autopilot.json. No file, no autopilot: the project then plays
    /// as usual. It has its own save next to that file, so it never touches the progress of a person.
    /// </summary>
    [Serializable]
    public class AutoPilotConfig
    {
        /// <summary>Levels to play in turn. Empty: go on from the save, like a player does.</summary>
        public int[] levels = Array.Empty<int>();

        /// <summary>Upgrades for every entry of levels, as the report writes them: armor/damage/fire rate/coins, "9/8/6/3".</summary>
        public string[] upgrades = Array.Empty<string>();

        /// <summary>Ids to put on for every entry of levels, in turn, owned or not. Empty: what the save has.</summary>
        public string[] weapons = Array.Empty<string>();
        public string[] cars = Array.Empty<string>();
        public string[] paints = Array.Empty<string>();
        public string[] trails = Array.Empty<string>();

        /// <summary>Daily or BossRush plays that event over and over instead of the levels.</summary>
        public string mode;

        /// <summary>Stay in the menu and only lend the save, for a look at the screens.</summary>
        public bool idle;

        /// <summary>Stop after this level (when going on from the save).</summary>
        public int lastLevel = 50;

        /// <summary>Lost runs on one level before the bot is let through.</summary>
        public int maxAttempts = 6;

        /// <summary>Leave a run after this many seconds; 0 plays it to the end.</summary>
        public float secondsPerLevel;

        /// <summary>How late the bot sees a new target, and how far off it aims, in degrees.</summary>
        public float reaction = 0.25f;
        public float aimError = 3f;

        /// <summary>Shoot at what matters in a boss fight: the projectiles, the brood, the weak spot. Off: just at the body.</summary>
        public bool precise;

        /// <summary>Spend coins on upgrades between runs, the cheapest first.</summary>
        public bool buy = true;

        /// <summary>Do not draw, run as fast as the computer can with an even step.</summary>
        public bool fast;

        public static string Folder => Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "Recordings", "AutoPilot");
        public static string SavePath => Path.Combine(Folder, "autopilot-save.json");
        public static string ReportPath => Path.Combine(Folder, "autopilot.csv");

        public static string ErrorsPath => Path.Combine(Folder, "autopilot-errors.txt");

        private static string ConfigPath => Path.Combine(Folder, "autopilot.json");

        public static bool Enabled => File.Exists(ConfigPath);

        public static AutoPilotConfig Load() => JsonUtility.FromJson<AutoPilotConfig>(File.ReadAllText(ConfigPath));
    }
}
#endif
