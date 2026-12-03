using System;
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
        [SerializeField] private GaragePreview preview;

        private ProgressService _progress;
        private GarageStats _stats;

        public bool BoughtSomething { get; private set; }

        public void Bind(ProgressService progress, GarageStats stats, ISoundService sound, IVibrationService vibration,
            Action close)
        {
            _progress = progress;
            _stats = stats;
            closeButton.onClick.AddListener(() => close());

            foreach (var row in rows)
            {
                var bought = row;
                row.Bind(type =>
                {
                    if (!_progress.TryUpgrade(type)) return;

                    BoughtSomething = true;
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
            Show();
            preview.Refresh();
            Refresh();
            preview.DriveIn(DriveDelay);
        }

        private void Refresh()
        {
            coinsText.text = UIText.Number(_progress.Coins);
            foreach (var row in rows) row.Refresh(_progress, _stats);
        }
    }
}
