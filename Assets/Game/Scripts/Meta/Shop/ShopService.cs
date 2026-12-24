using System;
using ArmorRush.Services;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace ArmorRush.Meta
{
    /// <summary>Purchases and the free coins. Goods are given only for a confirmed transaction, and once per transaction.</summary>
    public class ShopService
    {
        private readonly SaveService _save;
        private readonly ShopConfig _config;
        private readonly IStore _store;
        private readonly RewardService _rewards;
        private readonly ProgressService _progress;
        private readonly StarterOfferService _starter;
        private readonly SeasonPassService _pass;
        private readonly MetaClock _clock;
        private readonly IAnalytics _analytics;

        public ShopService(SaveService save, ShopConfig config, IStore store, RewardService rewards, ProgressService progress,
            StarterOfferService starter, SeasonPassService pass, MetaClock clock, IAnalytics analytics)
        {
            _save = save;
            _config = config;
            _store = store;
            _rewards = rewards;
            _progress = progress;
            _starter = starter;
            _pass = pass;
            _clock = clock;
            _analytics = analytics;
        }

        public ShopConfig Config => _config;
        public bool IsUnlocked => _progress.Level >= _config.unlockLevel;
        public bool HasNoAds => _save.Data.noAdsOwned;

        /// <summary>A purchase or a restore is waiting for the store.</summary>
        public bool IsBusy { get; private set; }

        public int FreeCoinsLeft =>
            Math.Max(0, _config.freeCoinsPerDay - (_clock.Today > _save.Data.freeCoinsDay ? 0 : _save.Data.freeCoinsToday));

        public bool CanBuy(string productId)
        {
            var product = _config.Find(productId);
            if (product == null || !_store.IsReady || IsBusy) return false;

            switch (product.kind)
            {
                case ShopProductKind.NoAds: return !HasNoAds;
                case ShopProductKind.Starter: return _starter.IsActive;
                case ShopProductKind.SeasonPass: return _pass.IsUnlocked && !_pass.HasPremium;
                default: return true;
            }
        }

        /// <summary>True when the goods were given.</summary>
        public async UniTask<bool> BuyAsync(string productId)
        {
            if (!CanBuy(productId)) return false;

            IsBusy = true;
            _analytics.TrackSafely("iap_start", ("product", productId));
            try
            {
                string transaction = await _store.BuyAsync(productId);
                if (Deliver(productId, transaction))
                {
                    _analytics.TrackSafely("iap_success", ("product", productId));
                    return true;
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Shop] {productId} was not bought: {exception.Message}");
            }
            finally
            {
                IsBusy = false;
            }

            _analytics.TrackSafely("iap_fail", ("product", productId));
            return false;
        }

        /// <summary>
        /// Gives the goods of a confirmed transaction. A transaction seen before gives nothing, so the store may report it
        /// again after a crash. The transaction, the entitlement and the coins are written by one save.
        /// </summary>
        public bool Deliver(string productId, string transaction)
        {
            var product = _config.Find(productId);
            var data = _save.Data;
            if (product == null || string.IsNullOrEmpty(transaction) || data.iapTransactions.Contains(transaction))
                return false;

            // First of all, because it may close an old season with a save of its own.
            if (product.kind == ShopProductKind.SeasonPass) _pass.GivePremium();

            data.iapTransactions.Add(transaction);
            if (product.kind == ShopProductKind.NoAds) data.noAdsOwned = true;
            else if (product.kind == ShopProductKind.Starter) _starter.MarkPurchased();
            _rewards.Grant("iap_" + productId, product.reward);
            return true;
        }

        /// <summary>True when the account owned something. Only No Ads is kept forever.</summary>
        public async UniTask<bool> RestoreAsync()
        {
            if (!_store.IsReady || IsBusy) return false;

            IsBusy = true;
            try
            {
                bool found = false;
                foreach (string id in await _store.RestoreAsync()) found |= id == ShopConfig.NoAdsId;
                if (found)
                {
                    _save.Data.noAdsOwned = true;
                    _save.Save();
                }

                _analytics.TrackSafely("iap_restore", ("found", found));
                return found;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Shop] restore failed: {exception.Message}");
                return false;
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>Call after the ad was watched. Returns the coins, 0 when the day's limit is used up.</summary>
        public int ClaimFreeCoins()
        {
            if (FreeCoinsLeft == 0) return 0;

            var data = _save.Data;
            int today = _clock.Today;
            if (today > data.freeCoinsDay)
            {
                data.freeCoinsDay = today;
                data.freeCoinsToday = 0;
            }

            data.freeCoinsToday++;
            _rewards.Grant("free_coins", new Reward(_config.freeCoins));
            _analytics.TrackSafely("free_coins_claim", ("left", FreeCoinsLeft));
            return _config.freeCoins;
        }
    }
}
