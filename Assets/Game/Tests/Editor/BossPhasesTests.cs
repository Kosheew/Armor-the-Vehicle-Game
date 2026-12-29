using ArmorRush.Gameplay;
using NUnit.Framework;

namespace ArmorRush.Tests
{
    public class BossPhasesTests
    {
        private const int Max = 1000;

        [Test]
        public void HugeHits_StopAtEveryPhase_AndOnlyTheLastOneCanKill()
        {
            int health = Max;
            for (int phase = 0; phase < BossPhases.Count; phase++)
            {
                Assert.Greater(health, 0, $"phase {phase} never came");
                Assert.IsFalse(BossPhases.IsOver(health, Max, phase), $"phase {phase} is over before it began");
                health -= BossPhases.Limit(Max * 10, health, Max, phase);
                Assert.AreEqual(BossPhases.Floor(phase, Max), health);
                Assert.AreEqual(phase < BossPhases.Count - 1, BossPhases.IsOver(health, Max, phase));
            }

            Assert.AreEqual(0, health);
        }

        [Test]
        public void SmallHit_GoesThroughWhole()
        {
            Assert.AreEqual(30, BossPhases.Limit(30, Max, Max, 0));
            Assert.IsFalse(BossPhases.IsOver(Max - 30, Max, 0));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void TinyBoss_CanStillBeKilled(int max)
        {
            int health = max;
            for (int phase = 0; phase < BossPhases.Count; phase++) health -= BossPhases.Limit(max, health, max, phase);
            Assert.AreEqual(0, health);
        }
    }
}
