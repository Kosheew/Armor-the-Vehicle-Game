using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace ArmorRush.Infrastructure
{
    /// <summary>A fresh run of the current level: the game scene is reloaded and starts fighting.</summary>
    public sealed class EnterLevelFlowState : GameFlowStateBase
    {
        private readonly ISceneLoader _sceneLoader;
        private readonly GameLaunch _launch;

        public EnterLevelFlowState(ISceneLoader sceneLoader, GameLaunch launch)
        {
            _sceneLoader = sceneLoader;
            _launch = launch;
        }

        public override UniTask EnterAsync(CancellationToken ct = default)
        {
            _launch.Fight = true;
            Time.timeScale = 1f;
            return _sceneLoader.LoadSceneWithLoadingAsync(SceneNames.Game, ct: ct);
        }
    }
}
