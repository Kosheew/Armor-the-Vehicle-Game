using System.Collections.Generic;
using ArmorRush.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace ArmorRush.Tests
{
    public class PerkEffectsTests
    {
        private RunModifiers _run;
        private readonly List<PerkConfig> _created = new List<PerkConfig>();

        [SetUp]
        public void SetUp() => _run = new RunModifiers();

        [TearDown]
        public void TearDown()
        {
            foreach (var perk in _created)
                if (perk != null) Object.DestroyImmediate(perk);
            _created.Clear();
        }

        private PerkConfig Make(PerkStat stat, float value)
        {
            var perk = TestPerkFactory.Perk("p", stat, value);
            _created.Add(perk);
            return perk;
        }

        [Test]
        public void ApplyStack_FireRateTwice_MultipliesCompound()
        {
            var perk = Make(PerkStat.FireRate, 1.2f);
            PerkEffects.ApplyStack(_run, perk);
            PerkEffects.ApplyStack(_run, perk);
            Assert.AreEqual(1.44f, _run.FireRate, 1e-4f);
        }

        [Test]
        public void ApplyStack_Damage_MultipliesDamage()
        {
            PerkEffects.ApplyStack(_run, Make(PerkStat.Damage, 1.25f));
            Assert.AreEqual(1.25f, _run.Damage, 1e-4f);
        }

        [Test]
        public void ApplyStack_CarHealth_MultipliesCarHealth()
        {
            PerkEffects.ApplyStack(_run, Make(PerkStat.CarHealth, 1.3f));
            Assert.AreEqual(1.3f, _run.CarHealth, 1e-4f);
        }

        [Test]
        public void ApplyStack_EnemySpeed_MultipliesEnemySpeed()
        {
            PerkEffects.ApplyStack(_run, Make(PerkStat.EnemySpeed, 0.9f));
            Assert.AreEqual(0.9f, _run.EnemySpeed, 1e-4f);
        }

        [Test]
        public void ApplyStack_ExtraBullets_AddsRoundedAmount()
        {
            var perk = Make(PerkStat.ExtraBullets, 1f);
            PerkEffects.ApplyStack(_run, perk);
            PerkEffects.ApplyStack(_run, perk);
            Assert.AreEqual(2, _run.ExtraBullets);
        }

        [Test]
        public void ApplyStack_Pierce_AddsAmount()
        {
            PerkEffects.ApplyStack(_run, Make(PerkStat.Pierce, 1f));
            Assert.AreEqual(1, _run.Pierce);
        }

        [Test]
        public void ApplyStack_RegenAndBurn_AddUp()
        {
            PerkEffects.ApplyStack(_run, Make(PerkStat.RegenPerSecond, 0.02f));
            PerkEffects.ApplyStack(_run, Make(PerkStat.BurnDps, 0.3f));
            Assert.AreEqual(0.02f, _run.RegenPerSecond, 1e-4f);
            Assert.AreEqual(0.3f, _run.BurnDps, 1e-4f);
        }

        [Test]
        public void ApplyStack_CritChanceOverOne_ClampsToOne()
        {
            var perk = Make(PerkStat.CritChance, 0.6f);
            PerkEffects.ApplyStack(_run, perk);
            PerkEffects.ApplyStack(_run, perk);
            Assert.AreEqual(1f, _run.CritChance, 1e-4f);
        }

        [Test]
        public void ApplyStack_SplashChanceOverOne_ClampsToOne()
        {
            var perk = Make(PerkStat.SplashChance, 0.7f);
            PerkEffects.ApplyStack(_run, perk);
            PerkEffects.ApplyStack(_run, perk);
            Assert.AreEqual(1f, _run.SplashChance, 1e-4f);
        }
    }
}
