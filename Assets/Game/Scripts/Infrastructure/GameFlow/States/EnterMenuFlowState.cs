using System.Threading;
using ArmorRush.Gameplay;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace ArmorRush.Infrastructure
{
    /// <summary>The menu: the game scene stands behind it, nothing is fighting yet.</summary>
    public sealed class EnterMenuFlowState : GameFlowStateBase
    {
        private readonly ISceneLoader _sceneLoader;
        private readonly GameLaunch _launch;

        public EnterMenuFlowState(ISceneLoader sceneLoader, GameLaunch launch)
        {
            _sceneLoader = sceneLoader;
            _launch = launch;
        }

        public override UniTask EnterAsync(CancellationToken ct = default)
        {
            _launch.Fight = false;
            _launch.ReplayLevel = 0;
            _launch.Mode = RunMode.Campaign;
            Time.timeScale = 1f;
            return _sceneLoader.LoadSceneWithLoadingAsync(SceneNames.Game, ct: ct);
        }
    }
}
