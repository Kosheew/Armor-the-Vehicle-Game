using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    public class HudScreen : UIView
    {
        private const float HintTime = 3f;
        private const float LowArmor = 0.3f;

        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private TMP_Text safeZoneText;
        [SerializeField] private TMP_Text armorText;
        [SerializeField] private Image safeZoneFill;
        [SerializeField] private Image armorFill;
        [SerializeField] private Sprite armorSprite;
        [SerializeField] private Sprite lowArmorSprite;
        [SerializeField] private Button pauseButton;
        [SerializeField] private GameObject aimHint;

        private int _shownSecond = -1;
        private int _shownPercent = -1;

        public void Bind(Action pause) => pauseButton.onClick.AddListener(() => pause());

        public void SetCoins(int coins) => coinsText.text = UIText.Number(coins);

        public void SetArmor(int current, int max)
        {
            float share = max > 0 ? (float)current / max : 0f;
            armorFill.fillAmount = share;
            armorFill.sprite = share < LowArmor ? lowArmorSprite : armorSprite;
            armorText.text = $"{current} / {max}";
        }

        public void SetTime(float progress, float remaining, float elapsed)
        {
            safeZoneFill.fillAmount = progress;
            aimHint.SetActive(elapsed < HintTime);

            // Texts are rebuilt only when the shown number changes.
            int second = Mathf.CeilToInt(remaining);
            if (second != _shownSecond)
            {
                _shownSecond = second;
                timeText.text = second.ToString();
            }

            int percent = Mathf.FloorToInt(progress * 100f);
            if (percent == _shownPercent) return;
            _shownPercent = percent;
            safeZoneText.text = $"SAFE ZONE {percent}%";
        }
    }
}
