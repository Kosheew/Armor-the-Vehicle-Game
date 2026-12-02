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
        [SerializeField] private Image progressFill;
        [SerializeField] private Button buyButton;

        public void Bind(Action<UpgradeType> buy) => buyButton.onClick.AddListener(() => buy(type));

        public void Refresh(ProgressService progress, GarageStats stats)
        {
            bool maxed = progress.IsMaxed(type);
            int level = progress.GetUpgradeLevel(type);

            levelText.text = $"LV {level}";
            valueText.text = maxed
                ? Format(progress.GetBonus(type), stats)
                : $"{Format(progress.GetBonus(type), stats)} > {Format(progress.GetBonus(type, 1), stats)}";
            progressFill.fillAmount = progress.GetUpgradeProgress(type);
            costText.text = maxed ? "MAX" : progress.GetUpgradeCost(type).ToString();
            buyButton.interactable = !maxed && progress.Coins >= progress.GetUpgradeCost(type);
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
