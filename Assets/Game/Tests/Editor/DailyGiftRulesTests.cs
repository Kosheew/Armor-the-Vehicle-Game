using System;
using ArmorRush.Meta;
using NUnit.Framework;

namespace ArmorRush.Tests
{
    public class DailyGiftRulesTests
    {
        private const int Days = 7;

        [Test]
        public void DayIndex_FirstEverClaim_IsDayOne() =>
            Assert.AreEqual(0, DailyGiftRules.DayIndex(5000, 0, 0, Days));

        [Test]
        public void DayIndex_ClaimedYesterday_AdvancesTheStreak() =>
            Assert.AreEqual(3, DailyGiftRules.DayIndex(5000, 4999, 3, Days));

        [Test]
        public void DayIndex_MissedADay_ResetsToDayOne() =>
            Assert.AreEqual(0, DailyGiftRules.DayIndex(5000, 4998, 5, Days));

        [Test]
        public void DayIndex_AfterDaySeven_RepeatsTheLastDay()
        {
            Assert.AreEqual(6, DailyGiftRules.DayIndex(5000, 4999, 7, Days));
            Assert.AreEqual(6, DailyGiftRules.DayIndex(5000, 4999, 12, Days));
        }

        [Test]
        public void StreakAfterClaim_ConsecutiveAndMissed()
        {
            Assert.AreEqual(4, DailyGiftRules.StreakAfterClaim(5000, 4999, 3));
            Assert.AreEqual(1, DailyGiftRules.StreakAfterClaim(5000, 4990, 3));
            Assert.AreEqual(1, DailyGiftRules.StreakAfterClaim(5000, 0, 0));
        }

        [Test]
        public void ClaimedCount_GiftWaiting_IsTheDaysBeforeToday()
        {
            Assert.AreEqual(3, DailyGiftRules.ClaimedCount(5000, 4999, 3, Days));
            Assert.AreEqual(0, DailyGiftRules.ClaimedCount(5000, 4997, 3, Days));
            Assert.AreEqual(6, DailyGiftRules.ClaimedCount(5000, 4999, 9, Days));
        }

        [Test]
        public void ClaimedCount_AlreadyClaimedToday_IncludesToday()
        {
            Assert.AreEqual(1, DailyGiftRules.ClaimedCount(5000, 5000, 1, Days));
            Assert.AreEqual(4, DailyGiftRules.ClaimedCount(5000, 5000, 4, Days));
            Assert.AreEqual(7, DailyGiftRules.ClaimedCount(5000, 5000, 9, Days));
        }

        [Test]
        public void UntilNextDay_CountsToMidnight()
        {
            Assert.AreEqual(new TimeSpan(8, 12, 40), DailyGiftRules.UntilNextDay(new DateTime(2026, 12, 31, 15, 47, 20)));
            Assert.AreEqual(TimeSpan.FromDays(1), DailyGiftRules.UntilNextDay(new DateTime(2026, 2, 28)));
        }
    }
}
