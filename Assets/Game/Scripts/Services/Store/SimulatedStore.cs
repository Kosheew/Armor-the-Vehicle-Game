using System;
using System.Collections.Generic;
using ArmorRush.Core;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace ArmorRush.Services
{
    /// <summary>
    /// Stands in until a store SDK is added: every purchase succeeds in the Editor and in development builds.
    /// In a release build it is never ready, so nothing can be bought and nothing is given away.
    /// </summary>
    public class SimulatedStore : IStore
    {
        private const int DurationMs = 600;

        public bool IsReady => Application.isEditor || Debug.isDebugBuild;

        public async UniTask<string> BuyAsync(string productId)
        {
            if (!IsReady) return null;

            GameLog.Log("Store", $"simulated purchase: {productId}");
            await UniTask.Delay(DurationMs, ignoreTimeScale: true);
            return $"sim-{Guid.NewGuid():N}";
        }

        public async UniTask<IReadOnlyList<string>> RestoreAsync()
        {
            await UniTask.Delay(DurationMs, ignoreTimeScale: true);
            return Array.Empty<string>();
        }
    }
}
