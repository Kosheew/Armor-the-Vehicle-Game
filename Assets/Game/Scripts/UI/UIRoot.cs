using ArmorRush.Gameplay;
using ArmorRush.Infrastructure;
using ArmorRush.Meta;
using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.UI
{
    /// <summary>Shows the screen that matches the session state and routes the buttons and Android Back.</summary>
    public class UIRoot : MonoBehaviour
    {
        private const float GaragePushTime = 0.55f;
        private const float ArrivalTime = 1.2f;

        [SerializeField] private MainMenuScreen menu;
        [SerializeField] private HudScreen hud;
        [SerializeField] private DamageNumbers damageNumbers;
        [SerializeField] private SettingsPopup settings;
        [SerializeField] private WinOverlay win;
        [SerializeField] private OutOfArmorPopup outOfArmor;
        [SerializeField] private DailyGiftPopup dailyGift;
        [SerializeField] private GarageScreen garage;
        [SerializeField] private LookScreen look;
        [SerializeField] private GarageDoor door;
        [SerializeField] private MetaUI hub;

        private GameFlowStateMachine _flow;
        private ProgressService _progress;
        private ISoundService _sound;
        private IVibrationService _vibration;
        private GarageStats _garageStats;
        private GameSession _session;
        private Car _car;
        private RunStats _stats;
        private TimerModel _timer;
        private RunIntro _intro;
        private RunModifiers _run;
        private CameraRig _camera;
        private BossRun _boss;
        private CarKit _kit;
        private FtueService _ftue;
        private GameLaunch _launch;
        private GameSettings _settings;
        private LoadoutService _loadout;
        private bool _dailyAutoShown, _loadoutChanged;

        [Inject]
        public void Construct(GameFlowStateMachine flow, ProgressService progress, ISoundService sound,
            IVibrationService vibration, GameSession session, Car car, RunStats stats, TimerModel timer,
            GarageStats garageStats, RunIntro intro, RunModifiers run, CameraRig cameraRig, BossRun boss, FtueService ftue,
            GameLaunch launch, GameSettings gameSettings, LoadoutService loadout)
        {
            _loadout = loadout;
            _launch = launch;
            _settings = gameSettings;
            _ftue = ftue;
            _boss = boss;
            _flow = flow;
            _progress = progress;
            _sound = sound;
            _vibration = vibration;
            _session = session;
            _car = car;
            _stats = stats;
            _timer = timer;
            _garageStats = garageStats;
            _intro = intro;
            _run = run;
            _camera = cameraRig;
        }

        public bool IsBusy => _flow.IsTransitioning || _session.IsShowingAd || _intro.Pending || door.IsBusy;

        public void Init()
        {
            _kit = _car.GetComponentInChildren<CarKit>(true);

            menu.Bind(_progress, PlayFromMenu, OpenSettings);
            hud.Bind(_session.Pause);
            settings.Bind(_sound, _vibration, CloseSettings, GoHome, OpenPrivacy);
            win.Bind(_sound, NextLevel, GoHome, _session.DoubleReward);
            dailyGift.Bind(_progress, () => _session.AdReady, ClaimDaily, ClaimDailyDouble, CloseDaily);
            outOfArmor.Bind(_session.ReviveForCoins, _session.ReviveForAd, Retry, GoGarage, GoHome);
            garage.Bind(_progress, _garageStats, _sound, _vibration, CloseGarage, PlayFromGarage, _ftue,
                _loadout, OpenLook);
            look.Bind(_loadout, _progress, _kit, _sound, _vibration, CloseLook);

            _session.StateChanged += Show;
            _session.RewardChanged += RefreshResult;
            _car.HealthChanged += RefreshArmor;
            _stats.EnemyHit += damageNumbers.Show;

            RefreshArmor();

            settings.Hide();
            dailyGift.Hide();
            garage.Hide();
            look.Hide();
            win.Hide();
            outOfArmor.Hide();
            door.gameObject.SetActive(false);
            hub.Init(this);

            // GARAGE in the lost run reloads the scene and comes back here.
            bool toGarage = _launch.Garage;
            _launch.Garage = false;
            if (toGarage) _dailyAutoShown = true;
            Show(_session.State);
            if (!toGarage) return;

            menu.Hide();
            _camera.Cut(CameraShot.Garage);
            garage.Open();
        }

        /// <summary>The camera flies behind the car and the run starts when it gets there.</summary>
        public void StartRun()
        {
            hub.CloseAll();
            // Behind the loading screen there is no menu to watch leaving.
            if (_flow.IsTransitioning) menu.Hide();
            else menu.Leave();
            _intro.Begin();
        }

        public void Back()
        {
            if (IsBusy || hub.Back()) return;

            if (dailyGift.IsShown) CloseDaily();
            else if (settings.IsShown) CloseSettings();
            else if (look.IsShown) CloseLook();
            else if (garage.IsShown) CloseGarage();
            else if (_session.State == GameState.Playing) _session.Pause();
            else if (_session.State == GameState.Menu) Application.Quit();
            else GoHome();
        }

        private void Update()
        {
            if (_session != null && _session.State == GameState.Playing)
                hud.SetTime(_timer.Progress, _timer.Remaining);
        }

        private void Show(GameState state)
        {
            Toggle(menu, state == GameState.Menu && !_intro.Pending);
            Toggle(hud, state == GameState.Playing || state == GameState.Paused);

            if (state == GameState.Menu)
            {
                menu.Refresh();
                hub.MenuShown(!_intro.Pending && !AutoShowDaily());
            }
            else
            {
                hub.CloseAll();
                hud.SetCoins(_progress.Coins);
                hud.SetTime(_timer.Progress, _timer.Remaining);
            }

            if (state != GameState.Menu) dailyGift.Hide();

            if (state == GameState.Paused) OpenSettingsPopup(true);
            else settings.Hide();

            if (state == GameState.Won) PlayWin();
            else win.Hide();

            if (state == GameState.OutOfArmor)
            {
                _sound.Play(SoundId.PopupOpen);
                outOfArmor.Open(_timer.Elapsed, _timer.Duration, _session.Reward, _session.ReviveCost,
                    _session.ReviveUsed, _session.CanReviveForCoins, _session.CanReviveForAd,
                    _boss.IsBossLevel ? _boss.HealthShare : -1f);
            }
            else outOfArmor.Hide();
        }

        // The reward show goes first, the win screen with the buttons waits behind it.
        private void PlayWin() =>
            hub.PlayWin(_session.Reward, _session.Gains.Stars, WinCaption,
                _session.CanDoubleReward, _session.DoubleReward, OpenWin);

        private string WinCaption => _session.Mode == RunMode.Daily ? "DAILY RUN COMPLETED"
            : _session.Mode == RunMode.BossRush ? "BOSS RUSH COMPLETED"
            : $"LEVEL {_session.Level} COMPLETED";

        private void OpenWin() =>
            win.Open(_session.Level, _progress.Level, _session.Reward, _session.CanDoubleReward,
                _session.EventPrize ?? (_session.BossBonus > 0 ? $"BOSS BONUS +{UIText.Number(_session.BossBonus)}" : null));

        private void RefreshResult()
        {
            if (_session.State == GameState.Won && !hub.UpdateWin(_session.Reward)) OpenWin();
        }

        /// <summary>From the hub: zero starts the next new level, another number replays a passed one.</summary>
        public void Play(int replayLevel)
        {
            if (replayLevel == 0 && _launch.ReplayLevel == 0)
            {
                PlayFromMenu();
                return;
            }
            if (IsBusy) return;

            _launch.ReplayLevel = replayLevel;
            _flow.ForceEnter<EnterLevelFlowState>();
        }

        public void PlayEvent(RunMode mode)
        {
            if (IsBusy) return;

            _launch.Mode = mode;
            _flow.ForceEnter<EnterLevelFlowState>();
        }

        public void RefreshMenu() => menu.Refresh();

        private void PlayFromMenu()
        {
            if (IsBusy) return;

            // The scene behind the menu is already a fresh run, so nothing is reloaded.
            _flow.ForceSetState<EnterLevelFlowState>();
            StartRun();
        }

        private void NextLevel()
        {
            if (IsBusy) return;

            _launch.ReplayLevel = 0;
            _launch.Mode = RunMode.Campaign;
            _flow.ForceEnter<EnterLevelFlowState>();
        }

        // Once per launch, when a gift waits and the tutorial levels are over.
        private bool AutoShowDaily()
        {
            if (_dailyAutoShown || !_progress.CanClaimDaily || FtueRules.IsUnlosable(_progress.Level)) return false;

            _dailyAutoShown = true;
            OpenDaily();
            return true;
        }

        public void OpenDaily()
        {
            if (_session.IsShowingAd || _intro.Pending || door.IsBusy) return;

            if (!dailyGift.IsShown) _sound.Play(SoundId.PopupOpen);
            dailyGift.Open();
        }

        private void CloseDaily()
        {
            if (!_session.IsShowingAd) dailyGift.Hide();
        }

        private void ClaimDaily()
        {
            if (!_session.IsShowingAd) Claim(1);
        }

        private void ClaimDailyDouble() => _session.WatchAd("daily_double", () => Claim(2));

        private void Claim(int times)
        {
            int day = _progress.DailyClaimedCount + 1;
            int coins = _progress.DailyReward * times;
            if (!_progress.TryClaimDaily(times)) return;

            dailyGift.Hide();
            hub.PlayDaily(day, coins);
        }

        private void OpenSettings()
        {
            if (!IsBusy) OpenSettingsPopup(false);
        }

        private void OpenSettingsPopup(bool paused)
        {
            if (!settings.IsShown) _sound.Play(SoundId.PopupOpen);
            settings.Open(paused);
        }

        private void CloseSettings()
        {
            settings.Hide();
            _session.Resume();
        }

        private void OpenPrivacy()
        {
            if (string.IsNullOrEmpty(_settings.PrivacyPolicyUrl))
                Debug.LogWarning("[UI] No privacy policy URL in GameSettings");
            else Application.OpenURL(_settings.PrivacyPolicyUrl);
        }

        public void OpenGarage()
        {
            if (IsBusy) return;

            _sound.Play(SoundId.Whoosh);
            menu.Leave();
            _camera.MoveTo(CameraShot.Garage, GaragePushTime);
            door.Run(_sound, _vibration, () =>
            {
                menu.Hide();
                garage.Open();
            });
        }

        private void CloseGarage()
        {
            if (IsBusy) return;

            bool bought = garage.BoughtSomething || _loadoutChanged;
            door.Run(_sound, _vibration, () =>
            {
                garage.Hide();
                menu.Show();
                menu.Refresh();
                hub.MenuShown(false);
                // Behind the shut door the camera steps back, then comes in as the door rises.
                _camera.Cut(CameraShot.Arrival);
                _camera.MoveTo(CameraShot.Menu, ArrivalTime);
                if (bought) ApplyUpgrades();
            });
        }

        private void OpenLook()
        {
            if (IsBusy) return;

            garage.Hide();
            _camera.Cut(CameraShot.Look);
            look.Open();
        }

        private void CloseLook()
        {
            _loadoutChanged |= look.Changed;
            look.Hide();
            _kit.Apply();
            _camera.Cut(CameraShot.Garage);
            garage.Return();
        }

        private void PlayFromGarage()
        {
            if (IsBusy) return;

            door.Run(_sound, _vibration, () =>
            {
                garage.Hide();
                _camera.Cut(CameraShot.Menu);
                if (garage.BoughtSomething || _loadoutChanged) ApplyUpgrades();
                _flow.ForceSetState<EnterLevelFlowState>();
                StartRun();
            });
        }

        // The car on the road is the one that was waiting: it only has to put the new parts on.
        private void ApplyUpgrades()
        {
            _loadoutChanged = false;
            _run.CopyFrom(_loadout.BuildModifiers(_session.Level));
            _car.ApplyUpgrades();
            _kit.Apply(_progress.GetUpgradeLevel, true);
        }

        private void Retry()
        {
            if (IsBusy) return;

            _session.Abandon();
            _flow.ForceEnter<EnterLevelFlowState>();
        }

        private void GoHome()
        {
            if (IsBusy) return;

            _session.Abandon();
            _flow.ForceEnter<EnterMenuFlowState>();
        }

        private void GoGarage()
        {
            if (IsBusy) return;

            _launch.Garage = true;
            GoHome();
        }

        private void RefreshArmor() => hud.SetArmor(_car.Health, _car.MaxHealth);

        private static void Toggle(UIView view, bool shown)
        {
            if (shown) view.Show();
            else view.Hide();
        }
    }
}
