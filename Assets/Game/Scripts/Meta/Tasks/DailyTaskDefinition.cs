using System;

namespace ArmorRush.Meta
{
    [Serializable]
    public class DailyTaskDefinition
    {
        /// <summary>Saved with today's progress: never rename.</summary>
        public string id;
        public DailyTaskKind kind;
        public string title;
        public int goal = 1;
        public int coins = 40;
        public int minLevel = 3;
    }
}
