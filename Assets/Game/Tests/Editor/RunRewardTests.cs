using System.IO;
using ArmorRush.Meta;
using ArmorRush.Services;
using NUnit.Framework;
using UnityEngine;

namespace ArmorRush.Tests
{
    public class RunRewardTests
    {
        private const long Now = 1_782_900_000;

        private string _path;
        private MetaConfig _config;
        private ProgressService _progress;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            _config = ScriptableObject.CreateInstance<MetaConfig>();
            var save = new SaveService(_path);
            _progress = new ProgressService(save, _config, new MetaClock(save, () => Now));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
            foreach (string file in Directory.GetFiles(Path.GetTempPath(), Path.GetFileName(_path) + "*")) File.Delete(file);
        }

        [TestCase(false, false, 1f)]
        [TestCase(true, false, 1f)]
        [TestCase(true, true, 1f)]
        [TestCase(true, true, 0.5f)]
        public void RunReward_IsWhatFinishRunPays(bool won, bool boss, float share)
        {
            int coins = _progress.Coins;
            int shown = _progress.RunReward(3, 17, won, boss, share);

            Assert.AreEqual(coins, _progress.Coins, "showing the reward pays nothing");
            Assert.AreEqual(shown, _progress.FinishRun(3, 17, won, boss, share));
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
