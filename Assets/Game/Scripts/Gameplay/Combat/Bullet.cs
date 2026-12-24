using ArmorRush.Meta;
using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// Flies by sweeping a sphere over the ground it covers in a frame: a fast bullet cannot skip through a
    /// zombie between physics steps, and the thickness forgives an aim that is nearly right.
    /// Perks (pierce, crit, splash, burn) are read from <see cref="RunModifiers"/>; with none picked a bullet
    /// hits the nearest zombie once and is gone. The speed, the range and the blast come from the weapon.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Bullet : MonoBehaviour, IPooledObject
    {
        private const float Radius = 0.55f;
        private const float SplinterHeight = 1.4f;

        // Zombies one bullet can hit; far more than the pierce perk allows.
        private const int MaxTargets = 8;

        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        [SerializeField] private BulletSettings bulletSettings;

        // Zombies this bullet already went through, so a piercing bullet does not hit one twice.
        private readonly Enemy[] _struck = new Enemy[MaxTargets];

        private IPoolService _pools;
        private RunModifiers _run;
        private PerkGates _gates;
        private ISoundService _sound;
        private TrailRenderer[] _trails;
        private Vector3 _direction;
        private float _life;
        private int _damage;
        private int _struckCount;
        private int _pierceLeft;
        private WeaponItem _weapon;
        private float _speed;
        private float _flown;
        private int _jumpsLeft;
        private TrailItem _shownTrail;
        private Color _trailHead;
        private Color _trailTail;

        public int BaseDamage => bulletSettings.Damage;

        [Inject]
        public void Construct(IPoolService pools, RunModifiers run, PerkGates gates, ISoundService sound)
        {
            _sound = sound;
            _gates = gates;
            _pools = pools;
            _run = run;
            _trails = GetComponentsInChildren<TrailRenderer>(true);
            if (_trails.Length > 0)
            {
                _trailHead = _trails[0].startColor;
                _trailTail = _trails[0].endColor;
            }

            GetComponent<Rigidbody>().isKinematic = true;
            foreach (var shape in GetComponentsInChildren<Collider>(true)) shape.enabled = false;
        }

        /// <summary>Without a weapon it is a splinter: a plain bullet no weapon perk works on.</summary>
        public void Launch(Vector3 direction, float damageMultiplier, WeaponItem weapon = null)
        {
            _direction = direction.normalized;
            _damage = Mathf.RoundToInt(bulletSettings.Damage * damageMultiplier);
            _weapon = weapon;
            _speed = bulletSettings.BulletSpeed * (weapon?.speed ?? 1f);
            _life = weapon != null && weapon.range > 0f ? weapon.range / _speed : bulletSettings.ReturnTimePool;
            _flown = 0f;
            _jumpsLeft = weapon != null && weapon.kind == WeaponKind.MachineGun ? _run.Ricochet : 0;
            _pierceLeft = Mathf.Min(_run.Pierce, MaxTargets - 1);
            _struckCount = 0;
            Paint(_run.Trail);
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
            float step = _speed * Time.deltaTime;

            // A piercing bullet can pass several zombies within one frame's sweep.
            while (TryHit(step, out var target, out var gate, out var thing, out var weak))
            {
                if (thing != null)
                {
                    Finish();
                    // A strong shot counts as several; a broken thing does not mind the rest.
                    for (int i = 0; i < Worth; i++) thing.Hit(_damage);
                    if (Blasts) Blast(transform.position + _direction * step, null);
                    return;
                }

                // A perk gate stops every bullet and does not pass the shot on to the zombies behind it.
                if (gate != null)
                {
                    Finish();
                    for (int i = 0; i < Worth; i++) gate.Hit();
                    if (Blasts) Blast(transform.position + _direction * step, null);
                    return;
                }

                if (_pierceLeft <= 0 && _jumpsLeft > 0 && _struckCount < MaxTargets)
                {
                    _jumpsLeft--;
                    _struck[_struckCount++] = target;
                    Vector3 from = target.transform.position;
                    Strike(target, weak);
                    if (Jump(from)) return;

                    Finish();
                    return;
                }

                if (_pierceLeft <= 0)
                {
                    // Same order as before perks: back to the pool first, then the damage.
                    Finish();
                    Strike(target, weak);
                    return;
                }

                _pierceLeft--;
                _struck[_struckCount++] = target;
                Strike(target, weak);
            }

            transform.position += _direction * step;
            _flown += step;
            if (_life > 0f) return;

            // A rocket that hit nobody still goes off.
            Finish();
            if (Blasts) Blast(transform.position, null);
        }

        private int Worth => _weapon?.hits ?? 1;

        private bool Blasts => _weapon != null && _weapon.blastRadius > 0f;

        private void Finish() => _pools.Despawn(this);

        private void Paint(TrailItem trail)
        {
            if (trail == _shownTrail) return;

            _shownTrail = trail;
            foreach (var line in _trails)
            {
                line.startColor = trail != null ? trail.head : _trailHead;
                line.endColor = trail != null ? trail.tail : _trailTail;
            }
        }

        // Ricochet: on to the nearest zombie it has not hit yet, weaker with every jump.
        private bool Jump(Vector3 from)
        {
            Enemy next = null;
            float nearest = PerkConstants.RicochetReach * PerkConstants.RicochetReach;
            var active = _pools.GetActive(PoolKeys.Enemy);
            for (int i = 0; i < active.Count; i++)
            {
                var enemy = (Enemy)active[i];
                float distance = (enemy.transform.position - from).sqrMagnitude;
                if (distance >= nearest || WasStruck(enemy)) continue;

                nearest = distance;
                next = enemy;
            }

            if (next == null) return false;

            Vector3 start = new Vector3(from.x, transform.position.y, from.z);
            Vector3 toNext = next.transform.position - start;
            toNext.y = 0f;
            if (toNext.sqrMagnitude < 0.01f) return false;

            transform.position = start;
            _direction = toNext.normalized;
            transform.rotation = Quaternion.LookRotation(_direction);
            _damage = Mathf.Max(1, Mathf.RoundToInt(_damage * PerkConstants.RicochetDamage));
            _life = PerkConstants.RicochetReach * 1.5f / _speed;
            return true;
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
            if (_run.PointBlank > 0f && _weapon != null && _weapon.kind == WeaponKind.Shotgun &&
                _flown < PerkConstants.PointBlankReach)
            {
                damage = Mathf.RoundToInt(damage * (1f + _run.PointBlank));
            }

            if (_run.CritChance > 0f && Random.value < _run.CritChance) damage *= PerkConstants.CritMultiplier;
            if (weak != null)
            {
                damage *= BossConstants.WeakSpotMultiplier;
                weak.Punch();
            }

            Vector3 point = target.transform.position;
            target.TakeShot(damage, _run.Pierce > 0);

            if (_run.SplashChance > 0f && Random.value < _run.SplashChance) Hurt(point, target, PerkConstants.SplashRadius,
                Mathf.RoundToInt(_damage * PerkConstants.SplashDamage));
            if (Blasts) Blast(point, target);
        }

        // A rocket: everybody near the hit gets the whole damage.
        private void Blast(Vector3 center, Enemy struck)
        {
            center.y = 0f;
            var weapon = _weapon;
            _pools.Spawn<PooledFx>(PoolKeys.BlastFx, center + Vector3.up, Quaternion.identity);
            _sound.Play(SoundId.Explosion);
            Hurt(center, struck, weapon.blastRadius * _run.BlastRadius, _damage);

            for (int i = 0; i < _run.Cluster; i++)
            {
                Vector3 direction = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
                _pools.Spawn<Bullet>(PoolKeys.Bullet, center + Vector3.up * SplinterHeight, Quaternion.LookRotation(direction))
                    .Launch(direction, _run.Damage * PerkConstants.ClusterDamage);
            }
        }

        // Explosive Rounds and rockets: damage to every other zombie near the hit.
        private void Hurt(Vector3 center, Enemy struck, float radius, int damage)
        {
            float radiusSqr = radius * radius;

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
