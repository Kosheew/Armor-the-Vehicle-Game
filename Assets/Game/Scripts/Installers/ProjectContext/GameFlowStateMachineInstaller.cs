using ArmorRush.Infrastructure;
using Zenject;

namespace ArmorRush.Installers
{
    public class GameFlowStateMachineInstaller : MonoInstaller
    {
        public override void InstallBindings()
        {
            Container.BindInterfacesAndSelfTo<GameFlowStateMachine>().AsSingle();

            BindState<EnterMenuFlowState>();
            BindState<EnterLevelFlowState>();
        }

        private void BindState<TState>() where TState : GameFlowStateBase
        {
            // AndSelf + interfaces: a state that is IDisposable is disposed with the ProjectContext
            Container.BindInterfacesAndSelfTo<TState>().AsSingle().NonLazy();
            Container.Bind<GameFlowStateBase>().To<TState>().FromResolve();
        }
    }
}
