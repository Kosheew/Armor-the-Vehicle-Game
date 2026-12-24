using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>A barrel a boss lobs at the car. Enough bullets blow it up in the air, harmlessly.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class ThrownBarrel : MonoBehaviour, IPooledObject, IBulletTarget
    {
        private const float ArcHeight = 3f;
        private const float SpinSpeed = 420f;

        [SerializeField] private Transform model;

        private IPoolService _pools;
        private Car _car;
        private BossRun _boss;
        private Vector3 _from;
        private Vector3 _to;
        private float _flight;
        private float _elapsed;
        private float _health;
        private int _damage;
        private bool _flying;

        [Inject]
        public void Construct(IPoolService pools, Car car, BossRun boss)
        {
            _pools = pools;
            _car = car;
            _boss = boss;
            _boss.Beaten += Burst;
        }

        private void OnDestroy()
        {
            if (_boss != null) _boss.Beaten -= Burst;
        }

        public void Launch(Vector3 target, float flight, int damage, float health)
        {
            _from = transform.position;
            _to = target;
            _flight = flight;
            _damage = damage;
            _health = health;
            _elapsed = 0f;
            _flying = true;
        }

        public void OnSpawned() => _flying = false;

        public void OnDespawned() => _flying = false;

        public void Hit(int damage)
        {
            _health -= damage;
            if (_health <= 0f) Burst();
        }

        private void Burst()
        {
            if (!_flying) return;

            _flying = false;
            _pools.Spawn<PooledFx>(PoolKeys.BlastFx, model.position, Quaternion.identity);
            _pools.Despawn(this);
        }

        private void Update()
        {
            if (!_flying) return;

            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _flight);
            transform.position = Vector3.Lerp(_from, _to, t) + Vector3.up * (ArcHeight * 4f * t * (1f - t));
            model.Rotate(SpinSpeed * Time.deltaTime, 0f, 90f * Time.deltaTime, Space.Self);
            if (t < 1f) return;

            _car.TakeDamage(_damage);
            Burst();
        }
    }
}
