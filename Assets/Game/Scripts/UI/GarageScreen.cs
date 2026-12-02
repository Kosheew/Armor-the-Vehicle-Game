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
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private UpgradeRow[] rows;
        [SerializeField] private Button closeButton;
        [SerializeField] private GaragePreview preview;

        private ProgressService _progress;
        private GarageStats _stats;

        public bool BoughtSomething { get; private set; }

        public void Bind(ProgressService progress, GarageStats stats, SoundService sound, HapticsService haptics, Action close)
        {
            _progress = progress;
            _stats = stats;
            closeButton.onClick.AddListener(() => close());

            foreach (var row in rows)
            {
                row.Bind(type =>
                {
                    if (!_progress.TryUpgrade(type)) return;

                    BoughtSomething = true;
                    sound.Play(SoundId.Coin);
                    haptics.Play(HapticId.Light);
                    Refresh();
                });
            }
        }

        public void Open()
        {
            Refresh();
            Show();
        }

        private void Refresh()
        {
            coinsText.text = UIText.Number(_progress.Coins);
            preview.Refresh();
            foreach (var row in rows) row.Refresh(_progress, _stats);
        }
    }
}
