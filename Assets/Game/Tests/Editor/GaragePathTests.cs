using ArmorRush.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace ArmorRush.Tests
{
    public class GaragePathTests
    {
        private static readonly Vector3 Road = new Vector3(0f, 0.01f, -67.9f);
        private static readonly Vector3 Stand = new Vector3(17f, 0f, -78.75f);

        [Test]
        public void Path_StartsOnTheRoad_AndEndsOnTheLiftWithTheNoseToTheGate()
        {
            var path = new GaragePath(Road, Stand);

            Assert.That(Vector3.Distance(path.At(0f, out float yaw), Road), Is.LessThan(0.01f));
            Assert.That(yaw, Is.EqualTo(0f));
            Assert.That(Vector3.Distance(path.At(path.Length, out yaw), new Vector3(Stand.x, Road.y, Stand.z)), Is.LessThan(0.01f));
            Assert.That(yaw, Is.EqualTo(-90f));
        }

        [Test]
        public void Path_NeverJumps_AndBacksAlongItsNose()
        {
            var path = new GaragePath(Road, Stand);
            const float step = 0.05f;
            var last = path.At(0f, out float lastYaw);
            for (float metres = step; metres < path.Length; metres += step)
            {
                var next = path.At(metres, out float yaw);
                Assert.That(Vector3.Distance(last, next), Is.EqualTo(step).Within(0.002f), $"at {metres} m");
                Assert.That(Mathf.Abs(yaw - lastYaw), Is.LessThan(1f), $"at {metres} m");
                Assert.That(Vector3.Angle(last - next, Quaternion.Euler(0f, yaw, 0f) * Vector3.forward), Is.LessThan(1f), $"at {metres} m");
                last = next;
                lastYaw = yaw;
            }
        }

        [TestCase(0f)]
        [TestCase(1.4f)]
        public void Share_GoesFromStandToTheEnd_WithoutTurningBack(float endSpeed)
        {
            Assert.That(GarageDrive.Share(0f, endSpeed), Is.EqualTo(0f));
            Assert.That(GarageDrive.Share(1f, endSpeed), Is.EqualTo(1f).Within(1e-5f));
            Assert.That((1f - GarageDrive.Share(0.999f, endSpeed)) / 0.001f, Is.EqualTo(endSpeed).Within(0.02f));

            float last = 0f;
            for (int i = 1; i <= 100; i++)
            {
                float share = GarageDrive.Share(i / 100f, endSpeed);
                Assert.That(share, Is.GreaterThanOrEqualTo(last));
                last = share;
            }
        }
    }
}
