using UnityEngine;

namespace ArmorRush.UI
{
    /// <summary>Coins and confetti that fly out of the opened reward. The pieces are placed where they fly to.</summary>
    public class RewardBurst : MonoBehaviour
    {
        private const float Fall = 700f;

        [SerializeField] private CanvasGroup coinsGroup;
        [SerializeField] private RectTransform[] coins;
        [SerializeField] private RectTransform[] confetti;
        [Tooltip("Where the first pieces of confetti stay around the card")]
        [SerializeField] private Vector2[] rest;

        private Vector2[] _coinsTo, _confettiTo;

        public void Hide() => gameObject.SetActive(false);

        public void Fly(Vector2 from, float t)
        {
            Remember();
            gameObject.SetActive(true);
            coinsGroup.alpha = 1f;
            float k = 1f - (1f - t) * (1f - t) * (1f - t);
            Spread(coins, _coinsTo, from, k);
            Spread(confetti, _confettiTo, from, k);
        }

        public void Settle(float t)
        {
            Remember();
            coinsGroup.alpha = 1f - t;
            float drop = Fall * t * t;
            for (int i = 0; i < coins.Length; i++) coins[i].anchoredPosition = _coinsTo[i] + Vector2.down * drop;
            for (int i = 0; i < confetti.Length; i++)
            {
                if (i < rest.Length) confetti[i].anchoredPosition = Vector2.Lerp(_confettiTo[i], rest[i], t);
                else confetti[i].localScale = Vector3.one * (1f - t);
            }
        }

        private static void Spread(RectTransform[] pieces, Vector2[] to, Vector2 from, float k)
        {
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i].anchoredPosition = Vector2.Lerp(from, to[i], k);
                pieces[i].localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, k);
            }
        }

        private void Remember()
        {
            if (_coinsTo != null) return;

            _coinsTo = Positions(coins);
            _confettiTo = Positions(confetti);
        }

        private static Vector2[] Positions(RectTransform[] pieces)
        {
            var result = new Vector2[pieces.Length];
            for (int i = 0; i < pieces.Length; i++) result[i] = pieces[i].anchoredPosition;
            return result;
        }
    }
}
