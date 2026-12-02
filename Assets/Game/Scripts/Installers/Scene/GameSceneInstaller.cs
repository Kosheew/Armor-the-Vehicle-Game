using ArmorRush.Core;
using ArmorRush.Flow;
using ArmorRush.Gameplay;
using ArmorRush.Meta;
using ArmorRush.UI;
using UnityEngine;
using Zenject;

namespace ArmorRush.Installers
{
    /// <summary>Everything one run is made of. Rebuilt with the scene.</summary>
    public class GameSceneInstaller : MonoInstaller
    {
        [SerializeField] private GameSettings gameSettings;
        [SerializeField] private CameraMove cameraMove;
        [SerializeField] private Bullet bulletPrefab;
        [SerializeField] private Enemy enemyPrefab;
        [SerializeField] private Turret turret;
        [SerializeField] private Car car;
        [SerializeField] private Ground ground;
        [SerializeField] private EnemyManager enemyManager;
        [SerializeField] private UIRoot ui;

        public override void InstallBindings()
        {
            Container.BindInstance(gameSettings);
            Container.BindInstance(cameraMove);
            Container.BindInstance(turret);
            Container.BindInstance(ground);
            Container.BindInstance(enemyManager);
            Container.BindInstance(ui);
            Container.BindInterfacesAndSelfTo<Car>().FromInstance(car);

            Container.Bind<RunModifiers>()
                .FromMethod(context =>
                {
                    var progress = context.Container.Resolve<ProgressService>();
                    return progress.BuildModifiers(progress.Level);
                })
                .AsSingle();
            Container.Bind<RunStats>().AsSingle();
            Container.BindInstance(new TimerModel(gameSettings.TimeGame));
            Container.BindInstance(new GarageStats
            {
                Damage = bulletPrefab.BaseDamage,
                Cooldown = turret.BaseCooldown,
                Armor = car.BaseHealth
            });

            Container.Bind<ITouchHandler>().To<TouchInputHandler>().AsSingle();
            Container.Bind<IAnimationHandler<bool>>().To<DamageAnimationHandler>().AsSingle();
            Container.BindInterfacesTo<SpeedAnimationHandler>().AsSingle();

            InstallPools();

            Container.Bind<EnemySpawner>().AsSingle();
            Container.Bind<GameSession>().AsSingle();
            Container.Bind<GameController>().FromNewComponentOnNewGameObject().AsSingle().NonLazy();
        }

        private void InstallPools()
        {
            // An explicit parent keeps pooled objects in this scene while Loading is still the active one.
            Transform root = new GameObject("Pools").transform;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root.gameObject, gameObject.scene);

            Container.Bind<CustomPool<Bullet>>()
                .FromMethod(_ => new CustomPool<Bullet>(
                    () => Container.InstantiatePrefabForComponent<Bullet>(bulletPrefab, root), gameSettings.MaxBullets))
                .AsSingle();
            Container.Bind<CustomPool<Enemy>>()
                .FromMethod(_ => new CustomPool<Enemy>(
                    () => Container.InstantiatePrefabForComponent<Enemy>(enemyPrefab, root), gameSettings.MaxEnemies))
                .AsSingle();
        }
    }
}
