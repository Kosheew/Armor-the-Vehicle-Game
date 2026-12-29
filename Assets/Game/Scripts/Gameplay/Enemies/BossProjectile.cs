using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// What a boss throws at the car, a barrel or a lump of poison. It flies in a side arc, so shooting it means turning
    /// away from the boss. Shot down, a barrel flies back into the boss and poison bursts; both tell the boss.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class BossProjectile : MonoBehaviour, IPooledObject, IBulletTarget
    {
        private const float ArcHeight = 3f;
        private const float SpinSpeed = 420f;
        private const float ReturnSpeed = 48f;

        // Shootable only this far to the side of the line between the boss and the car: the fire that goes into the body
        // of the boss must not shoot it down by accident.
        public const float ClearOfFire = 2.4f;

        // The mark must not sink into the model.
        private const float MarkCloser = 1.6f;

        [SerializeField] private Transform model;
        [SerializeField, Tooltip("The target drawn on it")] private Transform mark;
        [SerializeField, Tooltip("Shot down it flies back into the boss")] private bool returns;

        private IPoolService _pools;
        private Car _car;
        private BossBehaviour _boss;
        private Collider _shape;
        private Transform _camera;
        private Vector3 _from;
        private Vector3 _to;
        private float _side;
        private float _flight;
        private float _elapsed;
        private float _health;
        private int _damage;
        private bool _flying;

        /// <summary>Shot down and on its way back: it cannot hurt the car any more.</summary>
        public bool Returning { get; private set; }

        /// <summary>A bullet can hit it now; the mark on it shows the same.</summary>
        public bool Shootable => _shape.enabled;

        [Inject]
        public void Construct(IPoolService pools, Car car)
        {
            _pools = pools;
            _car = car;
            _shape = GetComponent<Collider>();
        }

        /// <param name="side">How far to the side of the straight line it goes at the middle of the flight.</param>
        public void Launch(BossBehaviour boss, float side, float flight, int damage, float health)
        {
            if (_camera == null) _camera = Camera.main.transform;
            _boss = boss;
            _from = transform.position;
            _to = _car.TargetPosition.position + Vector3.up;
            _side = side;
            _flight = flight;
            _damage = damage;
            _health = health;
            _elapsed = 0f;
            _flying = true;
            Returning = false;
            Place(0f);
        }

        /// <summary>Where it will be in this many seconds, for the aim to lead it.</summary>
        public Vector3 Ahead(float seconds) => At(Mathf.Clamp01((_elapsed + seconds) / _flight));

        public void OnSpawned() => _flying = false;

        public void OnDespawned() => _flying = false;

        public void Hit(int damage)
        {
            if (!_flying || Returning) return;

            _health -= damage;
            if (_health > 0f) return;

            if (returns)
            {
                Returning = true;
                Target(false);
                return;
            }

            Burst();
            _boss.ShotDown(this, false);
        }

        /// <summary>Gone without a trace of damage: the boss roars, falls or the car has just been revived.</summary>
        public void Burst()
        {
            if (!_flying) return;

            _flying = false;
            _pools.Spawn<PooledFx>(PoolKeys.BlastFx, model.position, Quaternion.identity);
            _pools.Despawn(this);
        }

        private void Update()
        {
            if (!_flying) return;

            model.Rotate(SpinSpeed * Time.deltaTime, 0f, 90f * Time.deltaTime, Space.Self);
            if (Returning)
            {
                FlyBack();
                return;
            }

            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _flight);
            Place(t);
            if (t < 1f) return;

            Burst();
            _boss.Landed(this, _damage);
        }

        private static float Arc(float t) => 4f * t * (1f - t);

        private Vector3 At(float t) => Vector3.Lerp(_from, _to, t) + new Vector3(_side, ArcHeight, 0f) * Arc(t);

        private void Place(float t)
        {
            transform.position = At(t);
            Target(Mathf.Abs(_side) * Arc(t) >= ClearOfFire);
            mark.SetPositionAndRotation(Vector3.MoveTowards(transform.position, _camera.position, MarkCloser), _camera.rotation);
        }

        // The mark is on it exactly while it can be shot.
        private void Target(bool on)
        {
            _shape.enabled = on;
            mark.gameObject.SetActive(on);
        }

        private void FlyBack()
        {
            Vector3 body = _boss.Chest;
            transform.position = Vector3.MoveTowards(transform.position, body, ReturnSpeed * Time.deltaTime);
            if ((transform.position - body).sqrMagnitude > 1f) return;

            Burst();
            _boss.ShotDown(this, true);
        }
    }
}
