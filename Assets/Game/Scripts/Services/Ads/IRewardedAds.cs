using Cysharp.Threading.Tasks;

namespace ArmorRush.Services
{
    /// <summary>Rewarded video. An ad SDK is plugged in by binding another implementation in ServicesInstaller.</summary>
    public interface IRewardedAds
    {
        bool IsReady { get; }

        /// <summary>True when the player watched it to the end and has earned the reward.</summary>
        UniTask<bool> ShowAsync(string placement);
    }
}
