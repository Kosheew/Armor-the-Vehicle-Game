using System;
using ArmorRush.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    public class WinOverlay : UIView
    {
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text rewardText;
        [SerializeField] private TMP_Text nextText;
        [SerializeField] private DifficultyBadge difficulty;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button claimButton;
        [SerializeField] private Button homeButton;

        public void Bind(Action next, Action home, Action claim)
        {
            claimButton.onClick.AddListener(() => claim());
            nextButton.onClick.AddListener(() => next());
            homeButton.onClick.AddListener(() => home());
        }

        public void Open(int nextLevel, int coins, int reward, bool canDouble)
        {
            claimButton.gameObject.SetActive(canDouble);
            coinsText.text = UIText.Number(coins);
            rewardText.text = $"+{UIText.Number(reward)}";
            nextText.text = $"LEVEL {nextLevel}";
            difficulty.Show(ProgressService.GetDifficulty(nextLevel));
            Show();
        }
    }
}
