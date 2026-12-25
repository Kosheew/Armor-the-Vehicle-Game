using System.Reflection;
using ArmorRush.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace ArmorRush.Tests
{
    /// <summary>The car comes back to life next to a boss whose charge was cut off.</summary>
    public class BossReviveTests
    {
        private GameObject _object;
        private BossBehaviour _boss;

        [SetUp]
        public void SetUp()
        {
            _object = new GameObject("Boss", typeof(MeshRenderer));
            var enemy = _object.AddComponent<Enemy>();
            // Awake does not run in edit mode.
            typeof(Enemy).GetField("_tint", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(enemy, new BodyTint(_object.GetComponent<MeshRenderer>()));
            _boss = _object.AddComponent<BossBehaviour>();
            _boss.Bind(enemy);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_object);

        [Test]
        public void Revive_BossAtTheCar_FallsBackToTheFightingDistance()
        {
            _boss.Revive();

            Assert.IsTrue(_boss.Drives(Vector3.back * BossConstants.ChargeReach, out var velocity));
            Assert.Greater(velocity.z, 0f);
            Assert.IsFalse(_boss.Drives(Vector3.back * BossConstants.HoldDistance, out _));
        }
    }
}
