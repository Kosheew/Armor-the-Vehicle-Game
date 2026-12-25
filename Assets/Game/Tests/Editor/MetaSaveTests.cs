using ArmorRush.Services;
using NUnit.Framework;

namespace ArmorRush.Tests
{
    public class MetaSaveTests
    {
        private const string OldSave = "{\"version\":1,\"coins\":740,\"level\":8,\"armorLevel\":3,\"lastDailyDay\":2500,\"dailyStreak\":4}";

        [Test]
        public void Load_OldSave_KeepsProgressAndGetsOneStarPerPassedLevel()
        {
            using var world = new MetaWorld(json: OldSave);
            var data = world.Save.Data;

            Assert.AreEqual(SaveData.CurrentVersion, data.version);
            Assert.AreEqual(740, data.coins);
            Assert.AreEqual(8, data.level);
            Assert.AreEqual(3, data.armorLevel);
            Assert.AreEqual(4, data.dailyStreak);
            Assert.AreEqual(7, data.levelStars.Count);
            Assert.AreEqual(7, world.Road.ChapterStars(0));
        }

        [Test]
        public void Load_SecondTime_DoesNotMigrateAgain()
        {
            using var world = new MetaWorld(json: OldSave);
            world.Road.AddStars(3, 3);
            world.Restart();

            Assert.AreEqual(3, world.Road.StarsOf(3));
            Assert.AreEqual(9, world.Road.ChapterStars(0));
        }

        [Test]
        public void Clock_DeviceClockMovedBack_NeverGoesBackAndKeepsRunning()
        {
            using var world = new MetaWorld();
            long before = world.Clock.Now;
            world.Time -= 5000;
            Assert.AreEqual(before, world.Clock.Now);

            world.Time += 60;
            Assert.AreEqual(before + 60, world.Clock.Now);
        }

        [Test]
        public void Clock_MovedBackAndRestarted_DailyGiftStaysClaimed()
        {
            using var world = new MetaWorld(3);
            Assert.IsTrue(world.Progress.TryClaimDaily());
            world.Time -= 3 * 86400;
            world.Restart();

            Assert.IsFalse(world.Progress.CanClaimDaily);
        }
    }
}
