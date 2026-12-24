using ArmorRush.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace ArmorRush.UI
{
    /// <summary>The one-time starter pack with the timer it really has.</summary>
    public class StarterPopup : MetaView
    {
        [SerializeField] private ShopCard card;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private Button oddsButton;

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
            card.Bind(Hub.Buy);
            oddsButton.onClick.AddListener(Hub.OpenOdds);
        }

        protected override void OnRefresh()
        {
            card.Show(_shop);
            Tick();
        }

        public override void Tick()
        {
            timeText.text = $"ENDS IN {UIText.Clock(_starter.SecondsLeft)}";
            if (!_starter.IsActive && !Hub.IsBusy && IsShown) Hub.Back();
        }
    }
}
