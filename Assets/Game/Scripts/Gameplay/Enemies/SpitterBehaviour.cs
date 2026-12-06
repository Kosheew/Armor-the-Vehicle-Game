using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// Walks until it is a set distance from the car, stops, and every few seconds lobs a spit at it. The
    /// zombie flashes green just before it spits, so there is time to look for it.
    /// </summary>
    public class SpitterBehaviour : EnemyAbility
    {
        private static readonly Color Warning = new Color(0.45f, 1f, 0.3f, 1f);

        [SerializeField, Tooltip("Distance from the car where it stops")]
        private float holdDistance = 28f;

        [SerializeField, Tooltip("Seconds between two spits")]
        private float interval = 2.5f;

        [SerializeField, Tooltip("Seconds the spit is in the air")]
        private float flightTime = 1.2f;

        [SerializeField, Tooltip("Seconds of green flashing before a spit")]
        private float telegraph = 0.5f;

        private IPoolService _pools;
        private Car _car;
        private float _timer;
        private bool _holding;

        public override EnemyBehavior Behavior => EnemyBehavior.Spitter;

        [Inject]
        public void Construct(IPoolService pools, Car car)
        {
            _pools = pools;
            _car = car;
        }

        public override void Begin()
        {
            _timer = 0f;
            _holding = false;
        }

        public override bool Holds(float sqrDistance)
        {
            if (!_holding && sqrDistance <= holdDistance * holdDistance) _holding = true;
            return _holding;
        }

        public override void Tick()
        {
            if (!_holding || !_car.TargetAlive) return;

            _timer += Time.deltaTime;
            float untilSpit = interval - _timer;
            Tint(untilSpit <= telegraph ? Color.Lerp(Color.white, Warning, 1f - untilSpit / telegraph) : Color.white);

            if (_timer < interval) return;

            _timer = 0f;
            Tint(Color.white);
            var from = transform.position + Vector3.up * 2f;
            _pools.Spawn<SpitProjectile>(PoolKeys.SpitProjectile, from, Quaternion.identity)
                .Launch(_car.transform.position + Vector3.up, flightTime, Owner.ContactDamage);
        }
    }
}
