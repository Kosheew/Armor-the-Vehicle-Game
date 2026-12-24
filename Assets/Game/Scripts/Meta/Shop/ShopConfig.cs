using System;
using UnityEngine;

namespace ArmorRush.Meta
{
    [CreateAssetMenu(fileName = "ShopConfig", menuName = "Settings/ShopConfig")]
    public class ShopConfig : ScriptableObject
    {
        public const string StarterId = "starter_pack";
        public const string NoAdsId = "no_ads";
        public const string SeasonPassId = "season_pass";

        public int unlockLevel = 3;
        [Tooltip("No Ads is offered from this level")]
        public int noAdsLevel = 4;

        [Header("Free coins for an ad")]
        public int freeCoins = 100;
        public int freeCoinsPerDay = 5;

        [Header("Starter pack")]
        public int starterLevel = 4;
        public float starterHours = 48f;
        [Tooltip("How many times it opens by itself, ever")]
        public int starterAutoShows = 3;

        public ShopProduct[] products =
        {
            Product(StarterId, ShopProductKind.Starter, "$2.99", "STARTER PACK", new Reward(6000, 2)),
            Product(NoAdsId, ShopProductKind.NoAds, "$4.99", "NO ADS", new Reward()),
            Product(SeasonPassId, ShopProductKind.SeasonPass, "$5.99", "PREMIUM PASS", new Reward()),
            Product("coins_small", ShopProductKind.Coins, "$0.99", "SMALL", new Reward(1200)),
            Product("coins_medium", ShopProductKind.Coins, "$4.99", "MEDIUM", new Reward(8000), "POPULAR"),
            Product("coins_large", ShopProductKind.Coins, "$9.99", "LARGE", new Reward(18000), "BEST VALUE")
        };

        public ShopProduct Find(string id) => Array.Find(products, product => product.id == id);

        private static ShopProduct Product(string id, ShopProductKind kind, string price, string title, Reward reward,
            string ribbon = "")
        {
            return new ShopProduct
                { id = id, kind = kind, price = price, title = title, reward = reward, ribbon = ribbon };
        }
    }
}
