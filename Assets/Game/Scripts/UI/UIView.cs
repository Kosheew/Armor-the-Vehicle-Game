using System.Collections;
using UnityEngine;

namespace ArmorRush.UI
{
    /// <summary>A screen or popup: fades in, and popups also pop their panel. Runs on unscaled time.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class UIView : MonoBehaviour
    {
        private const float FadeTime = 0.18f;
        private const float PopTime = 0.28f;

        [SerializeField] private RectTransform popPanel;

        private CanvasGroup _group;

        public bool IsShown => gameObject.activeSelf;

        public virtual void Show()
        {
            if (IsShown) return;

            gameObject.SetActive(true);
            StartCoroutine(Appear());
        }

        public void Hide() => gameObject.SetActive(false);

        private IEnumerator Appear()
        {
            if (_group == null) _group = GetComponent<CanvasGroup>();

            for (float t = 0; t < PopTime; t += Time.unscaledDeltaTime)
            {
                _group.alpha = Mathf.Clamp01(t / FadeTime);
                if (popPanel != null) popPanel.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1f, OutBack(t / PopTime));
                yield return null;
            }

            _group.alpha = 1f;
            if (popPanel != null) popPanel.localScale = Vector3.one;
        }

        protected static float OutBack(float t)
        {
            const float overshoot = 1.70158f;
            float x = t - 1f;
            return 1f + (overshoot + 1f) * x * x * x + overshoot * x * x;
        }
    }
}
