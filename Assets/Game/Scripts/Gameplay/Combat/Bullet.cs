using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// Flies by sweeping a sphere over the ground it covers in a frame: a fast bullet cannot skip through a
    /// zombie between physics steps, and the thickness forgives an aim that is nearly right.
    /// Perks (pierce, crit, splash, burn) are read from <see cref="RunModifiers"/>; with none picked a bullet
    /// hits the nearest zombie once and is gone.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Bullet : MonoBehaviour, IPooledObject
    {
        private const float Radius = 0.55f;

        // Zombies one bullet can hit; far more than the pierce perk allows.
        private const int MaxTargets = 8;

        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        [SerializeField] private BulletSettings bulletSettings;

        // Zombies this bullet already went through, so a piercing bullet does not hit one twice.
        private readonly Enemy[] _struck = new Enemy[MaxTargets];

        private IPoolService _pools;
        private RunModifiers _run;
        private PerkGates _gates;
        private TrailRenderer[] _trails;
        private Vector3 _direction;
        private float _life;
        private int _damage;
        private int _struckCount;
        private int _pierceLeft;

        public int BaseDamage => bulletSettings.Damage;

        [Inject]
        public void Construct(IPoolService pools, RunModifiers run, PerkGates gates)
        {
            _gates = gates;
            _pools = pools;
            _run = run;
            _trails = GetComponentsInChildren<TrailRenderer>(true);
            GetComponent<Rigidbody>().isKinematic = true;
            foreach (var shape in GetComponentsInChildren<Collider>(true)) shape.enabled = false;
        }

        public void Launch(Vector3 direction, float damageMultiplier)
        {
            _direction = direction.normalized;
            _damage = Mathf.RoundToInt(bulletSettings.Damage * damageMultiplier);
            _life = bulletSettings.ReturnTimePool;
            _pierceLeft = Mathf.Min(_run.Pierce, MaxTargets - 1);
            _struckCount = 0;
        }

        public void OnSpawned()
        {
            foreach (var trail in _trails) trail.Clear();
        }

        public void OnDespawned()
        {
            _life = 0f;
            for (int i = 0; i < _struckCount; i++) _struck[i] = null;
            _struckCount = 0;
        }

        private void Update()
        {
            if (_life <= 0f) return;

            _life -= Time.deltaTime;
            float step = bulletSettings.BulletSpeed * Time.deltaTime;

            // A piercing bullet can pass several zombies within one frame's sweep.
            while (TryHit(step, out var target, out var gate, out var thing, out var weak))
            {
                if (thing != null)
                {
                    _pools.Despawn(this);
                    thing.Hit(_damage);
                    return;
                }

                // A perk gate stops every bullet and does not pass the shot on to the zombies behind it.
                if (gate != null)
                {
                    _pools.Despawn(this);
                    gate.Hit();
                    return;
                }

                if (_pierceLeft <= 0)
                {
                    // Same order as before perks: back to the pool first, then the damage.
                    _pools.Despawn(this);
                    Strike(target, weak);
                    return;
                }

                _pierceLeft--;
                _struck[_struckCount++] = target;
                Strike(target, weak);
            }

            transform.position += _direction * step;
            if (_life <= 0f) _pools.Despawn(this);
        }

        // The nearest zombie, perk gate or barrel on the way that this bullet has not hit yet; the rest is flown past.
        private bool TryHit(float distance, out Enemy target, out PerkGate gate, out IBulletTarget thing, out WeakSpot weak)
        {
            target = null;
            gate = null;
            thing = null;
            weak = null;
            float nearest = float.MaxValue;
            bool gatesOpen = _gates.IsOpen;
            int count = Physics.SphereCastNonAlloc(transform.position, Radius, _direction, Hits, distance, ~0,
                QueryTriggerInteraction.Collide);

            for (int i = 0; i < count; i++)
            {
                if (Hits[i].distance >= nearest) continue;

                if (Hits[i].collider.TryGetComponent(out Enemy enemy))
                {
                    if (WasStruck(enemy)) continue;

                    nearest = Hits[i].distance;
                    target = enemy;
                    gate = null;
                    thing = null;
                    weak = null;
                    continue;
                }

                if (Hits[i].collider.TryGetComponent(out WeakSpot spot))
                {
                    if (WasStruck(spot.Owner)) continue;

                    nearest = Hits[i].distance;
                    target = spot.Owner;
                    weak = spot;
                    gate = null;
                    thing = null;
                    continue;
                }

                if (Hits[i].collider.TryGetComponent(out IBulletTarget other))
                {
                    nearest = Hits[i].distance;
                    thing = other;
                    target = null;
                    weak = null;
                    gate = null;
                    continue;
                }

                if (gatesOpen && Hits[i].collider.TryGetComponent(out PerkGate struckGate))
                {
                    nearest = Hits[i].distance;
                    gate = struckGate;
                    target = null;
                    weak = null;
                    thing = null;
                }
            }

            return target != null || gate != null || thing != null;
        }

        private bool WasStruck(Enemy enemy)
        {
            for (int i = 0; i < _struckCount; i++)
            {
                if (_struck[i] == enemy) return true;
            }

            return false;
        }

        // Random rolls only happen when the perk is picked, so a run without perks plays as before.
        private void Strike(Enemy target, WeakSpot weak)
        {
            // Lit before the hit: if the hit kills, the despawn puts the fire out again.
            if (_run.BurnDps > 0f) target.Ignite(_damage * _run.BurnDps);

            int damage = _damage;
            if (_run.CritChance > 0f && Random.value < _run.CritChance) damage *= PerkConstants.CritMultiplier;
            if (weak != null)
            {
                damage *= BossConstants.WeakSpotMultiplier;
                weak.Punch();
            }

            Vector3 point = target.transform.position;
            target.TakeShot(damage, _run.Pierce > 0);

            if (_run.SplashChance > 0f && Random.value < _run.SplashChance) Splash(point, target);
        }

        // Explosive Rounds: part of the bullet damage to every other zombie near the hit.
        private void Splash(Vector3 center, Enemy struck)
        {
            int damage = Mathf.RoundToInt(_damage * PerkConstants.SplashDamage);
            const float radiusSqr = PerkConstants.SplashRadius * PerkConstants.SplashRadius;

            // Walked backwards: a kill despawns and moves the last enemy into the freed place.
            var active = _pools.GetActive(PoolKeys.Enemy);
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (i >= active.Count) continue;

                var enemy = (Enemy)active[i];
                if (enemy == struck || (enemy.transform.position - center).sqrMagnitude > radiusSqr) continue;

                enemy.TakeDamage(damage);
            }
        }
    }
}
