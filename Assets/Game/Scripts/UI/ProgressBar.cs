using UnityEngine;

namespace ArmorRush.UI
{
    /// <summary>A bar whose fill keeps its round ends: the width changes, not the picture.</summary>
    public class ProgressBar : MonoBehaviour
    {
        [SerializeField] private RectTransform fill;
        [SerializeField] private float full;
        [SerializeField] private float least;

        public void Show(float share)
        {
            share = Mathf.Clamp01(share);
            fill.gameObject.SetActive(share > 0f);
            fill.sizeDelta = new Vector2(Mathf.Max(least, full * share), fill.sizeDelta.y);
        }
    }
}
