using System.Reflection;
using ArmorRush.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace ArmorRush.Tests
{
    public class CoinCountTests
    {
        private TMP_Text _label;

        [SetUp]
        public void SetUp() => _label = new GameObject("Coins", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_label.gameObject);

        [Test]
        public void FirstBalanceStandsAtOnce_TheNextOneRunsFromIt()
        {
            CoinCount.Show(_label, 200);
            Assert.AreEqual("200", _label.text);

            CoinCount.Show(_label, 900);
            Assert.AreEqual("200", _label.text);

            Finish();
            Assert.AreEqual("900", _label.text);
        }

        // Just before the end, so that the next frame of any length finishes the run.
        private void Finish()
        {
            const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
            var count = _label.GetComponent<CoinCount>();
            typeof(CoinCount).GetField("_time", Private).SetValue(count, 0.99999f);
            typeof(CoinCount).GetMethod("Update", Private).Invoke(count, null);
        }
    }
}
