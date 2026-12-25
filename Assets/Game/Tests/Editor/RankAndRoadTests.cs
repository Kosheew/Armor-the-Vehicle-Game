using System.Linq;
using ArmorRush.Meta;
using NUnit.Framework;

namespace ArmorRush.Tests
{
    public class RankAndRoadTests
    {
        [Test]
        public void Rank_NewTier_IsPaidOnceAndWaitsToBeShown()
        {
            using var world = new MetaWorld(6);
            for (int i = 0; i < 6; i++) world.Ranks.AddWin(false);

            Assert.AreEqual("SILVER", world.Ranks.Current.name);
            Assert.AreEqual(200, world.Progress.Coins);
            Assert.AreEqual(1, world.Ranks.UnseenTier);
            world.Ranks.MarkTierSeen();
            world.Restart();
            Assert.AreEqual(-1, world.Ranks.UnseenTier);
            Assert.AreEqual(200, world.Progress.Coins);
        }

        [Test]
        public void League_SameMoment_IsTheSameTableAndPlayerWinsTies()
        {
            using var world = new MetaWorld(6);
            var first = world.Ranks.BuildTable();
            world.Restart();
            var second = world.Ranks.BuildTable();

            Assert.AreEqual(10, first.Count);
            CollectionAssert.AreEqual(first.Select(row => row.Points), second.Select(row => row.Points));
            Assert.Less(RankRules.Compare(new LeagueRow { Points = 50, Bot = -1 }, new LeagueRow { Points = 50, Bot = 0 }), 0);
        }

        [Test]
        public void BotPoints_DuringAWeek_NeverDrop()
        {
            for (int bot = 0; bot < 9; bot++)
            {
                int last = 0;
                for (int step = 0; step <= 50; step++)
                {
                    int points = RankRules.BotPoints(300, bot, 9, 40, 420, step / 50f);
                    Assert.GreaterOrEqual(points, last);
                    last = points;
                }

                Assert.That(last, Is.InRange(40, 420));
            }
        }

        [Test]
        public void League_NewWeek_ResetsWeekPointsAndKeepsTheRank()
        {
            using var world = new MetaWorld(6);
            world.Ranks.AddWin(true);
            world.Time += world.Ranks.SecondsToWeekEnd;

            Assert.AreEqual(0, world.Ranks.BuildTable().First(row => row.IsPlayer).Points);
            Assert.AreEqual(20, world.Ranks.Points);
        }

        [TestCase(0.9f, false, false, false, 3)]
        [TestCase(0.9f, true, false, false, 2)]
        [TestCase(0.6f, false, false, false, 2)]
        [TestCase(0.2f, false, false, false, 1)]
        [TestCase(0.6f, false, true, false, 3)]
        [TestCase(0.9f, false, true, true, 2)]
        public void Stars_ByArmorReviveAndSlams(float health, bool revived, bool boss, bool slammed, int stars) =>
            Assert.AreEqual(stars, RoadRules.Stars(health, revived, boss, slammed, 0.5f, 0.8f));

        [Test]
        public void Road_NodeReward_NeedsThePassedLevelAndIsPaidOnce()
        {
            using var world = new MetaWorld(5);
            Assert.AreEqual(0, world.Road.ClaimNode(5));
            world.Save.Data.level = 6;
            Assert.AreEqual(100, world.Road.ClaimNode(5));
            world.Restart();
            Assert.AreEqual(0, world.Road.ClaimNode(5));
        }

        [Test]
        public void Road_StarChests_OpenAtTheirGoals()
        {
            using var world = new MetaWorld(11);
            for (int level = 1; level <= 5; level++) world.Road.AddStars(level, 3);
            Assert.AreEqual(1, world.Road.ClaimStarChest(0, 0).chests);
            Assert.IsTrue(world.Road.ClaimStarChest(0, 0).IsEmpty);
            Assert.IsTrue(world.Road.ClaimStarChest(0, 1).IsEmpty);

            for (int level = 6; level <= 8; level++) world.Road.AddStars(level, 3);
            Assert.AreEqual(1000, world.Road.ClaimStarChest(0, 1).coins);
        }

        [Test]
        public void Road_EndlessBlocks_ArePaidInOrder()
        {
            using var world = new MetaWorld(51);
            Assert.AreEqual(0, world.Road.ClaimNode(50));
            Assert.AreEqual(300, world.Road.ClaimNode(40));
            Assert.AreEqual(300, world.Road.ClaimNode(50));
            Assert.AreEqual(0, world.Road.ClaimNode(60));
        }
    }
}
