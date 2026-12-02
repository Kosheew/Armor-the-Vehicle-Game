using System;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    public class SettingToggle : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image track;
        [SerializeField] private RectTransform knob;
        [SerializeField] private Sprite onSprite;
        [SerializeField] private Sprite offSprite;
        [SerializeField] private float knobOffset = 60f;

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
            knob.anchoredPosition = new Vector2(on ? knobOffset : -knobOffset, knob.anchoredPosition.y);
        }
    }
}
