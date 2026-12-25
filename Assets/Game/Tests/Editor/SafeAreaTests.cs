using ArmorRush.UI;
using NUnit.Framework;

namespace ArmorRush.Tests
{
    public class SafeAreaTests
    {
        [Test]
        public void ContentStaysOnTheFrameWhenItsReserveIsEnough()
        {
            Assert.AreEqual(0f, SafeArea.Missing(0f, SafeArea.TopReserve));
            Assert.AreEqual(0f, SafeArea.Missing(177f, SafeArea.TopReserve));
        }

        [Test]
        public void ContentMovesOnlyByWhatTheFrameDoesNotGive()
        {
            Assert.AreEqual(23f, SafeArea.Missing(200f, SafeArea.TopReserve));
            Assert.AreEqual(18f, SafeArea.Missing(120f, SafeArea.BottomReserve));
        }
    }
}
