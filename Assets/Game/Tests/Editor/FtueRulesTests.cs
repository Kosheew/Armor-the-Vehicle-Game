using ArmorRush.Gameplay;
using NUnit.Framework;

namespace ArmorRush.Tests
{
    public class FtueRulesTests
    {
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void IsUnlosable_TutorialLevels_ReturnsTrue(int level) => Assert.IsTrue(FtueRules.IsUnlosable(level));

        [TestCase(0)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(30)]
        [TestCase(-1)]
        public void IsUnlosable_OtherLevels_ReturnsFalse(int level) => Assert.IsFalse(FtueRules.IsUnlosable(level));

        [Test]
        public void ArmorFloor_TutorialLevel_IsTwentyPercentCeil()
        {
            Assert.AreEqual(20, FtueRules.ArmorFloor(1, 100));
            Assert.AreEqual(3, FtueRules.ArmorFloor(2, 11));
        }

        [Test]
        public void ArmorFloor_TinyMaxArmor_IsAtLeastOne()
        {
            Assert.AreEqual(1, FtueRules.ArmorFloor(1, 1));
            Assert.AreEqual(1, FtueRules.ArmorFloor(1, 0));
        }

        [Test]
        public void ArmorFloor_NormalLevel_IsZero() => Assert.AreEqual(0, FtueRules.ArmorFloor(4, 100));

        [Test]
        public void AllowedDamage_SmallHitOnTutorial_PassesFully() =>
            Assert.AreEqual(10, FtueRules.AllowedDamage(1, 100, 100, 10));

        [Test]
        public void AllowedDamage_HitWouldGoBelowFloor_StopsAtFloor() =>
            Assert.AreEqual(5, FtueRules.AllowedDamage(2, 25, 100, 50));

        [Test]
        public void AllowedDamage_AlreadyAtFloor_IsZero() =>
            Assert.AreEqual(0, FtueRules.AllowedDamage(3, 20, 100, 50));

        [Test]
        public void AllowedDamage_BelowFloor_IsZeroNotNegative() =>
            Assert.AreEqual(0, FtueRules.AllowedDamage(3, 10, 100, 50));

        [Test]
        public void AllowedDamage_RepeatedHits_NeverDropArmorUnderFloor()
        {
            int armor = 100;
            for (int i = 0; i < 20; i++) armor -= FtueRules.AllowedDamage(1, armor, 100, 17);
            Assert.AreEqual(20, armor);
        }

        [Test]
        public void AllowedDamage_TinyMaxArmor_KeepsOneArmor()
        {
            Assert.AreEqual(2, FtueRules.AllowedDamage(1, 3, 3, 99));
            Assert.AreEqual(0, FtueRules.AllowedDamage(1, 1, 1, 99));
        }

        [Test]
        public void AllowedDamage_NormalLevel_PassesFullDamageEvenLethal()
        {
            Assert.AreEqual(500, FtueRules.AllowedDamage(4, 10, 100, 500));
            Assert.AreEqual(7, FtueRules.AllowedDamage(0, 100, 100, 7));
        }
    }
}
