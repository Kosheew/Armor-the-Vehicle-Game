using System;
using ArmorRush.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    public class MainMenuScreen : UIView
    {
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private DifficultyBadge difficulty;
        [SerializeField] private Button playButton;
        [SerializeField] private Button garageButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button dailyButton;
        [SerializeField] private TMP_Text dailyText;

        private ProgressService _progress;

        public void Bind(ProgressService progress, Action play, Action garage, Action settings, Action claimDaily)
        {
            _progress = progress;
            playButton.onClick.AddListener(() => play());
            garageButton.onClick.AddListener(() => garage());
            settingsButton.onClick.AddListener(() => settings());
            dailyButton.onClick.AddListener(() => claimDaily());
        }

        public void Refresh()
        {
            coinsText.text = UIText.Number(_progress.Coins);
            levelText.text = $"LEVEL {_progress.Level}";
            difficulty.Show(ProgressService.GetDifficulty(_progress.Level));
            dailyButton.interactable = _progress.CanClaimDaily;
            dailyText.text = _progress.CanClaimDaily ? $"+{_progress.DailyReward}" : "DONE";
        }
    }
}
