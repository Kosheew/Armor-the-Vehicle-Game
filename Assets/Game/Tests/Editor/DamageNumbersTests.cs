using ArmorRush.UI;
using NUnit.Framework;
using UnityEngine;

namespace ArmorRush.Tests
{
    public class DamageNumbersTests
    {
        [Test]
        public void HitsOnOneTargetAtOnceAreOneNumber()
        {
            Assert.IsTrue(DamageNumbers.Joins(new Vector3(0.5f, 1f, 20f), new Vector3(0f, 0f, 20f), 0.1f));
        }

        [Test]
        public void ALaterHitOrAnotherTargetGetsItsOwnNumber()
        {
            Assert.IsFalse(DamageNumbers.Joins(Vector3.zero, Vector3.zero, 0.3f));
            Assert.IsFalse(DamageNumbers.Joins(new Vector3(3.5f, 0f, 0f), Vector3.zero, 0.1f));
        }
    }
}
