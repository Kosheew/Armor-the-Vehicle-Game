using ArmorRush.Core;
using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace ArmorRush.Infrastructure
{
    /// <summary>
    /// Serializes transitions between <see cref="GameFlowStateBase"/> singletons (connect-bridges model):
    /// one active state at a time, exit before enter, a transition in flight is awaited before the next one
    /// starts, and a state whose enter throws falls back into the state that was just left.
    /// </summary>
    public sealed class GameFlowStateMachine : IDisposable
    {
        private const string Tag = "GameFlow";

        private readonly Dictionary<Type, GameFlowStateBase> _states;
        private readonly SemaphoreSlim _transitionLock = new SemaphoreSlim(1, 1);
        private GameFlowStateBase _activeState;
        private CancellationTokenSource _transitionCts;

        public Type ActiveStateType => _activeState?.GetType();

        public bool IsTransitioning => _transitionLock.CurrentCount == 0;

        public event Action<Type> StateEntered;

        public GameFlowStateMachine(List<GameFlowStateBase> states)
        {
            _states = new Dictionary<Type, GameFlowStateBase>(states.Count);
            foreach (GameFlowStateBase state in states)
                _states[state.GetType()] = state;
        }

        public void Enter<TState>() where TState : GameFlowStateBase =>
            EnterAsync<TState>().Forget(ex => GameLog.Error(Tag, $"Error entering {typeof(TState).Name}: {ex}"));

        /// <summary>Re-enters even the current state — a restart or next level.</summary>
        public void ForceEnter<TState>() where TState : GameFlowStateBase =>
            TransitionLockedAsync(GetState<TState>(), force: true, default)
                .Forget(ex => GameLog.Error(Tag, $"Error force-entering {typeof(TState).Name}: {ex}"));

        /// <summary>Changes the active state without Exit/Enter — e.g. back into the level after a revive.</summary>
        public void ForceSetState<TState>() where TState : GameFlowStateBase => _activeState = GetState<TState>();

        public UniTask EnterAsync<TState>(CancellationToken ct = default) where TState : GameFlowStateBase =>
            TransitionLockedAsync(GetState<TState>(), force: false, ct);

        private async UniTask TransitionLockedAsync(GameFlowStateBase next, bool force, CancellationToken ct)
        {
            await _transitionLock.WaitAsync(ct);
            try
            {
                if (!force && _activeState == next)
                {
                    GameLog.Warning(Tag, $"Already in {next.GetType().Name}");
                    return;
                }

                await TransitionInternalAsync(next, ct);
            }
            finally
            {
                _transitionLock.Release();
            }
        }

        private async UniTask TransitionInternalAsync(GameFlowStateBase next, CancellationToken ct)
        {
            GameFlowStateBase previous = _activeState;

            try
            {
                _transitionCts?.Cancel();
                _transitionCts?.Dispose();
                _transitionCts = CancellationTokenSource.CreateLinkedTokenSource(ct);

                if (previous != null)
                {
                    GameLog.Log(Tag, $"Exiting {previous.GetType().Name}");
                    await previous.ExitAsync(_transitionCts.Token);
                    _activeState = null;
                }

                await next.EnterAsync(_transitionCts.Token);
                _activeState = next;
                GameLog.Log(Tag, $"Entered {next.GetType().Name}");
                StateEntered?.Invoke(next.GetType());
            }
            catch (OperationCanceledException)
            {
                GameLog.Warning(Tag, $"Transition to {next.GetType().Name} cancelled");
                throw;
            }
            catch (Exception ex)
            {
                GameLog.Error(Tag, $"Error in transition to {next.GetType().Name}: {ex}");
                await RecoverAsync(previous, next, ct);
                throw;
            }
        }

        private async UniTask RecoverAsync(GameFlowStateBase previous, GameFlowStateBase failedNext, CancellationToken ct)
        {
            if (previous == null || previous == failedNext)
                return;

            try
            {
                await previous.EnterAsync(ct);
                _activeState = previous;
                GameLog.Warning(Tag, $"Recovered into {previous.GetType().Name} after {failedNext.GetType().Name} failed");
            }
            catch (Exception recoveryEx)
            {
                GameLog.Error(Tag, $"Recovery into {previous.GetType().Name} failed too: {recoveryEx}");
            }
        }

        private TState GetState<TState>() where TState : GameFlowStateBase
        {
            if (_states.TryGetValue(typeof(TState), out GameFlowStateBase state))
                return (TState)state;

            throw new InvalidOperationException(
                $"State '{typeof(TState).Name}' is not registered. Add BindState<{typeof(TState).Name}>() in GameFlowStateMachineInstaller.");
        }

        public void Dispose()
        {
            _transitionCts?.Cancel();
            _transitionCts?.Dispose();
            _transitionLock.Dispose();
        }
    }
}
