using System.Linq;
using ArmorRush.Meta;
using NUnit.Framework;
using UnityEngine;

namespace ArmorRush.Tests
{
    public class DailyTasksTests
    {
        [Test]
        public void Pick_AnyDay_IsStableAndHasNoTwoTasksOfOneKind()
        {
            var pool = ScriptableObject.CreateInstance<DailyTasksConfig>().pool;
            for (int day = 2000; day < 2100; day++)
            {
                var tasks = DailyTaskRules.Pick(pool, day, 3, 3);
                Assert.AreEqual(3, tasks.Count);
                Assert.AreEqual(3, tasks.Select(task => task.kind).Distinct().Count());
                Assert.IsTrue(tasks.All(task => task.minLevel <= 3));
                CollectionAssert.AreEqual(tasks, DailyTaskRules.Pick(pool, day, 3, 3));
            }
        }

        [Test]
        public void Claim_FinishedTasks_PayOnceAndOpenTheBonus()
        {
            using var world = new MetaWorld(3);
            Assert.AreEqual(0, world.Tasks.Claim(0));
            FinishAll(world);
            Assert.AreEqual(3, world.Tasks.ReadyCount);

            int expected = 0;
            for (int i = 0; i < 3; i++)
            {
                expected += world.Tasks.Claim(i);
                Assert.AreEqual(0, world.Tasks.Claim(i));
            }

            expected += world.Tasks.ClaimBonus();
            world.Restart();
            Assert.AreEqual(0, world.Tasks.ClaimBonus());
            Assert.AreEqual(0, world.Tasks.ReadyCount);
            Assert.AreEqual(expected, world.Progress.Coins);
        }

        [Test]
        public void Today_AfterMidnight_IsANewSet()
        {
            using var world = new MetaWorld(3);
            FinishAll(world);
            world.Time += world.Tasks.SecondsToReset;

            Assert.IsTrue(world.Tasks.Today.All(task => task.progress == 0 && !task.claimed));
        }

        [Test]
        public void Add_BeforeTheUnlockLevel_CountsNothing()
        {
            using var world = new MetaWorld(2);
            FinishAll(world);
            Assert.AreEqual(0, world.Tasks.Today.Count);
        }

        private static void FinishAll(MetaWorld world)
        {
            foreach (DailyTaskKind kind in System.Enum.GetValues(typeof(DailyTaskKind))) world.Tasks.Add(kind, 1000);
        }
    }
}
