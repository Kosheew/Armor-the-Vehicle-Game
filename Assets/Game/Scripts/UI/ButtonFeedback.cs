using ArmorRush.Services;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Zenject;

namespace ArmorRush.UI
{
    /// <summary>Press squash, click sound and a tick of vibration, the same on every button.</summary>
    [RequireComponent(typeof(Button))]
    public class ButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private const float PressedScale = 0.94f;

        private Button _button;
        private SoundService _sound;
        private HapticsService _haptics;

        [Inject]
        public void Construct(SoundService sound, HapticsService haptics)
        {
            _sound = sound;
            _haptics = haptics;
            _button = GetComponent<Button>();
            _button.onClick.AddListener(Click);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_button != null && _button.interactable) transform.localScale = Vector3.one * PressedScale;
        }

        public void OnPointerUp(PointerEventData eventData) => transform.localScale = Vector3.one;

        private void OnDisable() => transform.localScale = Vector3.one;

        private void Click()
        {
            _sound.Play(SoundId.Click);
            _haptics.Play(HapticId.Selection);
        }
    }
}
