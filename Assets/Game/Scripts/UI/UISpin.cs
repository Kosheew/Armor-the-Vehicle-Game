using UnityEngine;

namespace ArmorRush.UI
{
    /// <summary>Turns the light rays behind a reward, also while the game is paused.</summary>
    public class UISpin : MonoBehaviour
    {
        [SerializeField] private float degreesPerSecond = 18f;

        private void Update() => transform.Rotate(0f, 0f, -degreesPerSecond * Time.unscaledDeltaTime);
    }
}
