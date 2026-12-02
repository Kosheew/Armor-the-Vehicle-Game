using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.Gameplay
{
    public class HealthView : MonoBehaviour
    {
        [SerializeField] private Slider healthSlider;

        public void Show(int current, int max)
        {
            healthSlider.maxValue = max;
            healthSlider.value = current;
        }
    }
}
