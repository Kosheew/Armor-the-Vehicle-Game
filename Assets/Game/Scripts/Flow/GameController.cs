using ArmorRush.Gameplay;
using ArmorRush.Infrastructure;
using ArmorRush.UI;
using UnityEngine;
using Zenject;

namespace ArmorRush.Flow
{
    /// <summary>Starts the parts of a run in order and drives them every frame.</summary>
    public class GameController : MonoBehaviour
    {
        private GameSettings _settings;
        private GameLaunch _launch;
        private GameFlowStateMachine _flow;
        private GameSession _session;
        private Car _car;
        private Turret _turret;
        private Ground _ground;
        private CameraMove _cameraMove;
        private EnemyManager _enemies;
        private UIRoot _ui;

        [Inject]
        public void Construct(GameSettings settings, GameLaunch launch, GameFlowStateMachine flow, GameSession session,
            Car car, Turret turret, Ground ground, CameraMove cameraMove, EnemyManager enemies, UIRoot ui)
        {
            _settings = settings;
            _launch = launch;
            _flow = flow;
            _session = session;
            _car = car;
            _turret = turret;
            _ground = ground;
            _cameraMove = cameraMove;
            _enemies = enemies;
            _ui = ui;
        }

        private void Start()
        {
            Time.timeScale = 1f;
            Application.targetFrameRate = _settings.FrameRate;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            _car.Init();
            _turret.Init();
            _enemies.Init();
            _ui.Init();

            if (_launch.Fight) _session.Play();
        }

        private void Update()
        {
            // The run waits behind the loading screen.
            if (_flow.IsTransitioning) return;

            if (Input.GetKeyDown(KeyCode.Escape)) _ui.Back();

            _session.UpdateObject();

            if (_session.State == GameState.Playing && _car.TargetAlive)
            {
                _turret.UpdateObject();
                _enemies.UpdateObject();
            }
        }

        private void LateUpdate()
        {
            if (_flow.IsTransitioning) return;

            if (_session.State == GameState.Playing && _car.TargetAlive)
            {
                _ground.UpdateObject();
                _cameraMove.UpdateObject();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) _session?.Pause();
        }
    }
}
