using System;
using ArmorRush.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>The daily gift: a strip of seven days with today's highlighted and a claim button.</summary>
    public class DailyGiftPopup : UIView
    {
        [SerializeField] private DailyDayTile[] tiles;
        [SerializeField] private Button claimButton;
        [SerializeField] private TMP_Text claimText;
        [SerializeField] private Button closeButton;

        private ProgressService _progress;

        public void Bind(ProgressService progress, Action claim, Action close)
        {
            _progress = progress;
            claimButton.onClick.AddListener(() => claim());
            closeButton.onClick.AddListener(() => close());
        }

        public void Open()
        {
            Refresh();
            Show();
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
            claimText.text = _progress.CanClaimDaily ? "CLAIM" : "TOMORROW";
        }
    }
}
