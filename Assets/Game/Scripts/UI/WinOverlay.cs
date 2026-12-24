using System;
using ArmorRush.Meta;
using ArmorRush.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    public class WinOverlay : UIView
    {
        [SerializeField] private TMP_Text rewardText;
        [SerializeField] private TMP_Text nextText;
        [SerializeField] private TMP_Text bossBonusText;
        [SerializeField] private DifficultyBadge difficulty;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button claimButton;
        [SerializeField] private Button homeButton;

        private const float CountDelay = 0.35f;
        private const float CountTime = 0.9f;
        private const float CoinStep = 0.09f;

        private ISoundService _sound;
        private int _reward;
        private float _shown, _from, _time, _nextCoin;

        public void Bind(ISoundService sound, Action next, Action home, Action claim)
        {
            _sound = sound;
            claimButton.onClick.AddListener(() => claim());
            nextButton.onClick.AddListener(() => next());
            homeButton.onClick.AddListener(() => home());
        }

        /// <summary>
        /// The level is the one just won, so the tag praises what was beaten. The extra line (a boss bonus, the prize of an
        /// event) may be null.
        /// </summary>
        public void Open(int level, int nextLevel, int reward, bool canDouble, string extra)
        {
            bossBonusText.gameObject.SetActive(extra != null);
            bossBonusText.text = extra;
            claimButton.gameObject.SetActive(canDouble);
            // The reward counts up; a doubled one continues from where it stood.
            _from = IsShown ? _shown : 0f;
            _reward = reward;
            _time = IsShown ? 0f : -CountDelay;
            _nextCoin = 0f;
            Count();
            nextText.text = $"LEVEL {nextLevel}";
            difficulty.Show(ProgressService.GetDifficulty(level));
            Show();
        }

        private void Update()
        {
            if (_time >= CountTime) return;

            _time += Time.unscaledDeltaTime;
            Count();
            if (_time < _nextCoin || _time <= 0f) return;

            _nextCoin = _time + CoinStep;
            _sound.Play(SoundId.Coin, 1f + 0.35f * Mathf.Clamp01(_time / CountTime));
        }

        private void Count()
        {
            _shown = Mathf.Lerp(_from, _reward, Mathf.Clamp01(_time / CountTime));
            rewardText.text = $"+{UIText.Number(Mathf.RoundToInt(_shown))}";
        }
    }
}
