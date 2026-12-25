using TMPro;
using UnityEngine;

namespace ArmorRush.UI
{
    /// <summary>A coin balance that runs from the number last seen in this place to the new one.</summary>
    public class CoinCount : MonoBehaviour
    {
        private const float Seconds = 0.6f;

        private TMP_Text _label;
        private int _from;
        private int _to = -1;
        private float _time;

        public static void Show(TMP_Text label, int coins)
        {
            if (!label.TryGetComponent(out CoinCount count))
            {
                count = label.gameObject.AddComponent<CoinCount>();
                count._label = label;
            }

            count.Run(coins);
        }

        private void Run(int coins)
        {
            if (coins == _to) return;

            _from = _to < 0 ? coins : Shown;
            _to = coins;
            _time = _from == _to ? 1f : 0f;
            Write();
        }

        private int Shown => Mathf.RoundToInt(Mathf.Lerp(_from, _to, 1f - (1f - _time) * (1f - _time)));

        private void Update()
        {
            if (_time >= 1f) return;

            _time = Mathf.Min(1f, _time + Time.unscaledDeltaTime / Seconds);
            Write();
        }

        private void Write() => _label.text = UIText.Number(Shown);
    }
}
