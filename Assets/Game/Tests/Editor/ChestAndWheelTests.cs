using System.Linq;
using ArmorRush.Meta;
using NUnit.Framework;

namespace ArmorRush.Tests
{
    public class ChestAndWheelTests
    {
        [Test]
        public void Chest_FirstAfterThreeWins_ThenEveryFive()
        {
            using var world = new MetaWorld();
            var ready = Enumerable.Range(1, 13).Where(_ => world.Chest.AddWin()).ToArray();

            CollectionAssert.AreEqual(new[] { 3, 8, 13 }, ready);
            Assert.AreEqual(3, world.Chest.Pending);
        }

        [Test]
        public void Chest_Open_PaysOnceAndSurvivesARestart()
        {
            using var world = new MetaWorld();
            for (int i = 0; i < 3; i++) world.Chest.AddWin();

            Assert.AreEqual(100, world.Chest.Open());
            world.Restart();

            Assert.AreEqual(0, world.Chest.Open());
            Assert.AreEqual(100, world.Progress.Coins);
        }

        [Test]
        public void PickIndex_EveryRoll_MatchesTheWeights()
        {
            int[] weights = { 35, 30, 20, 10, 5 };
            var counts = new int[weights.Length];
            for (int roll = 0; roll < MetaRandom.Total(weights); roll++) counts[MetaRandom.PickIndex(weights, roll)]++;

            CollectionAssert.AreEqual(weights, counts);
        }

        [Test]
        public void Wheel_FreeSpin_ComesBackAfterTwelveHours()
        {
            using var world = new MetaWorld(5);
            Assert.AreEqual(0, world.Wheel.SpinFree());
            Assert.AreEqual(150, world.Progress.Coins);
            Assert.AreEqual(-1, world.Wheel.SpinFree());

            world.Restart();
            Assert.IsFalse(world.Wheel.IsFreeReady);
            world.Time += 12 * 3600;
            Assert.IsTrue(world.Wheel.IsFreeReady);
        }

        [Test]
        public void Wheel_AdSpins_AreLimitedPerDay()
        {
            using var world = new MetaWorld(5);
            int limit = world.Wheel.AdSpinsLeft;
            for (int i = 0; i < limit; i++) Assert.GreaterOrEqual(world.Wheel.SpinForAd(), 0);
            Assert.AreEqual(-1, world.Wheel.SpinForAd());

            world.Time += 86400;
            Assert.AreEqual(limit, world.Wheel.AdSpinsLeft);
        }

        [Test]
        public void Wheel_BelowItsLevel_DoesNotSpin()
        {
            using var world = new MetaWorld(4);
            Assert.AreEqual(-1, world.Wheel.SpinFree());
            Assert.AreEqual(-1, world.Wheel.SpinForAd());
        }

        [Test]
        public void Wheel_ChestSegment_AddsAChest()
        {
            using var world = new MetaWorld(5);
            world.Random.Roll = 46;
            Assert.AreEqual(2, world.Wheel.SpinFree());
            Assert.AreEqual(1, world.Chest.Pending);
        }
    }
}
