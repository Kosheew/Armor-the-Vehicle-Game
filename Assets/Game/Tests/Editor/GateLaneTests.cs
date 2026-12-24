using ArmorRush.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace ArmorRush.Tests
{
    public class GateLaneTests
    {
        [Test]
        public void LaneCoversEveryShotTowardThePane()
        {
            var car = new Vector3(1f, 0f, 0f);
            var points = new[] { new Vector3(-3f, 0f, 10f), new Vector3(0f, 0f, 10f), new Vector3(-3f, 0f, 20f), new Vector3(0f, 0f, 20f) };

            Assert.IsTrue(GateLane.TryGet(car, points, 40f, out float left, out float right));
            Assert.AreEqual(-15f, left, 0.001f);
            Assert.AreEqual(-1f, right, 0.001f);
        }

        [Test]
        public void PointsBehindTheCarGiveNoLane()
        {
            Assert.IsFalse(GateLane.TryGet(Vector3.zero, new[] { new Vector3(1f, 0f, -1f) }, 40f, out _, out _));
        }
    }
}
