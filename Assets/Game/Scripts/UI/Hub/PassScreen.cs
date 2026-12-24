using ArmorRush.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace ArmorRush.UI
{
    /// <summary>The season pass: thirty tiers with a free and a premium reward each.</summary>
    public class PassScreen : MetaView
    {
        private const float RowStep = 250f;

        [SerializeField] private TMP_Text tierText;
        [SerializeField] private ProgressBar bar;
        [SerializeField] private TMP_Text barText;
        [SerializeField] private TMP_Text daysText;
        [SerializeField] private Button buyButton;
        [SerializeField] private TMP_Text buyText;
        [SerializeField] private Button adButton;
        [SerializeField] private TMP_Text adText;
        [SerializeField] private ScrollRect scroll;
        [Tooltip("One more than fits on the screen: they go round while the list scrolls")]
        [SerializeField] private PassRow[] rows;

        private SeasonPassService _pass;
        private ShopService _shop;

        [Inject]
        public void Construct(SeasonPassService pass, ShopService shop)
        {
            _pass = pass;
            _shop = shop;
        }

        /// <summary>Opens with the player's tier on the second row.</summary>
        public override void Show()
        {
            float hidden = Mathf.Max(0f, scroll.content.rect.height - scroll.viewport.rect.height);
            scroll.StopMovement();
            scroll.content.anchoredPosition = new Vector2(0f, Mathf.Clamp((_pass.Tier - 2) * RowStep, 0f, hidden));
            FillRows(true);
            base.Show();
        }

        protected override void OnBind()
        {
            foreach (var row in rows) row.Bind(Claim);
            scroll.onValueChanged.AddListener(_ => FillRows(false));
            buyButton.onClick.AddListener(() => Hub.Buy(ShopConfig.SeasonPassId));
            adButton.onClick.AddListener(() => Hub.ShowAd("pass_points", () => Hub.ShowToast($"+{_pass.AddAdPoints()} points")));
        }

        protected override void OnRefresh()
        {
            _pass.Refresh();
            tierText.text = $"TIER {_pass.Tier}";
            bar.Show((float)_pass.PointsInTier / _pass.Config.pointsPerTier);
            barText.text = $"{_pass.PointsInTier} / {_pass.Config.pointsPerTier}";
            daysText.text = $"{_pass.DaysLeft} DAYS LEFT";
            buyText.text = _pass.HasPremium ? "OWNED" : _shop.Config.Find(ShopConfig.SeasonPassId).price.Replace("$", "$ ");
            buyButton.interactable = !_pass.HasPremium && _shop.CanBuy(ShopConfig.SeasonPassId);
            adButton.interactable = _pass.AdsLeft > 0;
            adText.text = $"+{_pass.Config.adPoints} POINTS";
            FillRows(true);
        }

        private void FillRows(bool all)
        {
            int first = Mathf.Clamp(Mathf.FloorToInt(scroll.content.anchoredPosition.y / RowStep), 0,
                _pass.Config.TierCount - rows.Length);
            for (int i = first; i < first + rows.Length; i++)
            {
                var row = rows[i % rows.Length];
                if (all || row.Tier != i + 1) row.Show(i + 1, -i * RowStep, _pass);
            }
        }

        private void Claim(int tier, bool premium) => Hub.ShowGain(_pass.Claim(tier, premium));
    }
}
