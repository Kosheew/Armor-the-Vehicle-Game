using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    public class SettingToggle : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image track;
        [SerializeField] private RectTransform knob;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Sprite onSprite;
        [SerializeField] private Sprite offSprite;
        [SerializeField] private float knobOffset = 56f;
        [SerializeField] private float labelOffset = 45f;

        public void Bind(Func<bool> read, Action<bool> write)
        {
            Show(read());
            button.onClick.AddListener(() =>
            {
                write(!read());
                Show(read());
            });
        }

        private void Show(bool on)
        {
            track.sprite = on ? onSprite : offSprite;
            float side = on ? 1f : -1f;
            knob.anchoredPosition = new Vector2(side * knobOffset, knob.anchoredPosition.y);
            // The word stands on the free side of the track.
            label.text = on ? "ON" : "OFF";
            label.rectTransform.anchoredPosition = new Vector2(-side * labelOffset, label.rectTransform.anchoredPosition.y);
        }
    }
}
