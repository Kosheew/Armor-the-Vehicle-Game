using ArmorRush.Meta;
using NUnit.Framework;

namespace ArmorRush.Tests
{
    public class PassAndShopTests
    {
        [Test]
        public void Pass_Claim_NeedsTheTierAndPaysOnce()
        {
            using var world = new MetaWorld(7);
            for (int i = 0; i < 10; i++) world.Pass.AddWinPoints(false, false, false);

            Assert.AreEqual(1, world.Pass.Tier);
            Assert.AreEqual(100, world.Pass.Claim(1, false).coins);
            Assert.IsTrue(world.Pass.Claim(1, false).IsEmpty);
            Assert.IsTrue(world.Pass.Claim(1, true).IsEmpty);
            Assert.IsTrue(world.Pass.Claim(2, false).IsEmpty);
        }

        [Test]
        public void Pass_SeasonEnds_PaysWhatWasReachedAndStartsAgain()
        {
            using var world = new MetaWorld(7);
            for (int i = 0; i < 20; i++) world.Pass.AddWinPoints(false, false, false);
            world.Pass.Claim(1, false);
            Assert.IsTrue(world.Shop.Deliver(ShopConfig.SeasonPassId, "t1"));
            int before = world.Progress.Coins;

            world.Time += 28 * 86400L;
            world.Pass.Refresh();

            Assert.AreEqual(before + 100 + 400, world.Progress.Coins);
            Assert.AreEqual(0, world.Pass.Points);
            Assert.IsFalse(world.Pass.HasPremium);
            Assert.AreEqual(28, world.Pass.DaysLeft);
        }

        [Test]
        public void Shop_SameTransactionTwice_GivesTheGoodsOnce()
        {
            using var world = new MetaWorld(4);
            Assert.IsTrue(world.Shop.Deliver("coins_small", "t1"));
            world.Restart();
            Assert.IsFalse(world.Shop.Deliver("coins_small", "t1"));
            Assert.IsFalse(world.Shop.Deliver("coins_small", null));
            Assert.IsFalse(world.Shop.Deliver("unknown", "t2"));
            Assert.AreEqual(1200, world.Progress.Coins);
        }

        [Test]
        public void Starter_TimerIsSavedAndNeverRestarts()
        {
            using var world = new MetaWorld(3);
            world.Starter.Refresh();
            Assert.IsFalse(world.Starter.IsActive);

            world.Save.Data.level = 4;
            world.Starter.Refresh();
            world.Time += 47 * 3600;
            world.Restart();
            world.Starter.Refresh();
            Assert.AreEqual(3600, world.Starter.SecondsLeft);

            world.Time += 3600;
            world.Starter.Refresh();
            Assert.AreEqual(StarterOfferState.Expired, world.Starter.State);
            Assert.IsFalse(world.Shop.CanBuy(ShopConfig.StarterId));
        }

        [Test]
        public void Starter_Bought_GivesCoinsAndChestsAndDisappears()
        {
            using var world = new MetaWorld(4);
            world.Starter.Refresh();
            Assert.IsTrue(world.Shop.CanBuy(ShopConfig.StarterId));
            world.Shop.Deliver(ShopConfig.StarterId, "t1");

            Assert.AreEqual(6000, world.Progress.Coins);
            Assert.AreEqual(2, world.Chest.Pending);
            Assert.IsFalse(world.Shop.CanBuy(ShopConfig.StarterId));
        }

        [Test]
        public void FreeCoins_StopAtTheDailyLimit()
        {
            using var world = new MetaWorld(3);
            for (int i = 0; i < 7; i++) world.Shop.ClaimFreeCoins();
            Assert.AreEqual(500, world.Progress.Coins);
            Assert.AreEqual(0, world.Shop.FreeCoinsLeft);

            world.Time += 86400;
            Assert.AreEqual(5, world.Shop.FreeCoinsLeft);
        }

        [Test]
        public void Run_WonAndReplayed_OnlyTheFirstFeedsTheChest()
        {
            using var world = new MetaWorld(8);
            var run = new RunResult { Level = 7, Won = true, HealthShare = 0.6f, Kills = 30, Coins = 90 };
            var gains = world.Run.Finish(run);
            Assert.AreEqual(2, gains.NewStars);
            Assert.AreEqual(10, gains.RankPoints);
            Assert.AreEqual(1, world.Chest.Wins);

            run.Replay = true;
            run.HealthShare = 1f;
            gains = world.Run.Finish(run);
            Assert.AreEqual(1, gains.NewStars);
            Assert.AreEqual(5, gains.PassPoints);
            Assert.AreEqual(0, gains.RankPoints);
            Assert.AreEqual(1, world.Chest.Wins);
        }
    }
}
