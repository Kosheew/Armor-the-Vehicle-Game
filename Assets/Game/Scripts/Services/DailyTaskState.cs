using System;

namespace ArmorRush.Services
{
    /// <summary>One of today's tasks as it is saved.</summary>
    [Serializable]
    public class DailyTaskState
    {
        public string id;
        public int progress;
        public bool claimed;
    }
}
