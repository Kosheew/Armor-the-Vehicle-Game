using ArmorRush.Gameplay;
using NUnit.Framework;

namespace ArmorRush.Tests
{
    /// <summary>Which place a level is in and how the road is laid out.</summary>
    public class BiomeTests
    {
        [TestCase(1, 0)]
        [TestCase(10, 0)]
        [TestCase(11, 1)]
        [TestCase(30, 2)]
        [TestCase(50, 4)]
        public void PlannedLevels_TenEach(int level, int expected) =>
            Assert.AreEqual(expected, BiomeCatalog.IndexFor(level, 5));

        [Test]
        public void EndlessMix_ChangesEveryFiveLevelsAndNeverRepeats()
        {
            int before = BiomeCatalog.IndexFor(50, 5);
            var seen = new bool[5];
            for (int start = 51; start < 300; start += BiomeCatalog.MixLevelsEach)
            {
                int index = BiomeCatalog.IndexFor(start, 5);
                Assert.AreNotEqual(before, index, "L" + start);
                Assert.AreEqual(index, BiomeCatalog.IndexFor(start + 4, 5));
                seen[index] = true;
                before = index;
            }

            CollectionAssert.DoesNotContain(seen, false);
        }

        [Test]
        public void Road_StartsCalmAndNeverRepeatsAPieceInARow()
        {
            Assert.AreEqual(0, BiomeView.Variant(-3, 4));
            Assert.AreEqual(0, BiomeView.Variant(0, 4));
            for (int piece = 1; piece < 200; piece++)
            {
                Assert.AreNotEqual(BiomeView.Variant(piece, 4), BiomeView.Variant(piece - 1, 4), "piece " + piece);
                Assert.That(BiomeView.Variant(piece, 4), Is.InRange(1, 3));
            }
        }
    }
}
