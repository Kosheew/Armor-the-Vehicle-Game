using ArmorRush.Core;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace ArmorRush.Services
{
    /// <summary>
    /// Stands in until an ad SDK is added: grants the reward in the Editor and in development builds.
    /// Release builds report no ad, so nothing is given away and the offers stay hidden.
    /// </summary>
    public class SimulatedRewardedAds : IRewardedAds
    {
        private const int DurationMs = 500;

        public bool IsReady => Application.isEditor || Debug.isDebugBuild;

        public async UniTask<bool> ShowAsync(string placement)
        {
            if (!IsReady) return false;

            GameLog.Log("Ads", $"simulated rewarded ad: {placement}");
            await UniTask.Delay(DurationMs, ignoreTimeScale: true);
            return true;
        }
    }
}
