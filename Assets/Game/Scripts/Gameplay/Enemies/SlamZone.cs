using ArmorRush.Services;
using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>The red disc under the car that grows while the boss winds up its slam.</summary>
    public class SlamZone : MonoBehaviour, IPooledObject
    {
        private float _seconds = 1f;
        private float _elapsed;
        private float _radius = 1f;
        private bool _running;

        public void Show(Vector3 center, float radius, float seconds)
        {
            transform.position = new Vector3(center.x, 0.12f, center.z);
            _radius = radius;
            _seconds = Mathf.Max(0.05f, seconds);
            _elapsed = 0f;
            _running = true;
            Apply(0f);
        }

        public void OnSpawned() => _running = false;

        public void OnDespawned() => _running = false;

        private void Update()
        {
            if (!_running) return;

            _elapsed += Time.deltaTime;
            Apply(Mathf.Clamp01(_elapsed / _seconds));
        }

        // A flat cylinder: the width grows to the full radius, the height stays a thin plate.
        private void Apply(float t)
        {
            float size = _radius * 2f * Mathf.Lerp(0.25f, 1f, t);
            transform.localScale = new Vector3(size, 0.05f, size);
        }
    }
}
