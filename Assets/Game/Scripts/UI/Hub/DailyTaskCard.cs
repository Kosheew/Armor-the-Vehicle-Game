using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>A line of the daily tasks: what to do, how much is done and the reward or the claim button.</summary>
    public class DailyTaskCard : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private ProgressBar bar;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text pointsText;
        [SerializeField] private Button claimButton;
        [SerializeField] private GameObject reward;
        [SerializeField] private TMP_Text rewardText;
        [SerializeField] private GameObject doneMark;

        public void Bind(Action claim) => claimButton.onClick.AddListener(() => claim());

        public void Show(Sprite picture, string text, int progress, int goal, int coins, int points, bool canClaim, bool claimed)
        {
            if (picture != null) icon.sprite = picture;
            title.text = text;
            bar.Show((float)progress / goal);
            progressText.text = $"{progress} / {goal}";
            pointsText.text = points > 0 ? $"+{points} pass points" : "";
            claimButton.gameObject.SetActive(canClaim);
            reward.SetActive(!canClaim);
            rewardText.text = UIText.Number(coins);
            doneMark.SetActive(claimed);
        }
    }
}
