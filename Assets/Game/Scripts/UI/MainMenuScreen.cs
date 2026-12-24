using System;
using System.Collections;
using ArmorRush.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>The menu stands over the live scene; leaving it slides its parts off the car.</summary>
    public class MainMenuScreen : UIView
    {
        private const float LeaveTime = 0.34f;

        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private DifficultyBadge difficulty;
        [SerializeField] private Button playButton;
        [SerializeField] private Button garageButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button dailyButton;
        [SerializeField, Tooltip("The plus on the coin plate")] private Button coinsButton;
        [SerializeField] private GameObject dailyBadge;

        private ProgressService _progress;

        public bool IsLeaving { get; private set; }

        public void Bind(ProgressService progress, Action play, Action garage, Action settings, Action openDaily)
        {
            _progress = progress;
            playButton.onClick.AddListener(() => play());
            garageButton.onClick.AddListener(() => garage());
            settingsButton.onClick.AddListener(() => settings());
            dailyButton.onClick.AddListener(() => openDaily());
            // shortcut: no shop yet, the daily gift is the only place that gives coins; open the shop when there is one.
            coinsButton.onClick.AddListener(() => openDaily());
        }

        public void Refresh()
        {
            coinsText.text = UIText.Number(_progress.Coins);
            levelText.text = $"LEVEL {_progress.Level}";
            difficulty.Show(ProgressService.GetDifficulty(_progress.Level));
            dailyBadge.SetActive(_progress.CanClaimDaily);
        }

        /// <summary>Slides everything away and then hides the screen.</summary>
        public void Leave()
        {
            if (!IsShown || IsLeaving) return;

            StartCoroutine(LeaveRoutine());
        }

        private IEnumerator LeaveRoutine()
        {
            IsLeaving = true;
            var group = GetComponent<CanvasGroup>();
            group.interactable = false;
            foreach (var slide in GetComponentsInChildren<UISlideIn>()) slide.PlayOut();

            for (float t = 0; t < LeaveTime; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1f - t / LeaveTime * t / LeaveTime;
                yield return null;
            }

            Hide();
        }

        private void OnDisable()
        {
            IsLeaving = false;
            if (TryGetComponent(out CanvasGroup group)) group.interactable = true;
        }
    }
}
