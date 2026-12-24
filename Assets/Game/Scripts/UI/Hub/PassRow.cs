using System;
using ArmorRush.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>One tier of the season pass. A few rows go round while the list scrolls.</summary>
    public class PassRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text tierText;
        [SerializeField] private Image tierPlate;
        [SerializeField] private Sprite reached;
        [SerializeField] private Sprite ahead;
        [SerializeField] private PassCell free;
        [SerializeField] private PassCell premium;

        /// <summary>The tier on the row, zero while it holds none.</summary>
        public int Tier { get; private set; }

        public void Bind(Action<int, bool> claim)
        {
            free.Bind(() => claim(Tier, false));
            premium.Bind(() => claim(Tier, true));
        }

        public void Show(int tier, float y, SeasonPassService pass)
        {
            Tier = tier;
            var rect = (RectTransform)transform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
            tierText.text = tier.ToString();
            tierPlate.sprite = tier <= pass.Tier ? reached : ahead;
            free.Show(pass.RewardOf(tier, false), pass.IsClaimed(tier, false), pass.CanClaim(tier, false));
            premium.Show(pass.RewardOf(tier, true), pass.IsClaimed(tier, true), pass.CanClaim(tier, true));
        }
    }
}
