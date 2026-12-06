using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// Runs at the car and pulses red, faster the closer it gets. Blows up on contact (dealt by the enemy) or when
    /// shot: the car is hurt only when it stands inside the blast radius, so a kill from afar is harmless.
    /// </summary>
    public class ExploderBehaviour : EnemyAbility
    {
        private static readonly Color Alarm = new Color(1f, 0.28f, 0.22f, 1f);

        [SerializeField, Tooltip("Blast radius, in world units")]
        private float radius = 6f;

        [SerializeField, Tooltip("Pulses per second, far away and next to the car")]
        private Vector2 pulseRate = new Vector2(1.5f, 6f);

        [SerializeField, Tooltip("Distance from the car where the pulse is at its fastest")]
        private float urgentDistance = 8f;

        [SerializeField, Tooltip("Distance from the car where the pulse is at its slowest")]
        private float calmDistance = 45f;

        private IPoolService _pools;
        private Car _car;
        private float _phase;

        public override EnemyBehavior Behavior => EnemyBehavior.Exploder;

        [Inject]
        public void Construct(IPoolService pools, Car car)
        {
            _pools = pools;
            _car = car;
        }

        public override void Begin() => _phase = 0f;

        public override void Tick()
        {
            float distance = (_car.transform.position - transform.position).magnitude;
            float closeness = Mathf.InverseLerp(calmDistance, urgentDistance, distance);
            _phase += Time.deltaTime * Mathf.Lerp(pulseRate.x, pulseRate.y, closeness) * Mathf.PI * 2f;
            Tint(Color.Lerp(Color.white, Alarm, 0.5f + 0.5f * Mathf.Sin(_phase)));
        }

        public override void Killed()
        {
            // The blast hurts the car only when it is in range; a far kill is just fireworks.
            if (_car.TargetAlive && (_car.transform.position - transform.position).sqrMagnitude <= radius * radius)
                _car.TakeDamage(Owner.ContactDamage);

            Blast();
        }

        public override void Touched() => Blast();

        private void Blast() =>
            _pools.Spawn<PooledFx>(PoolKeys.BlastFx, transform.position + Vector3.up * 1.5f, Quaternion.identity);
    }
}
