using UnityEngine;

namespace ArmorRush.UI
{
    /// <summary>The slow breathing of the button the player should press next.</summary>
    public class UIPulse : MonoBehaviour
    {
        [SerializeField] private float amount = 0.035f;
        [SerializeField] private float speed = 3.2f;

        private void Update() => transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * speed) * amount);

        private void OnDisable() => transform.localScale = Vector3.one;
    }
}
