using ArmorRush.Core;
using UnityEngine;

namespace ArmorRush.Gameplay
{
    [RequireComponent(typeof(Rigidbody))]
    public class Bullet : MonoBehaviour, IPooledObject
    {
        [SerializeField] private BulletSettings bulletSettings;

        private Rigidbody _rb;
        private CustomPool<Bullet> _objectPool;
        private bool _isReleased;
        private int _damage;

        public int BaseDamage => bulletSettings.Damage;

        public void SetPool<T>(CustomPool<T> pool) where T : Component
        {
            if (_objectPool != null) return;
            _rb = GetComponent<Rigidbody>();
            _objectPool = pool as CustomPool<Bullet>;
        }

        public void Launch(Vector3 direction, float damageMultiplier)
        {
            _isReleased = false;
            _damage = Mathf.RoundToInt(bulletSettings.Damage * damageMultiplier);
            _rb.linearVelocity = direction * bulletSettings.BulletSpeed;

            Invoke(nameof(ReturnToPool), bulletSettings.ReturnTimePool);
        }

        private void ReturnToPool()
        {
            if (_isReleased) return;

            _isReleased = true;
            _rb.linearVelocity = Vector3.zero;
            _objectPool.Release(this);
        }

        private void OnTriggerEnter(Collider other)
        {
            // One bullet, one hit: several triggers can fire in the same physics step.
            if (_isReleased || other.TryGetComponent(out Car _)) return;

            if (other.TryGetComponent(out IDamageable damageable))
            {
                damageable.TakeDamage(_damage);
            }

            ReturnToPool();
        }

        private void OnDisable() => CancelInvoke();
    }
}
