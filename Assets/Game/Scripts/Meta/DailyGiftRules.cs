using System;

namespace ArmorRush.Meta
{
    /// <summary>The day math of the daily gift. Days are whole day numbers; the streak is the count of days claimed in a row.</summary>
    public static class DailyGiftRules
    {
        /// <summary>The streak that is still alive today: it breaks when more than one day was missed.</summary>
        public static int LiveStreak(int today, int lastClaimDay, int streak) => today - lastClaimDay == 1 ? streak : 0;

        /// <summary>The streak after claiming today.</summary>
        public static int StreakAfterClaim(int today, int lastClaimDay, int streak) =>
            LiveStreak(today, lastClaimDay, streak) + 1;

        /// <summary>Zero based index of today's gift; after the last day the last gift repeats.</summary>
        public static int DayIndex(int today, int lastClaimDay, int streak, int dayCount) =>
            Math.Min(LiveStreak(today, lastClaimDay, streak), Math.Max(0, dayCount - 1));

        /// <summary>How many days of the strip are checked: the days before today's, or today's as well once claimed.</summary>
        public static int ClaimedCount(int today, int lastClaimDay, int streak, int dayCount)
        {
            if (today > lastClaimDay) return DayIndex(today, lastClaimDay, streak, dayCount);

            return Math.Min(streak, dayCount);
        }

        /// <summary>The time left until the next gift: gifts change at local midnight.</summary>
        public static TimeSpan UntilNextDay(DateTime now) => now.Date.AddDays(1) - now;
    }
}
