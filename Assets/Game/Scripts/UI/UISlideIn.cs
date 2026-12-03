using UnityEngine;

namespace ArmorRush.UI
{
    /// <summary>Slides an element in from an offset whenever it is enabled, and back out on request.</summary>
    [RequireComponent(typeof(RectTransform))]
    public class UISlideIn : MonoBehaviour
    {
        private const float InTime = 0.46f;
        private const float OutTime = 0.32f;

        [SerializeField] private Vector2 offset;
        [SerializeField] private float delay;

        private RectTransform _rect;
        private Vector2 _rest;
        private float _time;
        private bool _leaving;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _rest = _rect.anchoredPosition;
        }

        private void OnEnable() => Play();

        public void Play()
        {
            if (_rect == null) return;

            _leaving = false;
            _time = -delay;
            _rect.anchoredPosition = _rest + offset;
        }

        public void PlayOut()
        {
            _leaving = true;
            _time = 0f;
        }

        private void Update()
        {
            _time += Time.unscaledDeltaTime;
            if (_leaving)
            {
                float t = Mathf.Clamp01(_time / OutTime);
                // A small wind up before it flies off.
                _rect.anchoredPosition = _rest + offset * (t * t * (2.7f * t - 1.7f));
                return;
            }

            float x = Mathf.Clamp01(_time / InTime) - 1f;
            float eased = 1f + 2.4f * x * x * x + 1.4f * x * x;
            _rect.anchoredPosition = _rest + offset * (1f - eased);
        }
    }
}
