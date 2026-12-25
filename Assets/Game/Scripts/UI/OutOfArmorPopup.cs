using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>The lost run: how far it got, what it earned, a revive for coins or an ad, retry or the garage.</summary>
    public class OutOfArmorPopup : UIView
    {
        private static readonly Color Warning = new Color32(0xFF, 0x5A, 0x68, 0xFF);
        private static readonly Color Note = new Color32(0xC9, 0xC4, 0xD8, 0xFF);
        private static readonly Color Disabled = new Color32(0xB9, 0xC0, 0xD8, 0xFF);

        [SerializeField] private TMP_Text survivedText;
        [SerializeField] private TMP_Text cheerText;
        [SerializeField] private ProgressBar progressBar;
        [SerializeField] private TMP_Text rewardText;
        [SerializeField] private TMP_Text orText;
        [SerializeField] private TMP_Text coinReviveText;
        [SerializeField] private TMP_Text adReviveText;
        [SerializeField, Tooltip("The text style of a revive that is not available")] private Material disabledStyle;
        [SerializeField] private Button coinReviveButton;
        [SerializeField] private Button adReviveButton;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button garageButton;
        [SerializeField] private Button closeButton;

        private Material _coinStyle, _adStyle;

        public void Bind(Action reviveForCoins, Action reviveForAd, Action retry, Action garage, Action close)
        {
            _coinStyle = coinReviveText.fontSharedMaterial;
            _adStyle = adReviveText.fontSharedMaterial;
            coinReviveButton.onClick.AddListener(() => reviveForCoins());
            adReviveButton.onClick.AddListener(() => reviveForAd());
            retryButton.onClick.AddListener(() => retry());
            garageButton.onClick.AddListener(() => garage());
            closeButton.onClick.AddListener(() => close());
        }

        public void Open(float elapsed, float duration, int reward, int reviveCost, bool reviveUsed, bool forCoins,
            bool forAd, float bossLeft = -1f)
        {
            if (bossLeft >= 0f)
            {
                // A boss level: the bar shows what is left of the boss, not the time.
                survivedText.text = $"Boss HP left: {Mathf.CeilToInt(bossLeft * 100f)}%";
                progressBar.Show(bossLeft);
                cheerText.text = bossLeft < 0.3f ? "Almost down! Try again!" : "Upgrade your car and try again!";
            }
            else
            {
                float progress = duration > 0 ? elapsed / duration : 0f;
                survivedText.text = $"You survived {Mathf.FloorToInt(elapsed)} / {Mathf.RoundToInt(duration)} s";
                progressBar.Show(progress);
                cheerText.text = progress > 0.6f ? "So close to the safe zone!" : "Upgrade your car and try again!";
            }

            rewardText.text = $"+{UIText.Number(reward)}";
            coinReviveText.text = $"REVIVE  {UIText.Number(reviveCost)}";
            // A revive that is not available stays in its place, greyed.
            Enable(coinReviveButton, coinReviveText, _coinStyle, forCoins);
            Enable(adReviveButton, adReviveText, _adStyle, forAd);
            orText.text = reviveUsed ? "Revive already used" : forCoins ? "or" : "Not enough coins";
            orText.color = forCoins ? Note : Warning;
            Show();
        }

        private void Enable(Button button, TMP_Text text, Material style, bool on)
        {
            button.interactable = on;
            text.color = on ? Color.white : Disabled;
            text.fontSharedMaterial = on ? style : disabledStyle;
        }
    }
}
