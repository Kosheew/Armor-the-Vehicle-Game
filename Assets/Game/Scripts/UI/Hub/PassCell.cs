using System;
using ArmorRush.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>The reward of one track on one tier of the season pass.</summary>
    public class PassCell : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text amount;
        [SerializeField] private GameObject check;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private Button claimButton;
        [SerializeField] private Sprite coins;
        [SerializeField] private Sprite chest;

        public void Bind(Action claim) => claimButton.onClick.AddListener(() => claim());

        public void Show(Reward reward, bool claimed, bool ready)
        {
            bool isChest = reward.coins <= 0;
            icon.sprite = isChest ? chest : coins;
            icon.transform.localScale = Vector3.one * (isChest ? 0.733f : 1f);
            amount.text = isChest ? $"x{reward.chests}" : reward.coins.ToString();
            check.SetActive(claimed);
            lockIcon.SetActive(!claimed && !ready);
            claimButton.gameObject.SetActive(ready);
        }
    }
}
