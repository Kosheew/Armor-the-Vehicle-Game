using System.Collections;
using TMPro;
using UnityEngine;

namespace ArmorRush.UI
{
    /// <summary>A short message over everything; a new one replaces the old one.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class Toast : MonoBehaviour
    {
        private const float InTime = 0.15f;
        private const float HoldTime = 1.6f;
        private const float OutTime = 0.3f;
        private const float Rise = 60f;

        [SerializeField] private RectTransform panel;
        [SerializeField] private TMP_Text label;

        public void Show(string text)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            label.text = text;
            StopAllCoroutines();
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            var group = GetComponent<CanvasGroup>();
            for (float t = 0; t < InTime + HoldTime + OutTime; t += Time.unscaledDeltaTime)
            {
                float appear = Mathf.Clamp01(t / InTime);
                group.alpha = Mathf.Min(appear, Mathf.Clamp01((InTime + HoldTime + OutTime - t) / OutTime));
                panel.anchoredPosition = new Vector2(0f, Rise * (appear - 1f));
                yield return null;
            }

            gameObject.SetActive(false);
        }
    }
}
