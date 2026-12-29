using UnityEngine;

namespace ArmorRush.UI
{
    /// <summary>The "NEW PART!" ribbon of the garage: pops up when an upgrade bolts something onto the car, then goes.</summary>
    public class NewPartBanner : MonoBehaviour
    {
        private const float PopTime = 0.35f;
        private const float ShowTime = 1.5f;

        private float _time;

        public void Pop()
        {
            _time = 0f;
            transform.localScale = Vector3.zero;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            _time += Time.unscaledDeltaTime;
            float x = Mathf.Clamp01(_time / PopTime) - 1f;
            transform.localScale = Vector3.one * (1f + 2.7f * x * x * x + 1.7f * x * x);
            if (_time > ShowTime) gameObject.SetActive(false);
        }
    }
}
