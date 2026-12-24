using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;

namespace ArmorRush.UI
{
    /// <summary>The Loading scene's screen. The bar follows time and never hides half full.</summary>
    public class LoadingScreen : MonoBehaviour
    {
        private const float WaitingFill = 0.9f;
        private const float FinishSeconds = 0.2f;
        private const float FadeSeconds = 0.2f;

        [SerializeField] private ProgressBar bar;
        [SerializeField] private TMP_Text percentText;

        private float _speed;
        private float _share;
        private int _shownPercent = -1;

        public void Begin(float fillSeconds)
        {
            Show(0f);
            _speed = WaitingFill / Mathf.Max(0.1f, fillSeconds);
        }

        public async UniTask HideAsync(CancellationToken ct)
        {
            _speed = 0f;
            float from = _share;
            await Animate(FinishSeconds, t => Show(Mathf.Lerp(from, 1f, t)), ct);

            if (!TryGetComponent(out CanvasGroup group)) group = gameObject.AddComponent<CanvasGroup>();
            await Animate(FadeSeconds, t => group.alpha = 1f - t, ct);
        }

        private void Update()
        {
            if (_speed > 0f) Show(Mathf.MoveTowards(_share, WaitingFill, _speed * Time.unscaledDeltaTime));

            int percent = Mathf.RoundToInt(_share * 100f);
            if (percent == _shownPercent) return;
            _shownPercent = percent;
            percentText.text = $"{percent}%";
        }

        private void Show(float share)
        {
            _share = share;
            bar.Show(share);
        }

        private async UniTask Animate(float seconds, System.Action<float> step, CancellationToken ct)
        {
            for (float time = 0f; time < seconds; time += Time.unscaledDeltaTime)
            {
                if (this == null) return;
                step(time / seconds);
                await UniTask.Yield(ct);
            }

            if (this != null) step(1f);
        }
    }
}
