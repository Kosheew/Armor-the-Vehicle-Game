using System;
using System.Collections.Generic;
using ArmorRush.Gameplay;
using ArmorRush.Meta;
using ArmorRush.Services;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

namespace ArmorRush.UI
{
    /// <summary>
    /// The hub over the menu: opens its screens, keeps them in a stack for Back, shows rewards and runs the ads and the
    /// purchases of the hub.
    /// </summary>
    public class MetaUI : MonoBehaviour
    {
        [SerializeField] private HubNav nav;
        [SerializeField] private ShopScreen shop;
        [SerializeField] private StarterPopup starter;
        [SerializeField] private NoAdsPopup noAds;
        [SerializeField] private DailyTasksPopup tasks;
        [SerializeField] private WheelScreen wheel;
        [SerializeField] private RoadMapScreen road;
        [SerializeField] private RanksScreen ranks;
        [SerializeField] private PassScreen pass;
        [SerializeField] private ChestOddsPopup odds;
        [SerializeField] private RunEventPopup runEvent;
        [SerializeField] private RewardSequence sequence;
        [SerializeField] private RewardOverlay overlay;
        [SerializeField] private Toast toast;

        private readonly List<MetaView> _open = new List<MetaView>();
        private UIRoot _root;
        private ProgressService _progress;
        private ShopService _shop;
        private StarterOfferService _offer;
        private ChestService _chest;
        private DailyTasksService _tasks;
        private LuckyWheelService _wheel;
        private RankService _ranks;
        private SeasonPassService _pass;
        private IRewardedAds _ads;
        private IAnalytics _analytics;
        private ISoundService _sound;
        private IVibrationService _vibration;
        private bool _adShown;
        private float _nextTick;
        private bool _popUpDue;

        [Inject]
        public void Construct(ProgressService progress, ShopService shopService, StarterOfferService offer,
            ChestService chest, DailyTasksService dailyTasks, LuckyWheelService luckyWheel, RankService rankService,
            SeasonPassService seasonPass, IRewardedAds ads, IAnalytics analytics, ISoundService sound,
            IVibrationService vibration)
        {
            _progress = progress;
            _shop = shopService;
            _offer = offer;
            _chest = chest;
            _tasks = dailyTasks;
            _wheel = luckyWheel;
            _ranks = rankService;
            _pass = seasonPass;
            _ads = ads;
            _analytics = analytics;
            _sound = sound;
            _vibration = vibration;
        }

        /// <summary>An ad or the store is on the screen: nothing else may start.</summary>
        public bool IsBusy => _adShown || _shop.IsBusy;

        public void Init(UIRoot root)
        {
            _root = root;
            foreach (var view in new MetaView[] { shop, starter, noAds, tasks, wheel, road, ranks, pass, odds, runEvent, overlay })
            {
                view.Bind(this);
                view.Hide();
            }
            sequence.Bind(_sound, _vibration);
            sequence.Hide();
            toast.gameObject.SetActive(false);
            nav.Bind(this);
        }

        // Navigation

        /// <summary>The menu is on the screen again. At most one popup opens by itself per arrival.</summary>
        public void MenuShown(bool canPopUp)
        {
            _offer.Refresh();
            if (_pass.IsUnlocked) _pass.Refresh();
            nav.Refresh();
            _popUpDue = canPopUp;
        }

        // Called when the way to the menu is over: before that nothing opens, and the news would be lost.
        private void ShowNews()
        {
            _popUpDue = false;
            if (_open.Count > 0 || sequence.IsShown) return;
            if (_ranks.UnseenTier >= 0) ShowRankUp();
            else if (!_pass.LastPayout.IsEmpty)
            {
                var owed = _pass.LastPayout;
                _pass.ClearLastPayout();
                ShowReward("SEASON REWARDS", owed);
            }
            else if (_offer.ShouldAutoShow)
            {
                _offer.MarkAutoShown();
                Open(starter);
            }
        }

        /// <summary>Android Back and the close buttons. False when nothing of the hub was open.</summary>
        public bool Back()
        {
            if (IsBusy) return true;
            if (sequence.IsShown)
            {
                sequence.Skip();
                return true;
            }
            if (_open.Count == 0) return false;
            if (_open[_open.Count - 1].HoldsBack) return true;
            _sound.Play(SoundId.Click);
            CloseTop();
            return true;
        }

        public void CloseAll()
        {
            _popUpDue = false;
            sequence.Hide();
            foreach (var view in _open) view.Hide();
            _open.Clear();
        }

        public void OpenShop()
        {
            if (Unlocked(_shop.Config.unlockLevel) && Open(shop)) _analytics.TrackSafely("shop_open");
        }

        public void OpenStarter()
        {
            if (Open(starter)) _analytics.TrackSafely("offer_shown", ("offer", ShopConfig.StarterId));
        }

        public void OpenNoAds()
        {
            if (Open(noAds)) _analytics.TrackSafely("shop_product_view", ("product", ShopConfig.NoAdsId));
        }

        public void OpenTasks() => Open(tasks);
        public void OpenWheel() => Open(wheel);
        public void OpenRanks() => Open(ranks);
        public void OpenOdds() => Open(odds);

        public void OpenDailyRun() => OpenEvent(RunMode.Daily);
        public void OpenBossRush() => OpenEvent(RunMode.BossRush);

        private void OpenEvent(RunMode mode)
        {
            runEvent.Mode = mode;
            if (Open(runEvent)) _analytics.TrackSafely("event_open", ("mode", mode.ToString().ToLowerInvariant()));
        }

        public void OpenRoad()
        {
            if (Open(road)) _analytics.TrackSafely("chapter_open");
        }

        public void OpenPass()
        {
            if (Open(pass)) _analytics.TrackSafely("pass_open", ("tier", _pass.Tier));
        }

        public void OpenGarage()
        {
            if (!IsBusy) _root.OpenGarage();
        }

        public void OpenDaily()
        {
            if (!IsBusy) _root.OpenDaily();
        }

        /// <summary>Zero plays the next new level, another number replays a passed one.</summary>
        public void Play(int replayLevel)
        {
            if (!IsBusy) _root.Play(replayLevel);
        }

        public void PlayEvent(RunMode mode)
        {
            if (!IsBusy) _root.PlayEvent(mode);
        }

        // Money

        /// <summary>The reward is given only when the video was watched to the end.</summary>
        public void ShowAd(string placement, Action onReward)
        {
            if (IsBusy) return;
            if (_ads.IsReady) ShowAdAsync(placement, onReward).Forget();
            else ShowToast("No video right now. Try again later");
        }

        public void Buy(string productId)
        {
            if (_shop.CanBuy(productId)) BuyAsync(productId).Forget();
        }

        public void RestorePurchases()
        {
            if (!IsBusy) RestoreAsync().Forget();
        }

        // Rewards

        /// <summary>Takes the oldest waiting chest; without one the odds panel tells how to earn it.</summary>
        public void OpenChest()
        {
            if (IsBusy || sequence.IsShown) return;
            if (_chest.Pending == 0)
            {
                OpenOdds();
                return;
            }
            int coins = 0;
            Play(new RewardShow
            {
                Kind = RewardKind.Chest,
                Title = "WIN CHEST",
                Open = () => new Reward(coins = _chest.Open()),
                Upper = "CLAIM X2",
                UpperReady = () => _chest.CanOfferDouble && _ads.IsReady,
                UpperTap = () => ShowAd("chest_double", () =>
                {
                    _chest.Double(coins);
                    sequence.SetReward(new Reward(coins * 2));
                }),
                Closed = Changed
            });
        }

        /// <summary>The coins are already on the account, the gift only shows them.</summary>
        public void PlayDaily(int day, int coins)
        {
            Play(new RewardShow
            {
                Kind = RewardKind.Gift,
                Title = "DAILY GIFT",
                Caption = $"DAY {day} reward",
                Reward = new Reward(coins),
                Closed = Changed
            });
        }

        public void PlayWin(int coins, int stars, string caption, bool canDouble, Action doubleReward, Action closed)
        {
            Play(new RewardShow
            {
                Kind = RewardKind.Win,
                Title = "YOU WIN!",
                Caption = caption,
                Reward = new Reward(coins),
                Stars = stars,
                AutoOpen = true,
                Upper = "CLAIM X2",
                UpperReady = () => canDouble,
                UpperTap = doubleReward,
                Closed = closed
            });
        }

        /// <summary>False when the win show is over and the win screen has to show the new reward itself.</summary>
        public bool UpdateWin(int coins)
        {
            if (!sequence.IsShown) return false;
            sequence.SetReward(new Reward(coins));
            return true;
        }

        public void PlayWheel(int segment, Action spinAgain)
        {
            sequence.SetWheel(_wheel.Config.segments, segment);
            Play(new RewardShow
            {
                Kind = RewardKind.Wheel,
                Title = "LUCKY SPIN",
                Caption = "Lucky Spin prize",
                Reward = _wheel.Config.segments[segment].reward,
                AutoOpen = true,
                Upper = "SPIN AGAIN",
                UpperReady = () => _wheel.AdSpinsLeft > 0 && _ads.IsReady,
                UpperTap = spinAgain,
                Closed = Changed
            });
        }

        public void CloseSequence() => sequence.Hide();

        /// <summary>The rewards popup, for what was already given.</summary>
        public void ShowReward(string title, Reward reward)
        {
            overlay.Fill(title, reward);
            Open(overlay);
            _vibration.Play(VibrationId.Success);
            Changed();
        }

        /// <summary>A small claim: a coin sound and a line, the screen stays.</summary>
        public void ShowGain(int coins) => ShowGain(new Reward(coins));

        public void ShowGain(Reward reward)
        {
            if (reward.IsEmpty) return;
            _sound.Play(SoundId.Coin);
            _vibration.Play(VibrationId.Coin);
            ShowToast(reward.coins > 0 ? $"+{UIText.Number(reward.coins)} coins" : "+1 chest. Open it in the menu!");
            Changed();
        }

        public void ShowToast(string text) => toast.Show(text);

        public void ShowLocked(int level)
        {
            _sound.Play(SoundId.Denied);
            ShowToast($"Opens at level {level}");
        }

        /// <summary>Something was earned, spent or claimed: every number on the screen is read again.</summary>
        public void Changed()
        {
            if (_open.Count > 0) _open[_open.Count - 1].Refresh();
            nav.Refresh();
            _root.RefreshMenu();
        }

        private void Update()
        {
            if (_root == null) return;
            if (_popUpDue && !IsBusy && !_root.IsBusy) ShowNews();
            if (Time.unscaledTime < _nextTick) return;
            _nextTick = Time.unscaledTime + 1f;
            if (_open.Count > 0) _open[_open.Count - 1].Tick();
            else if (nav.isActiveAndEnabled) nav.Tick();
        }

        private bool Unlocked(int level)
        {
            if (_progress.Level >= level) return true;
            ShowLocked(level);
            return false;
        }

        private bool Open(MetaView view)
        {
            if (IsBusy || _root.IsBusy || sequence.IsShown || _open.Contains(view)) return false;
            _open.Add(view);
            view.transform.SetAsLastSibling();
            view.Refresh();
            view.Show();
            _sound.Play(SoundId.PopupOpen);
            return true;
        }

        private void CloseTop()
        {
            var top = _open[_open.Count - 1];
            _open.RemoveAt(_open.Count - 1);
            top.Hide();
            Changed();
        }

        private void Play(RewardShow show)
        {
            sequence.transform.SetAsLastSibling();
            sequence.Play(show);
        }

        private void ShowRankUp()
        {
            var tier = _ranks.Config.tiers[_ranks.UnseenTier];
            _ranks.MarkTierSeen();
            ShowReward($"{tier.name} LEAGUE", new Reward(tier.coins));
        }

        private async UniTaskVoid ShowAdAsync(string placement, Action onReward)
        {
            _adShown = true;
            bool watched;
            try
            {
                watched = await _ads.ShowAsync(placement);
            }
            finally
            {
                _adShown = false;
            }
            if (this == null || !watched) return;
            _analytics.TrackSafely("ad_reward", ("placement", placement));
            onReward();
            Changed();
        }

        private async UniTaskVoid BuyAsync(string productId)
        {
            var product = _shop.Config.Find(productId);
            var buying = _shop.BuyAsync(productId);
            // The store window is up: the buttons go grey.
            Changed();
            bool bought = await buying;
            if (this == null) return;
            if (!bought)
            {
                Changed();
                ShowToast(productId == ShopConfig.NoAdsId ? "Could not remove ads. Try again." : "The purchase did not go through");
                return;
            }
            // A popup that sells one thing has nothing more to say.
            if (_open.Count > 0 && (_open[_open.Count - 1] == starter || _open[_open.Count - 1] == noAds)) CloseTop();
            if (product.reward.IsEmpty)
            {
                _sound.Play(SoundId.Upgrade);
                _vibration.Play(VibrationId.Success);
                ShowToast(productId == ShopConfig.NoAdsId ? "Ads removed. Thank you!" : "Premium pass is open!");
                Changed();
            }
            else ShowReward("REWARDS!", product.reward);
        }

        private async UniTaskVoid RestoreAsync()
        {
            bool found = await _shop.RestoreAsync();
            if (this == null) return;
            ShowToast(found ? "Purchases restored" : "Nothing to restore");
            Changed();
        }
    }
}
