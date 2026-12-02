using ArmorRush.Gameplay;
using UnityEngine;

namespace ArmorRush.UI
{
    /// <summary>The live car of the garage: a second car on its own stage, filmed into the screen.</summary>
    public class GaragePreview : MonoBehaviour
    {
        private const float Swing = 28f;
        private const float SwingSpeed = 0.5f;

        [SerializeField] private GameObject stage;
        [SerializeField] private Transform turntable;
        [SerializeField] private CarKit kit;

        public void Refresh() => kit.Apply();

        private void OnEnable() => stage.SetActive(true);

        private void OnDisable()
        {
            if (stage != null) stage.SetActive(false);
        }

        private void Update() =>
            turntable.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.unscaledTime * SwingSpeed) * Swing, 0f);
    }
}
