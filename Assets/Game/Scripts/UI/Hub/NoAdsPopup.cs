using ArmorRush.Meta;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace ArmorRush.UI
{
    /// <summary>Removes the pop-up ads forever; rewarded videos stay the player's choice.</summary>
    public class NoAdsPopup : MetaView
    {
        [SerializeField] private ShopCard card;
        [SerializeField] private Button restoreButton;

        private ShopService _shop;

        [Inject]
        public void Construct(ShopService shop) => _shop = shop;

        protected override void OnBind()
        {
            card.Bind(Hub.Buy);
            restoreButton.onClick.AddListener(Hub.RestorePurchases);
            // Google Play gives owned goods back by itself, only Apple asks for a button.
            restoreButton.gameObject.SetActive(Application.platform != RuntimePlatform.Android);
        }

        protected override void OnRefresh() => card.Show(_shop, _shop.HasNoAds ? "ADS REMOVED" : null);
    }
}
