using System;
using System.Collections.Generic;

namespace ArmorRush.Meta
{
    /// <summary>Which tasks a day has: the same day always gives the same ones, and never two of one kind.</summary>
    public static class DailyTaskRules
    {
        public static List<DailyTaskDefinition> Pick(IReadOnlyList<DailyTaskDefinition> pool, int day, int level, int count)
        {
            var open = new List<DailyTaskDefinition>();
            foreach (var task in pool)
            {
                if (level >= task.minLevel) open.Add(task);
            }

            var random = new Random(day);
            var picked = new List<DailyTaskDefinition>();
            while (picked.Count < count && open.Count > 0)
            {
                var task = open[random.Next(open.Count)];
                picked.Add(task);
                open.RemoveAll(other => other.kind == task.kind);
            }

            return picked;
        }
    }
}
