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
        private ISoundService _sound;
        private IVibrationService _vibration;

        [Inject]
        public void Construct(ISoundService sound, IVibrationService vibration)
        {
            _sound = sound;
            _vibration = vibration;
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
            _vibration.Play(VibrationId.Selection);
        }
    }
}
