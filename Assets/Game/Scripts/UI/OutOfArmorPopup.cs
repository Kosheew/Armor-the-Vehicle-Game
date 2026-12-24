using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>The lost run: how far it got, a revive for an ad or coins, retry or home.</summary>
    public class OutOfArmorPopup : UIView
    {
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text survivedText;
        [SerializeField] private TMP_Text cheerText;
        [SerializeField] private Image progressFill;
        [SerializeField] private TMP_Text reviveText;
        [SerializeField] private Image reviveIcon;
        [SerializeField] private Sprite adIcon;
        [SerializeField] private Sprite coinIcon;
        [SerializeField] private Button reviveButton;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button homeButton;

        public void Bind(Action revive, Action retry, Action home)
        {
            reviveButton.onClick.AddListener(() => revive());
            retryButton.onClick.AddListener(() => retry());
            homeButton.onClick.AddListener(() => home());
        }

        public void Open(float elapsed, float duration, int coins, int reviveCost, bool byAd, bool offered, bool affordable,
            float bossLeft = -1f)
        {
            float progress = duration > 0 ? elapsed / duration : 0f;

            coinsText.text = UIText.Number(coins);
            if (bossLeft >= 0f)
            {
                // A boss level: the bar shows what is left of the boss, not the time.
                survivedText.text = $"Boss HP left: {Mathf.CeilToInt(bossLeft * 100f)}%";
                progressFill.fillAmount = bossLeft;
                cheerText.text = bossLeft < 0.3f ? "Almost down! Try again!" : "Upgrade your car and try again!";
            }
            else
            {
                survivedText.text = $"You survived {Mathf.FloorToInt(elapsed)} / {Mathf.RoundToInt(duration)} s";
                progressFill.fillAmount = progress;
                cheerText.text = progress > 0.6f ? "So close to the safe zone!" : "Upgrade your car and try again!";
            }

            reviveText.text = byAd ? "REVIVE" : $"REVIVE {UIText.Number(reviveCost)}";
            reviveIcon.sprite = byAd ? adIcon : coinIcon;
            reviveButton.gameObject.SetActive(offered);
            reviveButton.interactable = affordable;
            Show();
        }
    }
}
