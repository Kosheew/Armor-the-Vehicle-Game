using ArmorRush.Gameplay;
using ArmorRush.UI;
using NUnit.Framework;

namespace ArmorRush.Tests
{
    public class PerkTextTests
    {
        [TestCase(PerkStat.FireRate, 1.2f, "+20% fire rate")]
        [TestCase(PerkStat.EnemySpeed, 0.88f, "Zombies 12% slower")]
        [TestCase(PerkStat.RegenPerSecond, 0.01f, "+1% HP per sec")]
        [TestCase(PerkStat.ExtraBullets, 1f, "+1 bullet")]
        public void Effect_IsWrittenFromTheConfigValue(PerkStat stat, float value, string expected)
        {
            Assert.AreEqual(expected, PerkText.Effect(stat, value));
        }

        [Test]
        public void EveryStat_HasAText()
        {
            foreach (PerkStat stat in System.Enum.GetValues(typeof(PerkStat)))
                Assert.IsNotEmpty(PerkText.Effect(stat, 1f), stat.ToString());
        }
    }
}
