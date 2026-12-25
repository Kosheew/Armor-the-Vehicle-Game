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
        private const float PressedScale = 0.92f;
        private const float PressSpeed = 1.6f;
        private const float ReleaseTime = 0.22f;

        private Button _button;
        private bool _pulses;
        private bool _pressed;
        private float _scale = 1f;
        private float _release = ReleaseTime;
        private ISoundService _sound;
        private IVibrationService _vibration;

        [Inject]
        public void Construct(ISoundService sound, IVibrationService vibration)
        {
            _sound = sound;
            _vibration = vibration;
            _button = GetComponent<Button>();
            _pulses = GetComponent<UIPulse>() != null;
            _button.onClick.AddListener(Click);
        }

        public void OnPointerDown(PointerEventData eventData) => _pressed = _button != null && _button.interactable;

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_pressed) return;

            _pressed = false;
            _release = 0f;
        }

        private void OnDisable()
        {
            _pressed = false;
            _release = ReleaseTime;
            _scale = 1f;
            transform.localScale = Vector3.one;
        }

        // Down quickly, back with one small swing. A button that breathes (UIPulse) is written every frame, so it is multiplied.
        private void LateUpdate()
        {
            if (_pressed) _scale = Mathf.MoveTowards(_scale, PressedScale, Time.unscaledDeltaTime * PressSpeed);
            else if (_release < ReleaseTime)
            {
                _release += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(_release / ReleaseTime);
                _scale = 1f - (1f - PressedScale) * Mathf.Cos(t * Mathf.PI * 1.5f) * (1f - t);
            }
            else return;

            transform.localScale = (_pulses ? transform.localScale : Vector3.one) * _scale;
        }

        private void Click()
        {
            _sound.Play(SoundId.Click);
            _vibration.Play(VibrationId.Selection);
        }
    }
}
