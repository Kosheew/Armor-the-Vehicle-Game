using ArmorRush.Gameplay;
using ArmorRush.Infrastructure;
using ArmorRush.Services;
using ArmorRush.UI;
using UnityEngine;
using Zenject;

namespace ArmorRush.Flow
{
    /// <summary>Starts the parts of a run in order and drives them every frame.</summary>
    public class GameController : MonoBehaviour
    {
        private const float IntroSeconds = 1.15f;
        // The camera settles just after the car is on the road.
        private const float GarageIntroSeconds = GarageDrive.Seconds + 0.15f;
        // A long frame must not swallow a drive.
        private const float MaxStep = 0.05f;

        private GameSettings _settings;
        private GameLaunch _launch;
        private GameFlowStateMachine _flow;
        private GameSession _session;
        private Car _car;
        private Turret _turret;
        private Ground _ground;
        private CameraRig _camera;
        private EnemyManager _enemies;
        private UIRoot _ui;
        private RunIntro _intro;
        private PoolService _pools;
        private ISoundService _sound;
        private IVibrationService _vibration;
        private PerkGates _gates;
        private BiomeConfig _biome;
        private BossRun _boss;
        private GarageDrive _drive;
        private bool _rolling;

        [Inject]
        public void Construct(GameSettings settings, GameLaunch launch, GameFlowStateMachine flow, GameSession session,
            Car car, Turret turret, Ground ground, CameraRig cameraRig, EnemyManager enemies, UIRoot ui, RunIntro intro,
            PoolService pools, ISoundService sound, IVibrationService vibration, PerkGates gates,
            BiomeConfig biome, BossRun boss, GarageDrive drive)
        {
            _drive = drive;
            _biome = biome;
            _boss = boss;
            _gates = gates;
            _settings = settings;
            _launch = launch;
            _flow = flow;
            _session = session;
            _car = car;
            _turret = turret;
            _ground = ground;
            _camera = cameraRig;
            _enemies = enemies;
            _ui = ui;
            _intro = intro;
            _pools = pools;
            _sound = sound;
            _vibration = vibration;
        }

        private void Start()
        {
            Time.timeScale = 1f;
            Application.targetFrameRate = _settings.FrameRate;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            _pools.Prewarm();
            _car.Init();
            _turret.Init();
            _enemies.Init();
            _camera.Cut(CameraShot.Menu);
            _session.StateChanged += OnStateChanged;
            _ui.Init();

            if (_launch.Fight) _ui.StartRun();
        }

        private void OnDestroy()
        {
            if (_session != null) _session.StateChanged -= OnStateChanged;
        }

        private void Update()
        {
            // The run waits behind the loading screen.
            if (_flow.IsTransitioning) return;

            if (Input.GetKeyDown(KeyCode.Escape)) _ui.Back();

            UpdateIntro();

            bool playing = _session.State == GameState.Playing && _car.TargetAlive;
            _gates.Live = playing;

            // The reroll ad stops the run: nothing walks, shoots or ticks until it reports back.
            if (playing && _gates.IsShowingAd) return;

            _session.UpdateObject();
            playing = _session.State == GameState.Playing && _car.TargetAlive;
            _gates.Live = playing;

            if (playing)
            {
                _turret.UpdateObject();
                _gates.UpdateObject();
                _enemies.UpdateObject();
                _car.UpdateObject();
            }
            else if (_session.State == GameState.Menu)
            {
                if (_intro.Pending) _turret.Center();
                else _turret.LookAround();
            }

            UpdateAudio();
        }

        private void LateUpdate()
        {
            if (_flow.IsTransitioning) return;

            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            float cameraTime = deltaTime * _drive.Rate;
            _drive.Tick(deltaTime);

            if (_intro.Pending) DriveIntro();
            else if (_session.State == GameState.Playing && _car.TargetAlive && !_gates.IsShowingAd) _ground.UpdateObject();

            _camera.Tick(cameraTime);
        }

        // Out of the garage the car comes onto the road at full speed: only then the road takes over.
        private void DriveIntro()
        {
            if (!_intro.Started || _drive.IsBusy) return;

            _ground.Drive(_rolling ? 1f : _camera.Blend * _camera.Blend);
        }

        private void UpdateIntro()
        {
            if (!_intro.Pending) return;

            if (!_intro.Started)
            {
                _intro.Started = true;
                _rolling = _drive.InGarage;
                _camera.MoveTo(CameraShot.Chase, _rolling ? GarageIntroSeconds : IntroSeconds);
                _sound.Play(SoundId.Whoosh);
                if (_rolling)
                {
                    _drive.ToRoad(true, null);
                    return;
                }

                _sound.Play(SoundId.EngineStart);
                _vibration.Play(VibrationId.EngineStart);
            }
            else if (_camera.Arrived && !_drive.IsBusy)
            {
                _intro.Finish();
                _session.Play();
            }
        }

        private void UpdateAudio()
        {
            var state = _session.State;
            bool driving = _intro.Pending || state == GameState.Playing && _car.TargetAlive;

            _sound.PlayMusic(driving || state == GameState.Paused ? RunMusic : SoundId.MenuMusic);

            if (driving) _sound.SetAmbience(SoundId.EngineLoop, _intro.Pending ? _camera.Blend : 1f);
            else if (state == GameState.Menu) _sound.SetAmbience(SoundId.EngineLoop, _drive.IsBusy ? 0.8f : 0.05f);
            else _sound.StopAmbience();
        }

        private SoundId RunMusic => _boss.Spawned && !_boss.Defeated ? SoundId.BossMusic : _biome.music;

        private void OnStateChanged(GameState state)
        {
            if (state == GameState.Won) _gates.Abort();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) _session?.Pause();
        }
    }
}
