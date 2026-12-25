using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// A short red blink of the hull when the car is hit. The turret is not among the parts, and the tint keeps the paint
    /// readable: a full red car would look like another car.
    /// </summary>
    public class PaintFlash : MonoBehaviour
    {
        private const float Seconds = 0.15f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color Tint = new Color(1f, 0.64f, 0.6f, 1f);

        [SerializeField] private Renderer[] parts;

        private Car _car;
        private MaterialPropertyBlock _block;
        private float _left;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _car = GetComponentInParent<Car>(true);
            if (_car != null) _car.Damaged += Flash;
        }

        private void OnDestroy()
        {
            if (_car != null) _car.Damaged -= Flash;
        }

        private void Flash()
        {
            // A crowd at the bumper hits many times a second: the running blink ends first, so the car never stays red.
            if (_left <= 0f) _left = Seconds;
        }

        private void LateUpdate()
        {
            if (_left <= 0f) return;

            _left -= Time.deltaTime;
            if (_left > 0f) _block.SetColor(BaseColor, Color.Lerp(Color.white, Tint, _left / Seconds));
            foreach (var part in parts) part.SetPropertyBlock(_left > 0f ? _block : null);
        }
    }
}
