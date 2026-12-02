using ArmorRush.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

namespace ArmorRush.Infrastructure
{
    /// <summary>
    /// One per gameplay scene. On Start runs, in <see cref="InitializePriority"/> order, every
    /// <see cref="ICustomInitializable"/> MonoBehaviour of its scene plus those bound in the ProjectContext.
    /// SceneLoader keeps the loading screen up until <see cref="OnInitialized"/>.
    /// Unlike connect-bridges a failing or hanging step does not abort the rest: each runs through
    /// <see cref="SafeInit"/> with its own timeout, and the scene always ends up initialized.
    /// </summary>
    public class SceneInitializator : MonoBehaviour
    {
        private const string Tag = "SceneInit";

        public event Action OnInitialized;

        public bool IsInitialized { get; private set; }

        private List<ICustomInitializable> _injected;
        private const float StepTimeoutSeconds = 5f;
        private CancellationTokenSource _cts;

        [Inject]
        public void Construct([InjectOptional] List<ICustomInitializable> injected)
        {
            _injected = injected;
        }

        private void Start()
        {
            _cts = new CancellationTokenSource();
            InitializeAsync(_cts.Token).Forget();
        }

        private void OnDestroy()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }

        private async UniTaskVoid InitializeAsync(CancellationToken ct)
        {
            List<ICustomInitializable> steps = gameObject.scene.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<MonoBehaviour>(true))
                .OfType<ICustomInitializable>()
                .Union(_injected ?? Enumerable.Empty<ICustomInitializable>())
                .Where(x => x != null)
                .OrderBy(x => (int)x.Priority)
                .ToList();

            GameLog.Log(Tag, $"{gameObject.scene.name}: {steps.Count} step(s)");

            foreach (ICustomInitializable step in steps)
            {
                float timeout = step.TimeoutSeconds > 0f ? step.TimeoutSeconds : StepTimeoutSeconds;
                StepOutcome outcome = await SafeInit.RunAsync(step.GetType().Name, step.InitializeAsync, timeout, ct, Tag);
                if (outcome == StepOutcome.Cancelled)
                    return;
            }

            IsInitialized = true;
            GameLog.Log(Tag, $"{gameObject.scene.name}: initialized");
            try { OnInitialized?.Invoke(); }
            catch (Exception ex) { GameLog.Error(Tag, $"OnInitialized handler threw: {ex}"); }
        }
    }
}
