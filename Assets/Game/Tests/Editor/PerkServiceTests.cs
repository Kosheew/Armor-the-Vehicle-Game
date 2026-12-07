using System.Collections.Generic;
using ArmorRush.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ArmorRush.Tests
{
    public class PerkServiceTests
    {
        private RunModifiers _run;
        private FakeMaxHealth _car;
        private readonly List<Object> _created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            _run = new RunModifiers();
            _car = new FakeMaxHealth();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private PerkConfig Perk(string id, PerkStat stat, float value, int max = 3, int unlock = 1, float weight = 10f)
        {
            var perk = TestPerkFactory.Perk(id, stat, value, max, unlock, weight);
            _created.Add(perk);
            return perk;
        }

        private PerkService Service(params PerkConfig[] perks)
        {
            var catalog = TestPerkFactory.Catalog(perks);
            _created.Add(catalog);
            return new PerkService(catalog, _run, _car);
        }

        [Test]
        public void Pick_SamePerkTwice_StacksAndCompoundsModifier()
        {
            var service = Service(Perk("rapid", PerkStat.FireRate, 1.2f));
            Assert.IsTrue(service.Pick("rapid"));
            Assert.IsTrue(service.Pick("rapid"));
            Assert.AreEqual(2, service.GetStacks("rapid"));
            Assert.AreEqual(1.44f, _run.FireRate, 1e-4f);
        }

        [Test]
        public void Pick_AtMaxStacks_ReturnsFalseAndKeepsModifier()
        {
            var service = Service(Perk("dmg", PerkStat.Damage, 1.5f, max: 2));
            service.Pick("dmg");
            service.Pick("dmg");
            LogAssert.Expect(LogType.Warning, "[Perks] 'dmg' cannot be picked now");
            Assert.IsFalse(service.Pick("dmg"));
            Assert.AreEqual(2, service.GetStacks("dmg"));
            Assert.AreEqual(2.25f, _run.Damage, 1e-4f);
        }

        [Test]
        public void Pick_UnknownId_ReturnsFalse()
        {
            var service = Service(Perk("dmg", PerkStat.Damage, 1.5f));
            LogAssert.Expect(LogType.Warning, "[Perks] 'nope' cannot be picked now");
            Assert.IsFalse(service.Pick("nope"));
        }

        [Test]
        public void Pick_LockedOnThisLevel_ReturnsFalse()
        {
            _run.Level = 2;
            var service = Service(Perk("late", PerkStat.Damage, 1.5f, unlock: 5));
            LogAssert.Expect(LogType.Warning, "[Perks] 'late' cannot be picked now");
            Assert.IsFalse(service.Pick("late"));
            Assert.AreEqual(1f, _run.Damage, 1e-4f);
        }

        [Test]
        public void Pick_UnlockedLevel_Succeeds()
        {
            _run.Level = 5;
            var service = Service(Perk("late", PerkStat.Damage, 1.5f, unlock: 5));
            Assert.IsTrue(service.Pick("late"));
        }

        [Test]
        public void Pick_CarHealth_RefreshesMaxHealthAndRaisesModifier()
        {
            var service = Service(Perk("armor", PerkStat.CarHealth, 1.2f));
            service.Pick("armor");
            Assert.AreEqual(1, _car.RefreshCount);
            Assert.AreEqual(1.2f, _run.CarHealth, 1e-4f);
        }

        [Test]
        public void Pick_CritAndExtraBullets_ChangeModifiers()
        {
            var service = Service(Perk("crit", PerkStat.CritChance, 0.1f), Perk("multi", PerkStat.ExtraBullets, 1f));
            service.Pick("crit");
            service.Pick("multi");
            Assert.AreEqual(0.1f, _run.CritChance, 1e-4f);
            Assert.AreEqual(1, _run.ExtraBullets);
        }

        [Test]
        public void Pick_EnemySpeedPerk_SlowsEnemies()
        {
            var service = Service(Perk("frost", PerkStat.EnemySpeed, 0.9f));
            service.Pick("frost");
            Assert.AreEqual(0.9f, _run.EnemySpeed, 1e-4f);
        }

        [Test]
        public void Pick_Success_FiresPickedWithStackCountAndClosesOffer()
        {
            var perk = Perk("dmg", PerkStat.Damage, 1.1f);
            var service = Service(perk);
            service.Offer(1);
            PerkConfig picked = null;
            int stacks = 0;
            service.Picked += (p, s) => { picked = p; stacks = s; };
            service.Pick("dmg");
            Assert.AreSame(perk, picked);
            Assert.AreEqual(1, stacks);
            Assert.AreEqual(0, service.CurrentOffer.Count);
        }

        [Test]
        public void Offer_MoreThanAvailable_ReturnsOnlyAvailableDistinct()
        {
            var service = Service(Perk("a", PerkStat.Damage, 1.1f), Perk("b", PerkStat.FireRate, 1.1f));
            var offer = service.Offer(3);
            Assert.AreEqual(2, offer.Count);
            Assert.AreNotSame(offer[0], offer[1]);
        }

        [Test]
        public void Offer_SkipsMaxedAndLockedAndZeroWeight()
        {
            _run.Level = 1;
            var service = Service(
                Perk("maxed", PerkStat.Damage, 1.1f, max: 1),
                Perk("locked", PerkStat.FireRate, 1.1f, unlock: 9),
                Perk("never", PerkStat.CarHealth, 1.1f, weight: 0f),
                Perk("ok", PerkStat.EnemySpeed, 0.9f));
            service.Pick("maxed");
            var offer = service.Offer(4);
            Assert.AreEqual(1, offer.Count);
            Assert.AreEqual("ok", offer[0].Id);
        }

        [Test]
        public void Reroll_FirstTime_ReplacesOfferAndSpendsReroll()
        {
            var service = Service(Perk("a", PerkStat.Damage, 1.1f), Perk("b", PerkStat.FireRate, 1.1f),
                Perk("c", PerkStat.CarHealth, 1.1f), Perk("d", PerkStat.EnemySpeed, 0.9f));
            service.Offer(2);
            Assert.IsTrue(service.CanReroll);
            Assert.IsTrue(service.Reroll());
            Assert.AreEqual(0, service.RerollsLeft);
            Assert.AreEqual(2, service.CurrentOffer.Count);
        }

        [Test]
        public void Reroll_PoolAllowsFreshPerks_AvoidsPreviousOffer()
        {
            var service = Service(Perk("a", PerkStat.Damage, 1.1f), Perk("b", PerkStat.FireRate, 1.1f),
                Perk("c", PerkStat.CarHealth, 1.1f), Perk("d", PerkStat.EnemySpeed, 0.9f));
            var before = new List<PerkConfig>(service.Offer(2));
            service.Reroll();
            foreach (var perk in service.CurrentOffer) CollectionAssert.DoesNotContain(before, perk);
        }

        [Test]
        public void Reroll_SecondTime_ReturnsFalse()
        {
            var service = Service(Perk("a", PerkStat.Damage, 1.1f), Perk("b", PerkStat.FireRate, 1.1f),
                Perk("c", PerkStat.CarHealth, 1.1f));
            service.Offer(2);
            service.Reroll();
            service.Offer(2);
            Assert.IsFalse(service.CanReroll);
            Assert.IsFalse(service.Reroll());
        }

        [Test]
        public void Reroll_NoOpenOffer_ReturnsFalseAndKeepsReroll()
        {
            var service = Service(Perk("a", PerkStat.Damage, 1.1f));
            Assert.IsFalse(service.Reroll());
            Assert.AreEqual(PerkConstants.RerollsPerRun, service.RerollsLeft);
        }

        [Test]
        public void StartRun_AfterPicksAndReroll_ResetsStacksOfferAndReroll()
        {
            var service = Service(Perk("a", PerkStat.Damage, 1.1f), Perk("b", PerkStat.FireRate, 1.1f),
                Perk("c", PerkStat.CarHealth, 1.1f));
            service.Offer(2);
            service.Reroll();
            service.Pick("a");
            service.StartRun();
            Assert.AreEqual(0, service.GetStacks("a"));
            Assert.AreEqual(PerkConstants.RerollsPerRun, service.RerollsLeft);
            Assert.AreEqual(0, service.CurrentOffer.Count);
        }

        [Test]
        public void Constructor_NullCatalog_HasNoPerks()
        {
            var service = new PerkService(null, _run, _car);
            Assert.AreEqual(0, service.AllPerks.Count);
            Assert.AreEqual(0, service.Offer(3).Count);
        }

        [Test]
        public void Catalog_Find_ReturnsPerkById()
        {
            var perk = Perk("a", PerkStat.Damage, 1.1f);
            var catalog = TestPerkFactory.Catalog(perk);
            _created.Add(catalog);
            Assert.AreSame(perk, catalog.Find("a"));
            Assert.IsNull(catalog.Find("zzz"));
        }
    }
}
