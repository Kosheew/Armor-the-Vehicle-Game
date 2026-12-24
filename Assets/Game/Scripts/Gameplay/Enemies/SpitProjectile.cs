using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>A lob at the point the car stood when it was thrown. It cannot be shot down: it lands and hurts.</summary>
    public class SpitProjectile : MonoBehaviour, IPooledObject
    {
        [SerializeField, Tooltip("Height of the arc, in world units")]
        private float arcHeight = 4f;

        private IPoolService _pools;
        private Car _car;
        private ISoundService _sound;
        private Vector3 _from;
        private Vector3 _to;
        private float _flightTime;
        private float _elapsed;
        private int _damage;
        private bool _flying;

        [Inject]
        public void Construct(IPoolService pools, Car car, ISoundService sound)
        {
            _pools = pools;
            _car = car;
            _sound = sound;
        }

        public void Launch(Vector3 target, float flightTime, int damage)
        {
            _from = transform.position;
            _to = target;
            _flightTime = Mathf.Max(0.05f, flightTime);
            _damage = damage;
            _elapsed = 0f;
            _flying = true;
            _sound.Play(SoundId.Spit);
        }

        public void OnSpawned() => _flying = false;

        public void OnDespawned() => _flying = false;

        private void Update()
        {
            if (!_flying) return;

            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _flightTime);
            transform.position = Vector3.Lerp(_from, _to, t) + Vector3.up * (arcHeight * 4f * t * (1f - t));
            if (t < 1f) return;

            _flying = false;
            _pools.Spawn<PooledFx>(PoolKeys.HitFx, _to, Quaternion.identity);
            _car.TakeDamage(_damage);
            _pools.Despawn(this);
        }
    }
}
