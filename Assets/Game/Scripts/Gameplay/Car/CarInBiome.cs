using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>What the place does to the car: it swings on ice and lights its headlights at night.</summary>
    public class CarInBiome : MonoBehaviour
    {
        private const float SwingAngle = 7f;
        private const float SwingSide = 0.55f;
        private const float SwingSpeed = 1.1f;

        [SerializeField] private GameObject headlights;

        private Ground _ground;
        private bool _swings, _night;
        private float _time;
        private Vector3 _position;
        private Quaternion _rotation;

        [Inject]
        public void Construct(Ground ground, BiomeConfig biome)
        {
            _ground = ground;
            _swings = biome.rule == BiomeRule.Ice;
            _position = transform.position;
            _rotation = transform.rotation;
            _night = biome.rule == BiomeRule.Night;
            Lights(false);
            enabled = _swings;
        }

        /// <summary>Turns the headlights on for a drive; at night they never go out.</summary>
        public void Lights(bool on) => headlights.SetActive(on || _night);

        // The barrel aims in world space, so only the car body and the muzzle swing.
        private void Update()
        {
            if (!_ground.IsMoving) return;

            _time += Time.deltaTime * SwingSpeed;
            float grip = Mathf.Clamp01(_time);
            float side = Mathf.Sin(_time) + 0.35f * Mathf.Sin(_time * 2.7f);
            transform.SetPositionAndRotation(_position + Vector3.right * (SwingSide * side * grip),
                Quaternion.Euler(0f, SwingAngle * Mathf.Cos(_time) * grip, 0f) * _rotation);
        }
    }
}
