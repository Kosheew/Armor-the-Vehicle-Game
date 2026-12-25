using System.Collections.Generic;
using ArmorRush.Gameplay;
using NUnit.Framework;

namespace ArmorRush.Tests
{
    public class KillStreakTests
    {
        private KillStreak _streak;
        private List<int> _milestones;

        [SetUp]
        public void SetUp()
        {
            _streak = new KillStreak(new RunStats());
            _milestones = new List<int>();
            _streak.MilestoneReached += (rank, kills) => _milestones.Add(kills);
        }

        [Test]
        public void QuickKills_ReachEachMilestoneOnce()
        {
            for (int i = 0; i < 12; i++) _streak.Register(i * 0.5f);

            Assert.AreEqual(12, _streak.Count);
            CollectionAssert.AreEqual(new[] { 5, 10 }, _milestones);
        }

        [Test]
        public void LongPause_StartsTheStreakAgain()
        {
            for (int i = 0; i < 4; i++) _streak.Register(i * 0.1f);
            _streak.Register(0.3f + KillStreak.Window + 0.1f);

            Assert.AreEqual(1, _streak.Count);
            CollectionAssert.IsEmpty(_milestones);
        }
    }
}
