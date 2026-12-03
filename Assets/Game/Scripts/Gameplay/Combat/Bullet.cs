using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// Flies by sweeping a sphere over the ground it covers in a frame: a fast bullet cannot skip through a
    /// zombie between physics steps, and the thickness forgives an aim that is nearly right.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Bullet : MonoBehaviour, IPooledObject
    {
        private const float Radius = 0.55f;

        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        [SerializeField] private BulletSettings bulletSettings;

        private IPoolService _pools;
        private Vector3 _direction;
        private float _life;
        private int _damage;

        public int BaseDamage => bulletSettings.Damage;

        [Inject]
        public void Construct(IPoolService pools)
        {
            _pools = pools;
            GetComponent<Rigidbody>().isKinematic = true;
            foreach (var shape in GetComponentsInChildren<Collider>(true)) shape.enabled = false;
        }

        public void Launch(Vector3 direction, float damageMultiplier)
        {
            _direction = direction.normalized;
            _damage = Mathf.RoundToInt(bulletSettings.Damage * damageMultiplier);
            _life = bulletSettings.ReturnTimePool;
        }

        public void OnSpawned()
        {
            foreach (var trail in GetComponentsInChildren<TrailRenderer>(true)) trail.Clear();
        }

        public void OnDespawned() => _life = 0f;

        private void Update()
        {
            if (_life <= 0f) return;

            _life -= Time.deltaTime;
            float step = bulletSettings.BulletSpeed * Time.deltaTime;

            if (TryHit(step, out var target))
            {
                _pools.Despawn(this);
                target.TakeDamage(_damage);
                return;
            }

            transform.position += _direction * step;
            if (_life <= 0f) _pools.Despawn(this);
        }

        // The nearest zombie on the way; everything else is flown past.
        private bool TryHit(float distance, out Enemy target)
        {
            target = null;
            float nearest = float.MaxValue;
            int count = Physics.SphereCastNonAlloc(transform.position, Radius, _direction, Hits, distance, ~0,
                QueryTriggerInteraction.Collide);

            for (int i = 0; i < count; i++)
            {
                if (Hits[i].distance >= nearest) continue;
                if (!Hits[i].collider.TryGetComponent(out Enemy enemy)) continue;

                nearest = Hits[i].distance;
                target = enemy;
            }

            return target != null;
        }
    }
}
