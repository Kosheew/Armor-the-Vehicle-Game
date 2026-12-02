using ArmorRush.Infrastructure;
using Zenject;

namespace ArmorRush.Installers
{
    public class AppFlowInstaller : MonoInstaller
    {
        public override void InstallBindings()
        {
            Container.Bind<ISceneLoader>().To<SceneLoader>().AsSingle();
            Container.Bind<GameLaunch>().AsSingle();
        }
    }
}
