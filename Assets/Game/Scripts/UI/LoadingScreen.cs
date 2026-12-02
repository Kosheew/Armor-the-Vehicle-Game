using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>The Loading scene's screen. The bar follows time and never hides half full.</summary>
    public class LoadingScreen : MonoBehaviour
    {
        private const float WaitingFill = 0.9f;
        private const float FinishSeconds = 0.2f;
        private const float FadeSeconds = 0.2f;

        [SerializeField] private Image barFill;

        private float _speed;

        public void Begin(float fillSeconds)
        {
            barFill.fillAmount = 0f;
            _speed = WaitingFill / Mathf.Max(0.1f, fillSeconds);
        }

        public async UniTask HideAsync(CancellationToken ct)
        {
            _speed = 0f;
            float from = barFill.fillAmount;
            await Animate(FinishSeconds, t => barFill.fillAmount = Mathf.Lerp(from, 1f, t), ct);

            if (!TryGetComponent(out CanvasGroup group)) group = gameObject.AddComponent<CanvasGroup>();
            await Animate(FadeSeconds, t => group.alpha = 1f - t, ct);
        }

        private void Update()
        {
            if (_speed > 0f)
                barFill.fillAmount = Mathf.MoveTowards(barFill.fillAmount, WaitingFill, _speed * Time.unscaledDeltaTime);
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
