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
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text versionText;
        [SerializeField] private SettingToggle soundToggle;
        [SerializeField] private SettingToggle musicToggle;
        [SerializeField] private SettingToggle vibrationToggle;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button homeButton;
        [SerializeField] private Button continueButton;

        public void Bind(ISoundService sound, IVibrationService vibration, Action close, Action home)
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
            versionText.text = $"Version {Application.version}";
        }

        public void Open(bool paused)
        {
            titleText.text = paused ? "PAUSED" : "SETTINGS";
            homeButton.gameObject.SetActive(paused);
            continueButton.gameObject.SetActive(paused);
            Show();
        }
    }
}
