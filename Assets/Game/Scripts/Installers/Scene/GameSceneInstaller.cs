using ArmorRush.Core;
using ArmorRush.Flow;
using ArmorRush.Gameplay;
using ArmorRush.Infrastructure;
using ArmorRush.Meta;
using ArmorRush.Services;
using ArmorRush.UI;
using UnityEngine;
using Zenject;

namespace ArmorRush.Installers
{
    /// <summary>Everything one run is made of. Rebuilt with the scene.</summary>
    public class GameSceneInstaller : MonoInstaller
    {
        [SerializeField] private GameSettings gameSettings;
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private Bullet bulletPrefab;
        [SerializeField] private Turret turret;
        [SerializeField] private Car car;
        [SerializeField] private Ground ground;
        [SerializeField] private EnemyManager enemyManager;
        [SerializeField] private UIRoot ui;
        [SerializeField] private GarageStage garage;

        public override void InstallBindings()
        {
            Container.BindInstance(gameSettings);
            Container.BindInstance(cameraRig);
            Container.Bind<RunIntro>().AsSingle();
            Container.BindInstance(turret);
            Container.BindInstance(ground);
            Container.BindInstance(enemyManager);
            Container.BindInstance(ui);
            Container.BindInstance(garage);
            Container.Bind<GarageDrive>().AsSingle();
            Container.BindInterfacesAndSelfTo<Car>().FromInstance(car);

            Container.Bind<RunModifiers>()
                .FromMethod(context =>
                {
                    var progress = context.Container.Resolve<ProgressService>();
                    var launch = context.Container.Resolve<GameLaunch>();
                    if (launch.Mode != RunMode.Campaign)
                        return context.Container.Resolve<RunEventsService>().Build(launch.Mode);

                    int replay = launch.ReplayLevel;
                    return context.Container.Resolve<LoadoutService>()
                        .BuildModifiers(replay > 0 ? replay : progress.Level);
                })
                .AsSingle();
            Container.Bind<BiomeConfig>()
                .FromMethod(context =>
                    context.Container.Resolve<BiomeCatalog>().Get(context.Container.Resolve<RunModifiers>().BiomeLevel))
                .AsSingle();
            Container.Bind<RunStats>().AsSingle();
            Container.Bind<KillStreak>().AsSingle();
            Container.BindInterfacesTo<RunFeedback>().AsSingle();
            Container.Bind<PerkService>().AsSingle();
            Container.Bind<BossRun>().AsSingle();
            Container.BindInterfacesTo<BossFinale>().AsSingle();
            Container.Bind<PerkGates>().AsSingle();
            Container.BindInstance(new TimerModel(gameSettings.TimeGame));
            Container.BindInstance(new GarageStats
            {
                Damage = bulletPrefab.BaseDamage,
                Cooldown = turret.BaseCooldown,
                Armor = car.BaseHealth
            });

            InstallInput();
            Container.Bind<IAnimationHandler<bool>>().To<DamageAnimationHandler>().AsSingle();
            Container.BindInterfacesTo<SpeedAnimationHandler>().AsSingle();

            InstallPools();

            Container.Bind<EnemySpawner>().AsSingle();
            Container.BindInterfacesTo<RoadThings>().AsSingle();
            Container.Bind<GameSession>().AsSingle();
            Container.Bind<GameController>().FromNewComponentOnNewGameObject().AsSingle().NonLazy();
        }

        private void InstallInput()
        {
#if UNITY_EDITOR
            if (AutoPilotConfig.Enabled)
            {
                Container.BindInterfacesTo<AutoPilot>().AsSingle();
                return;
            }
#endif
            Container.Bind<ITouchHandler>().To<TouchInputHandler>().AsSingle();
        }

        // The pool makes its instances with this scene's container, so they see the running level.
        private void InstallPools()
        {
            Container.BindInterfacesAndSelfTo<PoolService>()
                .FromMethod(context => new PoolService(Container, context.Container.Resolve<PoolsConfiguration>(),
                    gameObject.scene))
                .AsSingle();
        }
    }
}
