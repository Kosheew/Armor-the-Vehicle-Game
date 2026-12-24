using System;
using System.Globalization;
using ArmorRush.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    public class UpgradeRow : MonoBehaviour
    {
        [SerializeField] private UpgradeType type;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text valueText;
        [SerializeField] private TMP_Text costText;
        [SerializeField] private ProgressBar progress;
        [SerializeField] private Image progressFill;
        [SerializeField] private Button buyButton;
        [SerializeField] private GameObject costIcon;
        [SerializeField] private Sprite buyingFill;
        [SerializeField] private Sprite maxedFill;
        [SerializeField] private Sprite lockedSprite;
        [SerializeField] private Sprite maxedSprite;
        [SerializeField] private Material lockedStyle;
        [SerializeField] private Material maxedStyle;

        private const float CostSize = 54f;
        private const float MaxedSize = 58f;
        private const float CelebrateTime = 0.32f;
        private static readonly Color TooExpensive = new Color(1f, 0.353f, 0.412f, 1f);

        private float _celebrate = 1f;
        private Material _priceStyle;

        public UpgradeType Type => type;
        public RectTransform BuyRect => (RectTransform)buyButton.transform;

        public void Bind(Action<UpgradeType> buy) => buyButton.onClick.AddListener(() => buy(type));

        /// <summary>A short swell of the card that was just paid for.</summary>
        public void Celebrate() => _celebrate = 0f;

        private void Update()
        {
            if (_celebrate >= 1f) return;

            _celebrate = Mathf.Min(1f, _celebrate + Time.unscaledDeltaTime / CelebrateTime);
            transform.localScale = Vector3.one * (1f + Mathf.Sin(_celebrate * Mathf.PI) * 0.06f);
        }

        private void OnDisable()
        {
            _celebrate = 1f;
            transform.localScale = Vector3.one;
        }

        public void Refresh(ProgressService meta, GarageStats stats)
        {
            bool maxed = meta.IsMaxed(type);
            int level = meta.GetUpgradeLevel(type);

            levelText.text = $"LV {level}";
            valueText.text = maxed
                ? Format(meta.GetBonus(type), stats)
                : $"{Format(meta.GetBonus(type), stats)} > {Format(meta.GetBonus(type, 1), stats)}";
            progress.Show(meta.GetUpgradeProgress(type));
            progressFill.sprite = maxed ? maxedFill : buyingFill;
            bool affordable = !maxed && meta.Coins >= meta.GetUpgradeCost(type);
            costText.text = maxed ? "MAX" : UIText.Number(meta.GetUpgradeCost(type));
            costText.fontSize = maxed ? MaxedSize : CostSize;
            costText.color = maxed || affordable ? Color.white : TooExpensive;
            if (_priceStyle == null) _priceStyle = costText.fontSharedMaterial;
            costText.fontSharedMaterial = maxed ? maxedStyle : affordable ? _priceStyle : lockedStyle;
            costIcon.SetActive(!maxed);
            buyButton.interactable = affordable;
            buyButton.spriteState = new SpriteState { disabledSprite = maxed ? maxedSprite : lockedSprite };
        }

        private string Format(float bonus, GarageStats stats)
        {
            switch (type)
            {
                case UpgradeType.Armor: return Mathf.RoundToInt(stats.Armor * bonus).ToString();
                case UpgradeType.Damage: return Mathf.RoundToInt(stats.Damage * bonus).ToString();
                case UpgradeType.FireRate: return (stats.Cooldown / bonus).ToString("0.00", CultureInfo.InvariantCulture) + "s";
                default: return "x" + bonus.ToString("0.0", CultureInfo.InvariantCulture);
            }
        }
    }
}
