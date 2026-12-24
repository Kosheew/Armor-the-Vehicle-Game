using ArmorRush.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>Shows what a purchase, a new rank or a road chest has given. Everything on it is already on the account.</summary>
    public class RewardOverlay : MetaView
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private GameObject coins;
        [SerializeField] private TMP_Text coinsAmount;
        [SerializeField] private GameObject chests;
        [SerializeField] private TMP_Text chestsAmount;
        [SerializeField] private float pairOffset = 160f;
        [SerializeField] private Button claimButton;

        public void Fill(string text, Reward reward)
        {
            title.text = text;
            coins.SetActive(reward.coins > 0);
            chests.SetActive(reward.chests > 0);
            coinsAmount.text = $"+{UIText.Number(reward.coins)}";
            chestsAmount.text = $"x{reward.chests}";
            float offset = reward.coins > 0 && reward.chests > 0 ? pairOffset : 0f;
            Move(coins, -offset);
            Move(chests, offset);
        }

        protected override void OnBind() => claimButton.onClick.AddListener(() => Hub.Back());

        protected override void OnRefresh()
        {
        }

        private static void Move(GameObject tile, float x)
        {
            var rect = (RectTransform)tile.transform;
            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
        }
    }
}
