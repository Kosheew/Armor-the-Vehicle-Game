using UnityEngine;

namespace ArmorRush.UI
{
    /// <summary>
    /// Keeps this rect free of notches and the home indicator. The design frame already leaves room for them, so the
    /// content moves only on a phone that needs more than the frame gives.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        // The status bar and the home indicator drawn in the 1179x2556 frame.
        public const float TopReserve = 177f;
        public const float BottomReserve = 102f;

        private Rect _applied;
        private Vector2Int _screen;

        private void OnEnable() => Apply();

        private void Update()
        {
            if (_applied != Screen.safeArea || _screen.x != Screen.width || _screen.y != Screen.height) Apply();
        }

        private void Apply()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;

            _applied = Screen.safeArea;
            _screen = new Vector2Int(Screen.width, Screen.height);

            var rect = (RectTransform)transform;
            float unitsPerPixel = ((RectTransform)rect.parent).rect.height / _screen.y;
            rect.anchorMin = new Vector2(_applied.xMin / _screen.x, 0f);
            rect.anchorMax = new Vector2(_applied.xMax / _screen.x, 1f);
            rect.offsetMin = new Vector2(0f, Missing(_applied.yMin * unitsPerPixel, BottomReserve));
            rect.offsetMax = new Vector2(0f, -Missing((_screen.y - _applied.yMax) * unitsPerPixel, TopReserve));
        }

        /// <summary>How far the content has to move from an edge when the phone covers more than the frame reserves.</summary>
        public static float Missing(float inset, float reserve) => Mathf.Max(0f, inset - reserve);
    }
}
