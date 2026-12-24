using ArmorRush.Gameplay;
using ArmorRush.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace ArmorRush.UI
{
    /// <summary>The entries of the hub on the menu: the bottom tabs, the side buttons and the chest bar.</summary>
    public class HubNav : MonoBehaviour
    {
        [Header("Bottom tabs")]
        [SerializeField] private HubButton shopTab;
        [SerializeField] private HubButton garageTab;
        [SerializeField] private HubButton homeTab;
        [SerializeField] private HubButton roadTab;
        [SerializeField] private HubButton ranksTab;
        [Header("Side buttons")]
        [SerializeField] private HubButton noAds;
        [SerializeField] private HubButton offer;
        [SerializeField] private HubButton daily;
        [SerializeField] private HubButton spin;
        [SerializeField] private HubButton tasks;
        [SerializeField] private HubButton pass;
        [SerializeField] private HubButton dailyRun;
        [SerializeField] private HubButton bossRush;
        [Header("Chest")]
        [SerializeField] private Button chestButton;
        [SerializeField] private Button oddsButton;
        [SerializeField] private ProgressBar chestBar;
        [SerializeField] private TMP_Text chestText;
        [SerializeField] private GameObject chestBadge;
        [SerializeField] private TMP_Text chestBadgeText;
        [SerializeField] private UIPulse chestPulse;
        [SerializeField] private Button plusButton;

        private ProgressService _progress;
        private ShopService _shop;
        private StarterOfferService _starter;
        private ChestService _chest;
        private DailyTasksService _tasks;
        private LuckyWheelService _wheel;
        private RankService _ranks;
        private RoadService _road;
        private SeasonPassService _pass;
        private RunEventsService _events;

        [Inject]
        public void Construct(ProgressService progress, ShopService shop, StarterOfferService starter, ChestService chest,
            DailyTasksService dailyTasks, LuckyWheelService wheel, RankService ranks, RoadService road,
            SeasonPassService seasonPass, RunEventsService events)
        {
            _events = events;
            _progress = progress;
            _shop = shop;
            _starter = starter;
            _chest = chest;
            _tasks = dailyTasks;
            _wheel = wheel;
            _ranks = ranks;
            _road = road;
            _pass = seasonPass;
        }

        public void Bind(MetaUI hub)
        {
            shopTab.Bind(hub.OpenShop, hub.ShowLocked);
            homeTab.Bind(() => { }, hub.ShowLocked);
            roadTab.Bind(hub.OpenRoad, hub.ShowLocked);
            ranksTab.Bind(hub.OpenRanks, hub.ShowLocked);
            noAds.Bind(hub.OpenNoAds, hub.ShowLocked);
            offer.Bind(hub.OpenStarter, hub.ShowLocked);
            spin.Bind(hub.OpenWheel, hub.ShowLocked);
            tasks.Bind(hub.OpenTasks, hub.ShowLocked);
            pass.Bind(hub.OpenPass, hub.ShowLocked);
            dailyRun.Bind(hub.OpenDailyRun, hub.ShowLocked);
            bossRush.Bind(hub.OpenBossRush, hub.ShowLocked);
            garageTab.Bind(hub.OpenGarage, hub.ShowLocked);
            daily.Bind(hub.OpenDaily, hub.ShowLocked);
            chestButton.onClick.AddListener(hub.OpenChest);
            oddsButton.onClick.AddListener(hub.OpenOdds);
            plusButton.onClick.AddListener(hub.OpenShop);
        }

        public void Refresh()
        {
            int level = _progress.Level;
            shopTab.Show(level, _shop.Config.unlockLevel, 0);
            garageTab.Show(level, 0, 0);
            homeTab.Show(level, 0, 0);
            roadTab.Show(level, 0, _road.ReadyCount);
            ranksTab.Show(level, _ranks.Config.unlockLevel, 0);
            noAds.SetShown(level >= _shop.Config.noAdsLevel && !_shop.HasNoAds);
            tasks.Show(level, _tasks.Config.unlockLevel, _tasks.ReadyCount);
            pass.Show(level, _pass.Config.unlockLevel, _pass.ReadyCount);
            daily.Show(level, 0, 0);
            daily.ShowBadge(_progress.CanClaimDaily ? "!" : null);

            int pending = _chest.Pending;
            chestBar.Show(pending > 0 ? 1f : (float)_chest.Wins / _chest.WinsNeeded);
            chestText.text = pending > 0 ? "TAP TO OPEN" : $"{_chest.Wins} / {_chest.WinsNeeded}";
            chestBadge.SetActive(pending > 0);
            chestBadgeText.text = pending.ToString();
            chestPulse.enabled = pending > 0;
            Tick();
        }

        /// <summary>The timers: once a second.</summary>
        public void Tick()
        {
            offer.SetShown(_starter.IsActive);
            if (_starter.IsActive) offer.ShowLabel(UIText.Clock(_starter.SecondsLeft));
            ShowEvent(dailyRun, RunMode.Daily);
            bossRush.SetShown(_events.IsRunning(RunMode.BossRush));
            ShowEvent(bossRush, RunMode.BossRush);
            spin.Show(_progress.Level, _wheel.Config.unlockLevel, 0);
            if (!_wheel.IsUnlocked) return;
            spin.ShowBadge(_wheel.IsFreeReady ? "!" : null);
            if (!_wheel.IsFreeReady) spin.ShowLabel(UIText.Clock(_wheel.SecondsToFree));
        }

        private void ShowEvent(HubButton entry, RunMode mode)
        {
            int unlock = RunEventsService.UnlockLevel(mode);
            bool open = _events.IsOpen(mode);
            entry.Show(_progress.Level, unlock, 0);
            if (_progress.Level < unlock) return;
            entry.ShowBadge(open ? "!" : null);
            if (!open) entry.ShowLabel(UIText.Clock(_events.SecondsLeft(mode)));
        }
    }
}
