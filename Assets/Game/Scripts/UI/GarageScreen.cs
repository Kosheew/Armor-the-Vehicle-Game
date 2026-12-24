using System;
using ArmorRush.Gameplay;
using ArmorRush.Meta;
using ArmorRush.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    public class GarageScreen : UIView
    {
        private const float DriveDelay = 0.3f;

        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private UpgradeRow[] rows;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button playButton;
        [SerializeField] private TMP_Text playText;
        [SerializeField] private GaragePreview preview;
        [SerializeField] private Button lookButton;
        [SerializeField] private GameObject lookBadge;

        private ProgressService _progress;
        private GarageStats _stats;
        private FtueService _ftue;
        private LoadoutService _loadout;

        public bool BoughtSomething { get; private set; }

        /// <summary>The Buy button of an upgrade row, for the tutorial finger.</summary>
        public RectTransform BuyButtonOf(UpgradeType type)
        {
            foreach (var row in rows)
            {
                if (row.Type == type) return row.BuyRect;
            }

            return null;
        }

        public void Bind(ProgressService progress, GarageStats stats, ISoundService sound, IVibrationService vibration,
            Action close, Action play, FtueService ftue, LoadoutService loadout, Action look)
        {
            _loadout = loadout;
            lookButton.onClick.AddListener(() => look());
            _ftue = ftue;
            _progress = progress;
            _stats = stats;
            closeButton.onClick.AddListener(() => close());
            playButton.onClick.AddListener(() => play());

            foreach (var row in rows)
            {
                var bought = row;
                row.Bind(type =>
                {
                    if (!_progress.TryUpgrade(type)) return;

                    BoughtSomething = true;
                    _ftue.Complete(FtueStep.FirstUpgrade, _progress.Level);
                    sound.Play(SoundId.Upgrade);
                    vibration.Play(VibrationId.Upgrade);
                    bought.Celebrate();
                    if (preview.Upgrade(_progress)) sound.PlayDelayed(SoundId.NewPart, 0.18f);
                    Refresh();
                });
            }
        }

        public void Open()
        {
            BoughtSomething = false;
            Return();
        }

        /// <summary>Back from the loadout screen: what was bought before it still counts.</summary>
        public void Return()
        {
            Show();
            Refresh();
            preview.DriveIn(DriveDelay);
        }

        private void Refresh()
        {
            playText.text = $"LEVEL {_progress.Level}";
            coinsText.text = UIText.Number(_progress.Coins);
            foreach (var row in rows) row.Refresh(_progress, _stats);
            lookBadge.SetActive(_loadout.CanBuyGear);
        }
    }
}
