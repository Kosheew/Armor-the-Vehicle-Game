using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace ArmorRush.Infrastructure
{
    public interface ISceneLoader
    {
        event Action<float> OnLoadProgress;

        bool IsSceneLoaded(string sceneName);

        UniTask LoadSceneAsync(string sceneName, bool additive, CancellationToken ct = default);

        UniTask UnloadSceneAsync(string sceneName, CancellationToken ct = default);

        /// <summary>
        /// Loads <paramref name="targetScene"/> behind the Loading scene: shows it, unloads every scene
        /// except Boot and Loading, loads the target, waits for its SceneInitializator (bounded by
        /// a timeout), then hides and unloads Loading.
        /// </summary>
        /// <param name="beforeLoadingScreen">Runs once Loading is up but before the bar starts — e.g. a consent popup.</param>
        /// <param name="beforeHide">Runs once the target scene is ready, while Loading still covers it — open the first
        /// screen here, so the loader fades straight into it and no empty frame shows between them.</param>
        UniTask LoadSceneWithLoadingAsync(string targetScene, Func<CancellationToken, UniTask> beforeLoadingScreen = null,
            CancellationToken ct = default, Func<CancellationToken, UniTask> beforeHide = null);
    }
}
