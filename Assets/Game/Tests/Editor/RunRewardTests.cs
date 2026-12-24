using System.IO;
using ArmorRush.Meta;
using ArmorRush.Services;
using NUnit.Framework;
using UnityEngine;

namespace ArmorRush.Tests
{
    public class RunRewardTests
    {
        private string _path;
        private MetaConfig _config;
        private ProgressService _progress;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            _config = ScriptableObject.CreateInstance<MetaConfig>();
            _progress = new ProgressService(new SaveService(_path), _config);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
            foreach (string file in Directory.GetFiles(Path.GetTempPath(), Path.GetFileName(_path) + "*")) File.Delete(file);
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void RunReward_IsWhatFinishRunPays(bool won, bool boss)
        {
            int coins = _progress.Coins;
            int shown = _progress.RunReward(3, 17, won, boss);

            Assert.AreEqual(coins, _progress.Coins, "showing the reward pays nothing");
            Assert.AreEqual(shown, _progress.FinishRun(3, 17, won, boss));
            Assert.AreEqual(coins + shown, _progress.Coins);
        }

        [Test]
        public void TryClaimDaily_Doubled_PaysTwiceAndOnlyOnce()
        {
            int coins = _progress.Coins;
            int reward = _progress.DailyReward;

            Assert.IsTrue(_progress.TryClaimDaily(2));
            Assert.IsFalse(_progress.TryClaimDaily(2));
            Assert.AreEqual(coins + reward * 2, _progress.Coins);
        }
    }
}
