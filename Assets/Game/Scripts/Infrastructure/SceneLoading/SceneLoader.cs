using ArmorRush.UI;
using ArmorRush.Core;
using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ArmorRush.Infrastructure
{
    /// <summary>Scene transitions behind the additive Loading scene (connect-bridges' SceneLoader).</summary>
    public class SceneLoader : ISceneLoader
    {
        private const string Tag = "SceneLoader";

        private const float LoadingFillSeconds = 0.8f;
        private const float TransitionDelaySeconds = 0.15f;
        private const float SceneReadyTimeoutSeconds = 10f;

        public event Action<float> OnLoadProgress;

        public bool IsSceneLoaded(string sceneName)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).name == sceneName)
                    return true;
            return false;
        }

        public async UniTask LoadSceneAsync(string sceneName, bool additive, CancellationToken ct = default)
        {
            if (IsSceneLoaded(sceneName))
            {
                GameLog.Warning(Tag, $"'{sceneName}' already loaded");
                return;
            }

            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, additive ? LoadSceneMode.Additive : LoadSceneMode.Single);
            if (op == null)
            {
                GameLog.Error(Tag, $"Cannot load '{sceneName}': is it in Build Settings?");
                return;
            }

            while (!op.isDone)
            {
                ct.ThrowIfCancellationRequested();
                OnLoadProgress?.Invoke(Mathf.Clamp01(op.progress / 0.9f));
                await UniTask.Yield(ct);
            }

            GameLog.Log(Tag, $"Loaded '{sceneName}'");
        }

        public async UniTask UnloadSceneAsync(string sceneName, CancellationToken ct = default)
        {
            if (!IsSceneLoaded(sceneName))
                return;

            AsyncOperation op = SceneManager.UnloadSceneAsync(sceneName);
            if (op == null)
            {
                GameLog.Error(Tag, $"Cannot unload '{sceneName}'");
                return;
            }

            await op.WithCancellation(ct);
            GameLog.Log(Tag, $"Unloaded '{sceneName}'");
        }

        public async UniTask LoadSceneWithLoadingAsync(string targetScene, Func<CancellationToken, UniTask> beforeLoadingScreen = null,
            CancellationToken ct = default, Func<CancellationToken, UniTask> beforeHide = null)
        {
            bool loadingLoadedHere = false;
            LoadingScreen loadingScreen = null;

            try
            {
                GameLog.Log(Tag, $"Transition to '{targetScene}'");

                if (!IsSceneLoaded(SceneNames.Loading))
                {
                    await LoadSceneAsync(SceneNames.Loading, additive: true, ct);
                    loadingLoadedHere = true;
                }

                await UniTask.NextFrame(ct);

                if (beforeLoadingScreen != null)
                    await beforeLoadingScreen(ct);

                loadingScreen = Object.FindFirstObjectByType<LoadingScreen>();
                if (loadingScreen != null)
                    loadingScreen.Begin(LoadingFillSeconds);

                await UniTask.Delay(TimeSpan.FromSeconds(TransitionDelaySeconds), DelayType.Realtime, cancellationToken: ct);

                await UnloadOtherScenesAsync(ct);
                await LoadSceneAsync(targetScene, additive: true, ct);
                await WaitForSceneReadyAsync(targetScene, ct);

                Scene scene = SceneManager.GetSceneByName(targetScene);
                if (scene.IsValid())
                    SceneManager.SetActiveScene(scene);

                await UniTask.NextFrame(CancellationToken.None);

                if (beforeHide != null)
                {
                    try
                    {
                        await beforeHide(ct);
                        // let the first screen render under the loader before it fades
                        await UniTask.NextFrame(CancellationToken.None);
                        await UniTask.NextFrame(CancellationToken.None);
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex) { GameLog.Error(Tag, $"beforeHide failed: {ex}"); }
                }

                if (loadingScreen != null)
                    await loadingScreen.HideAsync(CancellationToken.None);

                GameLog.Log(Tag, $"Transition to '{targetScene}' completed");
            }
            finally
            {
                if (loadingLoadedHere && IsSceneLoaded(SceneNames.Loading))
                {
                    try { await UnloadSceneAsync(SceneNames.Loading, CancellationToken.None); }
                    catch (Exception ex) { GameLog.Error(Tag, $"Failed to unload Loading: {ex}"); }
                }
            }
        }

        private async UniTask WaitForSceneReadyAsync(string sceneName, CancellationToken ct)
        {
            SceneInitializator initializer = null;
            Scene scene = SceneManager.GetSceneByName(sceneName);
            if (scene.IsValid())
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    initializer = root.GetComponentInChildren<SceneInitializator>(true);
                    if (initializer != null) break;
                }
            }

            if (initializer == null)
                return;

            var tcs = new UniTaskCompletionSource();
            void OnInitialized() => tcs.TrySetResult();
            initializer.OnInitialized += OnInitialized;
            if (initializer.IsInitialized)
                tcs.TrySetResult();

            try
            {
                await tcs.Task.AttachExternalCancellation(ct)
                    .Timeout(TimeSpan.FromSeconds(SceneReadyTimeoutSeconds), DelayType.Realtime);
            }
            catch (TimeoutException)
            {
                GameLog.Warning(Tag, $"'{sceneName}' not ready after {SceneReadyTimeoutSeconds:0.#} s, proceeding anyway");
            }
            finally
            {
                if (initializer != null)
                    initializer.OnInitialized -= OnInitialized;
            }
        }

        private async UniTask UnloadOtherScenesAsync(CancellationToken ct)
        {
            var keep = new HashSet<string> { SceneNames.Boot, SceneNames.Loading };
            var unload = new List<string>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                string name = SceneManager.GetSceneAt(i).name;
                if (!keep.Contains(name))
                    unload.Add(name);
            }

            foreach (string name in unload)
                await UnloadSceneAsync(name, ct);
        }
    }
}
