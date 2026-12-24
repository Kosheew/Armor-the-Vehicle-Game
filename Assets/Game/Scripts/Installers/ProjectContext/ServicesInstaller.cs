using System.IO;
using ArmorRush.Core;
using ArmorRush.Gameplay;
using ArmorRush.Meta;
using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Installers
{
    /// <summary>Configs and the services that live as long as the app: save, progress, sound, vibration.</summary>
    public class ServicesInstaller : MonoInstaller
    {
        private static string SavePath
        {
            get
            {
#if UNITY_EDITOR
                if (AutoPilotConfig.Enabled) return AutoPilotConfig.SavePath;
#endif
                return Path.Combine(Application.persistentDataPath, "save.json");
            }
        }

        public override void InstallBindings()
        {
            Container.Bind<MetaConfig>().FromMethod(_ => AssetsLoader.Get<MetaConfig>(nameof(MetaConfig))).AsSingle();
            Container.Bind<WaveCatalog>().FromMethod(_ => AssetsLoader.Get<WaveCatalog>(nameof(WaveCatalog))).AsSingle();
            Container.Bind<BiomeCatalog>().FromMethod(_ => AssetsLoader.Get<BiomeCatalog>(nameof(BiomeCatalog))).AsSingle();
            Container.Bind<SoundConfig>().FromMethod(_ => AssetsLoader.Get<SoundConfig>(nameof(SoundConfig))).AsSingle();
            Container.Bind<PerkCatalog>().FromMethod(_ => AssetsLoader.Get<PerkCatalog>(nameof(PerkCatalog))).AsSingle();

            Container.Bind<PoolsConfiguration>()
                .FromMethod(_ => AssetsLoader.Get<PoolsConfiguration>(nameof(PoolsConfiguration))).AsSingle();

            Container.Bind<SaveService>()
                .FromMethod(_ => new SaveService(SavePath))
                .AsSingle();
            Container.Bind<ProgressService>().AsSingle();
            Container.Bind<FtueService>().AsSingle();
            Container.Bind<IVibrationService>().To<VibrationService>().AsSingle();
            Container.Bind<IAnalytics>().To<LogAnalytics>().AsSingle();
            Container.Bind<IRewardedAds>().To<SimulatedRewardedAds>().AsSingle();

            // The voices hang under the ProjectContext, so music survives scene reloads.
            Transform audioRoot = new GameObject("Audio").transform;
            audioRoot.SetParent(transform, false);
            Container.Bind<ISoundService>()
                .FromMethod(context => new SoundService(audioRoot, context.Container.Resolve<SoundConfig>(),
                    context.Container.Resolve<SaveService>()))
                .AsSingle().NonLazy();
        }
    }
}
