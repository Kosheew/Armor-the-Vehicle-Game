using ArmorRush.Meta;
using UnityEngine;
using Zenject;

namespace ArmorRush.Infrastructure
{
    /// <summary>Lives only in the Boot scene, which is loaded once and never unloaded. Starts the game flow.</summary>
    public class Bootstrap : MonoBehaviour
    {
        [SerializeField] private Camera bootCamera;

        private GameFlowStateMachine _stateMachine;
        private ProgressService _progress;

        [Inject]
        public void Construct(GameFlowStateMachine stateMachine, ProgressService progress)
        {
            _stateMachine = stateMachine;
            _progress = progress;
        }

        private void Start()
        {
            // The boot camera only fills the screen until the game scene brings its own.
            _stateMachine.StateEntered += DisableBootCamera;

            // A new player goes straight into the first fight, a returning one to the menu.
            if (_progress.Level <= 1 && _progress.Coins == 0) _stateMachine.Enter<EnterLevelFlowState>();
            else _stateMachine.Enter<EnterMenuFlowState>();
        }

        private void OnDestroy()
        {
            if (_stateMachine != null) _stateMachine.StateEntered -= DisableBootCamera;
        }

        private void DisableBootCamera(System.Type state) => bootCamera.enabled = false;
    }
}
