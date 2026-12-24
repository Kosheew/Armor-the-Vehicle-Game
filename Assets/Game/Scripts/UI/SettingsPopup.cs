using System;
using ArmorRush.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>Settings from the menu; the same popup is the pause screen during a fight.</summary>
    public class SettingsPopup : UIView
    {
        [SerializeField] private GameObject pausedPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private TMP_Text pausedVersion;
        [SerializeField] private TMP_Text settingsVersion;
        [SerializeField] private SettingToggle soundToggle;
        [SerializeField] private SettingToggle musicToggle;
        [SerializeField] private SettingToggle vibrationToggle;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button homeButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button privacyButton;

        public void Bind(ISoundService sound, IVibrationService vibration, Action close, Action home,
            Action privacy)
        {
            soundToggle.Bind(() => sound.SoundEnabled, v => sound.SoundEnabled = v);
            musicToggle.Bind(() => sound.MusicEnabled, v => sound.MusicEnabled = v);
            vibrationToggle.Bind(() => vibration.Enabled, v =>
            {
                vibration.Enabled = v;
                vibration.Play(VibrationId.Medium);
            });
            closeButton.onClick.AddListener(() => close());
            continueButton.onClick.AddListener(() => close());
            homeButton.onClick.AddListener(() => home());
            privacyButton.onClick.AddListener(() => privacy());
            pausedVersion.text = settingsVersion.text = $"Version {Application.version}";
        }

        public void Open(bool paused)
        {
            pausedPanel.SetActive(paused);
            settingsPanel.SetActive(!paused);
            Show();
        }
    }
}
