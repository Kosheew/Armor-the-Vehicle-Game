using System;
using ArmorRush.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>The daily gift: seven days with today's lit up, a claim, a double claim for an ad and the time to the next one.</summary>
    public class DailyGiftPopup : UIView
    {
        [SerializeField] private DailyDayTile[] tiles;
        [SerializeField] private Button claimButton;
        [SerializeField] private TMP_Text claimText;
        [SerializeField] private Button doubleButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text nextGiftText;

        private ProgressService _progress;
        private Func<bool> _adReady;
        private int _shownSecond = -1;

        public void Bind(ProgressService progress, Func<bool> adReady, Action claim, Action claimDouble, Action close)
        {
            _progress = progress;
            _adReady = adReady;
            doubleButton.onClick.AddListener(() => claimDouble());
            claimButton.onClick.AddListener(() => claim());
            closeButton.onClick.AddListener(() => close());
        }

        public void Open()
        {
            Refresh();
            Show();
        }

        private void Update()
        {
            var now = DateTime.Now;
            if (now.Second == _shownSecond) return;

            _shownSecond = now.Second;
            nextGiftText.text = $"Next gift in {DailyGiftRules.UntilNextDay(now):hh\\:mm\\:ss}";
            // Midnight brings a gift, and an ad may load, while the popup is open.
            Refresh();
        }

        public void Refresh()
        {
            int claimed = _progress.DailyClaimedCount;
            var rewards = _progress.DailyRewards;
            for (int i = 0; i < tiles.Length; i++)
            {
                var state = i < claimed ? DailyDayState.Claimed
                    : i == claimed && _progress.CanClaimDaily ? DailyDayState.Current
                    : DailyDayState.Upcoming;
                tiles[i].Show(rewards[Math.Min(i, rewards.Length - 1)], state);
            }

            claimButton.interactable = _progress.CanClaimDaily;
            doubleButton.interactable = _progress.CanClaimDaily && _adReady();
            claimText.text = _progress.CanClaimDaily ? "CLAIM" : "TOMORROW";
        }
    }
}
