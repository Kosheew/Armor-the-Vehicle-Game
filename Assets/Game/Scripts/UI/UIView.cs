using System.Collections;
using UnityEngine;

namespace ArmorRush.UI
{
    /// <summary>A screen or popup: fades in and out, and popups also pop their panel. Runs on unscaled time.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class UIView : MonoBehaviour
    {
        private const float FadeTime = 0.18f;
        private const float PopTime = 0.28f;
        private const float CloseTime = 0.12f;

        [SerializeField] private RectTransform popPanel;

        private CanvasGroup _group;
        private Coroutine _move;
        private bool _closing;

        /// <summary>False as soon as Hide is called, though the view still fades.</summary>
        public bool IsShown => gameObject.activeSelf && !_closing;

        public virtual void Show()
        {
            if (IsShown) return;

            float alpha = gameObject.activeSelf ? Group.alpha : 0f;
            _closing = false;
            gameObject.SetActive(true);
            Group.blocksRaycasts = true;
            Move(Appear(alpha));
        }

        public void Hide()
        {
            if (!IsShown) return;

            if (!isActiveAndEnabled)
            {
                gameObject.SetActive(false);
                return;
            }

            // It lets the touches through at once: what opens next is ready to be pressed.
            _closing = true;
            Group.blocksRaycasts = false;
            Move(Disappear());
        }

        private CanvasGroup Group => _group != null ? _group : _group = GetComponent<CanvasGroup>();

        private void Move(IEnumerator move)
        {
            if (_move != null) StopCoroutine(_move);
            _move = StartCoroutine(move);
        }

        private IEnumerator Appear(float alpha)
        {
            for (float t = 0; t < PopTime; t += Time.unscaledDeltaTime)
            {
                Group.alpha = Mathf.Max(alpha, Mathf.Clamp01(t / FadeTime));
                if (popPanel != null) popPanel.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1f, OutBack(t / PopTime));
                yield return null;
            }

            Group.alpha = 1f;
            if (popPanel != null) popPanel.localScale = Vector3.one;
        }

        private IEnumerator Disappear()
        {
            float from = Group.alpha;
            for (float t = 0; t < CloseTime; t += Time.unscaledDeltaTime)
            {
                float share = t / CloseTime;
                Group.alpha = from * (1f - share);
                if (popPanel != null) popPanel.localScale = Vector3.one * (1f - 0.1f * share * share);
                yield return null;
            }

            gameObject.SetActive(false);
        }

        protected static float OutBack(float t)
        {
            const float overshoot = 1.70158f;
            float x = t - 1f;
            return 1f + (overshoot + 1f) * x * x * x + overshoot * x * x;
        }
    }
}
