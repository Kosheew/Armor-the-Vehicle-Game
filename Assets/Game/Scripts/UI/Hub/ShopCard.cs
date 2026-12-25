using System;
using ArmorRush.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>One product of the shop: its amount, its price and the buy button.</summary>
    public class ShopCard : MonoBehaviour
    {
        [SerializeField] private string productId;
        [SerializeField] private Button buyButton;
        [SerializeField] private TMP_Text priceText;
        [Tooltip("Empty when the card shows no amount of coins")]
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text chestsText;

        public string ProductId => productId;

        public void Bind(Action<string> buy) => buyButton.onClick.AddListener(() => buy(productId));

        /// <summary>A product without a working store keeps its price and cannot be tapped.</summary>
        public void Show(ShopService shop, string ownedText = null)
        {
            var product = shop.Config.Find(productId);
            buyButton.interactable = shop.CanBuy(productId);
            priceText.text = ownedText ?? product.price.Replace("$", "$ ");
            if (coinsText != null) coinsText.text = UIText.Number(product.reward.coins);
            if (chestsText != null) chestsText.text = $"x{product.reward.chests}";
        }
    }
}
