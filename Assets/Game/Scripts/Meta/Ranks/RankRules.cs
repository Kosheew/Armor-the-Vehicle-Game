using System;
using System.Collections.Generic;

namespace ArmorRush.Meta
{
    /// <summary>Tiers by points and the scores of the computer drivers.</summary>
    public static class RankRules
    {
        /// <summary>Day 0 (2020-01-01) was a Wednesday; weeks start on Monday.</summary>
        private const int DaysSinceMonday = 2;

        public static int Week(int day) => (day + DaysSinceMonday) / 7;

        public static int DaysToNextWeek(int day) => 7 - (day + DaysSinceMonday) % 7;

        public static int Tier(IReadOnlyList<RankTier> tiers, int points)
        {
            int tier = 0;
            for (int i = 1; i < tiers.Count; i++)
            {
                if (points >= tiers[i].points) tier = i;
            }

            return tier;
        }

        /// <summary>
        /// A bot's points now. Nothing is played out: the week and the bot give a final score and a pace, the time gives
        /// the share. So the table is the same after a restart and a score never drops.
        /// </summary>
        public static int BotPoints(int week, int bot, int botCount, int min, int max, float weekProgress)
        {
            var random = new Random(week * 397 + bot);
            // Every bot has its own part of the range, moved by the week, so the scores are spread out.
            float place = ((bot + week * 4) % botCount + (float)random.NextDouble()) / botCount;
            double pace = 0.8 + random.NextDouble() * 0.6;
            double share = Math.Pow(Math.Min(1f, Math.Max(0f, weekProgress)), pace);
            return (int)((min + (max - min) * place) * share / 10) * 10;
        }

        /// <summary>Best first; the player stands above a bot with the same points.</summary>
        public static int Compare(LeagueRow a, LeagueRow b)
        {
            return a.Points != b.Points ? b.Points - a.Points : a.Bot - b.Bot;
        }
    }
}
