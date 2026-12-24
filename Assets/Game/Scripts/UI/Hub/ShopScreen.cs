using ArmorRush.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace ArmorRush.UI
{
    /// <summary>Coins, No Ads, the starter bundle and free coins for a video.</summary>
    public class ShopScreen : MetaView
    {
        [SerializeField] private ShopCard starterCard;
        [SerializeField] private TMP_Text starterTime;
        [SerializeField] private Button starterOdds;
        [Tooltip("Everything under the starter card: it moves up when the offer is over")]
        [SerializeField] private RectTransform rest;
        [SerializeField] private float starterHeight;
        [SerializeField] private ShopCard noAdsCard;
        [SerializeField] private ShopCard[] packs;
        [SerializeField] private Button freeButton;
        [SerializeField] private TMP_Text freeText;
        [SerializeField] private TMP_Text freeLeftText;

        private ShopService _shop;
        private StarterOfferService _starter;

        [Inject]
        public void Construct(ShopService shop, StarterOfferService starter)
        {
            _shop = shop;
            _starter = starter;
        }

        protected override void OnBind()
        {
            starterCard.Bind(Hub.Buy);
            noAdsCard.Bind(Hub.Buy);
            foreach (var pack in packs) pack.Bind(Hub.Buy);
            starterOdds.onClick.AddListener(Hub.OpenOdds);
            freeButton.onClick.AddListener(() => Hub.ShowAd("free_coins", () => Hub.ShowGain(_shop.ClaimFreeCoins())));
        }

        protected override void OnRefresh()
        {
            starterCard.gameObject.SetActive(_starter.IsActive);
            rest.anchoredPosition = new Vector2(0f, _starter.IsActive ? 0f : starterHeight);
            starterCard.Show(_shop);
            noAdsCard.Show(_shop, _shop.HasNoAds ? "OWNED" : null);
            foreach (var pack in packs) pack.Show(_shop);
            int left = _shop.FreeCoinsLeft;
            freeText.text = $"FREE +{UIText.Number(_shop.Config.freeCoins)}";
            freeLeftText.text = left > 0 ? $"{left} left today" : "Come back tomorrow";
            freeButton.interactable = left > 0 && !Hub.IsBusy;
            ShowTime();
        }

        public override void Tick()
        {
            if (starterCard.gameObject.activeSelf != _starter.IsActive) Refresh();
            else ShowTime();
        }

        private void ShowTime() => starterTime.text = $"ENDS IN {UIText.Clock(_starter.SecondsLeft)}";
    }
}
