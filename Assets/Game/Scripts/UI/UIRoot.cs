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
        [SerializeField] private MainMenuScreen menu;
        [SerializeField] private HudScreen hud;
        [SerializeField] private DamageNumbers damageNumbers;
        [SerializeField] private SettingsPopup settings;
        [SerializeField] private WinOverlay win;
        [SerializeField] private OutOfArmorPopup outOfArmor;
        [SerializeField] private GarageScreen garage;

        private GameFlowStateMachine _flow;
        private ProgressService _progress;
        private SoundService _sound;
        private HapticsService _haptics;
        private GarageStats _garageStats;
        private GameSession _session;
        private Car _car;
        private RunStats _stats;
        private TimerModel _timer;

        [Inject]
        public void Construct(GameFlowStateMachine flow, ProgressService progress, SoundService sound, HapticsService haptics,
            GameSession session, Car car, RunStats stats, TimerModel timer, GarageStats garageStats)
        {
            _flow = flow;
            _progress = progress;
            _sound = sound;
            _haptics = haptics;
            _session = session;
            _car = car;
            _stats = stats;
            _timer = timer;
            _garageStats = garageStats;
        }

        public void Init()
        {
            menu.Bind(_progress, PlayFromMenu, garage.Open, () => settings.Open(false), ClaimDaily);
            hud.Bind(_session.Pause);
            settings.Bind(_sound, _haptics, CloseSettings, GoHome);
            win.Bind(NextLevel, GoHome, _session.DoubleReward);
            outOfArmor.Bind(_session.Revive, Retry, GoHome);
            garage.Bind(_progress, _garageStats, _sound, _haptics, CloseGarage);

            _session.StateChanged += Show;
            _session.RewardChanged += RefreshResult;
            _car.HealthChanged += RefreshArmor;
            _stats.EnemyHit += damageNumbers.Show;

            RefreshArmor();

            settings.Hide();
            garage.Hide();
            win.Hide();
            outOfArmor.Hide();
            Show(_session.State);
        }

        public void Back()
        {
            if (_flow.IsTransitioning || _session.IsShowingAd) return;

            if (settings.IsShown) CloseSettings();
            else if (garage.IsShown) CloseGarage();
            else if (_session.State == GameState.Playing) _session.Pause();
            else if (_session.State == GameState.Menu) Application.Quit();
            else GoHome();
        }

        private void Update()
        {
            if (_session != null && _session.State == GameState.Playing)
                hud.SetTime(_timer.Progress, _timer.Remaining, _timer.Elapsed);
        }

        private void Show(GameState state)
        {
            Toggle(menu, state == GameState.Menu);
            Toggle(hud, state == GameState.Playing || state == GameState.Paused);

            if (state == GameState.Menu) menu.Refresh();
            else
            {
                hud.SetCoins(_progress.Coins);
                hud.SetTime(_timer.Progress, _timer.Remaining, _timer.Elapsed);
            }

            if (state == GameState.Paused) settings.Open(true);
            else settings.Hide();

            if (state == GameState.Won) OpenWin();
            else win.Hide();

            if (state == GameState.OutOfArmor)
                outOfArmor.Open(_timer.Elapsed, _timer.Duration, _progress.Coins, _session.ReviveCost,
                    _session.ReviveByAd, !_session.ReviveUsed, _session.CanRevive);
            else outOfArmor.Hide();
        }

        private void OpenWin() =>
            win.Open(_session.Level + 1, _progress.Coins, _session.Reward, _session.CanDoubleReward);

        private void RefreshResult()
        {
            if (_session.State == GameState.Won) OpenWin();
        }

        private void PlayFromMenu()
        {
            if (_flow.IsTransitioning) return;

            // The scene behind the menu is already a fresh run, so nothing is reloaded.
            _flow.ForceSetState<EnterLevelFlowState>();
            _session.Play();
        }

        private void NextLevel()
        {
            if (!_flow.IsTransitioning && !_session.IsShowingAd) _flow.ForceEnter<EnterLevelFlowState>();
        }

        private void ClaimDaily()
        {
            if (!_progress.TryClaimDaily()) return;

            _sound.Play(SoundId.Coin);
            _haptics.Play(HapticId.Success);
            menu.Refresh();
        }

        private void CloseSettings()
        {
            settings.Hide();
            _session.Resume();
        }

        private void CloseGarage()
        {
            // Upgrades are applied when a run is built, so a purchase rebuilds the scene.
            if (garage.BoughtSomething) GoHome();
            else garage.Hide();
        }

        private void Retry()
        {
            if (_flow.IsTransitioning || _session.IsShowingAd) return;

            _session.Abandon();
            _flow.ForceEnter<EnterLevelFlowState>();
        }

        private void GoHome()
        {
            if (_flow.IsTransitioning || _session.IsShowingAd) return;

            _session.Abandon();
            _flow.ForceEnter<EnterMenuFlowState>();
        }

        private void RefreshArmor() => hud.SetArmor(_car.Health, _car.MaxHealth);

        private static void Toggle(UIView view, bool shown)
        {
            if (shown) view.Show();
            else view.Hide();
        }
    }
}
