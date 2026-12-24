using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>A chest on the road map: waits, can be taken, was taken.</summary>
    public class RoadChest : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text label;
        [SerializeField] private GameObject check;
        [SerializeField] private UIPulse pulse;

        public void Bind(Action tap) => button.onClick.AddListener(() => tap());

        public void Show(string text, bool ready, bool claimed)
        {
            label.text = text;
            label.gameObject.SetActive(!claimed);
            check.SetActive(claimed);
            group.alpha = claimed ? 0.55f : 1f;
            pulse.enabled = ready;
        }
    }
}
