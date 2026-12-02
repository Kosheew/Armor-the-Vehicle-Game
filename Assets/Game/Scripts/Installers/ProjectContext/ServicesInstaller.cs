using System.IO;
using ArmorRush.Core;
using ArmorRush.Meta;
using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Installers
{
    /// <summary>Configs and the services that live as long as the app: save, progress, sound, haptics.</summary>
    public class ServicesInstaller : MonoInstaller
    {
        public override void InstallBindings()
        {
            Container.Bind<MetaConfig>().FromMethod(_ => AssetsLoader.Get<MetaConfig>(nameof(MetaConfig))).AsSingle();
            Container.Bind<SoundConfig>().FromMethod(_ => AssetsLoader.Get<SoundConfig>(nameof(SoundConfig))).AsSingle();

            Container.Bind<SaveService>()
                .FromMethod(_ => new SaveService(Path.Combine(Application.persistentDataPath, "save.json")))
                .AsSingle();
            Container.Bind<ProgressService>().AsSingle();
            Container.Bind<HapticsService>().AsSingle();
            Container.Bind<IAnalytics>().To<LogAnalytics>().AsSingle();
            Container.Bind<IRewardedAds>().To<SimulatedRewardedAds>().AsSingle();

            // The voices hang under the ProjectContext, so music survives scene reloads.
            Transform audioRoot = new GameObject("Audio").transform;
            audioRoot.SetParent(transform, false);
            Container.Bind<SoundService>()
                .FromMethod(context => new SoundService(audioRoot, context.Container.Resolve<SoundConfig>(),
                    context.Container.Resolve<SaveService>()))
                .AsSingle().NonLazy();
        }
    }
}
