using UnityEngine;

namespace ArmorRush.UI
{
    /// <summary>The thing on the pedestal: it leans and lifts its lid, opens, and then steps back under the reward card.</summary>
    public class RewardProp : MonoBehaviour
    {
        [SerializeField] private RectTransform body;
        [SerializeField] private RectTransform lid;
        [SerializeField] private CanvasGroup seam;
        [SerializeField] private GameObject[] closed;
        [SerializeField] private GameObject[] opened;

        [Header("Before it opens")]
        [SerializeField] private float lean;
        [SerializeField] private float lidLift;
        [SerializeField] private float lidLean;

        [Header("The lid flies off, a zero keeps it")]
        [SerializeField] private Vector2 lidFly;
        [SerializeField] private float lidFlyAngle;

        [Header("Under the card")]
        [SerializeField] private float smallDrop = 430f;
        [SerializeField] private float smallScale = 0.639f;

        private RectTransform _rect;
        private Vector2 _home, _lidHome;

        /// <summary>The middle of the prop, where the light stands.</summary>
        public Vector2 Home
        {
            get
            {
                Remember();
                return _home;
            }
        }

        public void Tense(float t)
        {
            Remember();
            Swap(false);
            Place(0f);
            float shake = Mathf.Sin(t * 45f) * 6f * t * (1f - t);
            if (body != null) body.localEulerAngles = new Vector3(0f, 0f, lean * t + shake);
            if (seam != null) seam.alpha = t;
            if (lid == null) return;

            lid.anchoredPosition = _lidHome + new Vector2(0f, lidLift * t);
            lid.localEulerAngles = new Vector3(0f, 0f, lidLean * t);
        }

        public void Burst(float t)
        {
            Remember();
            Swap(true);
            if (body != null) body.localEulerAngles = Vector3.zero;
            if (seam != null) seam.alpha = 0f;
            transform.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(t * Mathf.PI));
            if (lid == null) return;

            float k = 1f - (1f - t) * (1f - t);
            lid.anchoredPosition = _lidHome + lidFly * k;
            lid.localEulerAngles = new Vector3(0f, 0f, lidFlyAngle * k);
        }

        public void Place(float small)
        {
            Remember();
            _rect.anchoredPosition = _home + new Vector2(0f, -smallDrop * small);
            _rect.localScale = Vector3.one * Mathf.Lerp(1f, smallScale, small);
        }

        private void Swap(bool open)
        {
            foreach (var part in closed) part.SetActive(!open);
            foreach (var part in opened) part.SetActive(open);
        }

        private void Remember()
        {
            if (_rect != null) return;

            _rect = (RectTransform)transform;
            _home = _rect.anchoredPosition;
            if (lid != null) _lidHome = lid.anchoredPosition;
        }
    }
}
