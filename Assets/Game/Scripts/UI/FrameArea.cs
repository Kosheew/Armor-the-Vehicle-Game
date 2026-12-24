using UnityEngine;

namespace ArmorRush.UI
{
    /// <summary>
    /// The safe area of the screens drawn in the 1179x2556 frame. The frame already keeps 100 units free at the top and at
    /// the bottom, so only a deeper notch moves the content.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class FrameArea : MonoBehaviour
    {
        private const float Reserved = 100f;

        private Rect _applied;
        private Vector2 _size;

        private void OnEnable() => Apply();

        private void Update()
        {
            if (_applied != Screen.safeArea || _size != ((RectTransform)transform.parent).rect.size) Apply();
        }

        private void Apply()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;

            _applied = Screen.safeArea;
            _size = ((RectTransform)transform.parent).rect.size;
            float unit = _size.y / Screen.height;
            var rect = (RectTransform)transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(_applied.xMin * unit, Mathf.Max(0f, _applied.yMin * unit - Reserved));
            rect.offsetMax = new Vector2(-(Screen.width - _applied.xMax) * unit,
                -Mathf.Max(0f, (Screen.height - _applied.yMax) * unit - Reserved));
        }
    }
}
