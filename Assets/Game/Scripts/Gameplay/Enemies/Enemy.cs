using ArmorRush.Core;
using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    [RequireComponent(typeof(Rigidbody), typeof(Animator))]
    public class Enemy : MonoBehaviour, IDamageable, IPooledObject, IUpdatable
    {
        private const float ChaseDistance = 15f;
        private const float TurnSharpness = 15f;

        // A bullet pushes a zombie back; the push fades in a few frames, so only a steady fire holds it.
        private const float PushSpeed = 11f;
        private const float PushFade = 10f;
        private const float HitPunch = 0.14f;

        [SerializeField] private EnemySettings enemySettings;
        [SerializeField] private HealthView healthView;
        [SerializeField] private Transform model;
        [SerializeField] private EnemySkin skin;
        [SerializeField] private CapsuleCollider shape;
        [SerializeField] private WeakSpot weakSpot;

        private float _speedChange;
        private EnemySettings.Kind _kind;
        private int _kindIndex;
        private EnemyAbility[] _abilities;
        private EnemyAbility _ability;
        private Vector3 _modelScale;
        private Vector3 _modelPosition;
        private float _radius;
        private bool _onIce;
        private float _rush = 1f;
        private float _rushLeft;
        private Quaternion _modelRotation;
        private BodyTint _tint;
        private Vector3 _push;

        // Incendiary perk: damage per second, seconds left, time to the next tick, damage not dealt yet.
        private float _burnDps;
        private float _burnLeft;
        private float _burnTick;
        private float _burnBuffer;

        private IPoolService _pools;
        private HealthModel _health;
        private Rigidbody _rb;
        private Animator _animator;
        private RunModifiers _run;
        private RunStats _stats;
        private BossRun _boss;
        private ISoundService _sound;

        private ITargetHandler _target;
        private IAnimationHandler<float> _speedAnimationHandler;
        private IAnimationResetHandler _speedResetHandler;

        private int MaxHealth => Mathf.RoundToInt(enemySettings.Health * _kind.health * _run.EnemyHealth *
                                                  (IsBoss ? _boss.HealthMul : 1f));
        public int KindIndex => _kindIndex;
        public int FindKind(string kindName) => enemySettings.FindKind(kindName);
        public float Size => _kind.size;

        /// <summary>The glowing place of a boss; hidden on everybody else.</summary>
        public WeakSpot WeakSpot => weakSpot;
        public bool IsBoss => _kind.behavior == EnemyBehavior.Boss;

        /// <summary>Health now and at most, as the health bar shows them.</summary>
        public int Health => _health.Current;
        public int HealthMax => _health.Max;

        /// <summary>What this zombie deals to the car: on contact, as a blast, or as a spit.</summary>
        public int ContactDamage => Mathf.RoundToInt(enemySettings.Damage * _kind.damage * _run.EnemyDamage);

        // Below 1 with the Frost perk, which bites twice on ice.
        private float Frost => _onIce ? _run.EnemySpeed * _run.EnemySpeed : _run.EnemySpeed;

        private float Speed => enemySettings.Speed * _kind.speed * _rush *
                               (_ability != null && _ability.IgnoresFrost ? 1f : Frost);

        [Inject]
        public void Construct(ITargetHandler target, IAnimationHandler<float> speedAnimation, IAnimationResetHandler speedReset,
            RunModifiers run, RunStats stats, ISoundService sound, IPoolService pools, BossRun boss, BiomeConfig biome)
        {
            _onIce = biome.rule == BiomeRule.Ice;
            _boss = boss;
            _target = target;
            _speedAnimationHandler = speedAnimation;
            _speedResetHandler = speedReset;
            _run = run;
            _stats = stats;
            _sound = sound;
            _pools = pools;

            _rb = GetComponent<Rigidbody>();
            _animator = GetComponent<Animator>();

            _modelScale = model.localScale;
            _modelPosition = model.localPosition;
            _radius = shape.radius;
            _modelRotation = model.localRotation;
            _kind = enemySettings.GetKind(0);
            _tint = new BodyTint(skin.Body);
            _abilities = GetComponents<EnemyAbility>();
            foreach (var ability in _abilities) ability.Bind(this);
            weakSpot.Hide();
            _health = new HealthModel(MaxHealth);
            _health.Changed += RefreshHealthView;
        }

        /// <summary>Raises the body off the ground, for a jump; the collider stays.</summary>
        public void Lift(float height) => model.localPosition = _modelPosition + Vector3.up * height;

        /// <summary>Runs faster for a moment; a new call prolongs it, the boosts do not add up.</summary>
        public void Rush(float factor, float seconds)
        {
            _rush = factor;
            _rushLeft = seconds;
        }

        /// <summary>Puts another zombie of the named kind on the road. Null when there is no such kind.</summary>
        public Enemy Call(string kindName, Vector3 position)
        {
            int kind = enemySettings.FindKind(kindName);
            if (kind < 0) return null;

            var enemy = _pools.Spawn<Enemy>(PoolKeys.Enemy, position, Quaternion.identity);
            enemy.ChangeKind(kind);
            enemy.ResetEnemy();
            return enemy;
        }

        /// <summary>A bullet: the ability may take a part of it first, a shield for one.</summary>
        public void TakeShot(int damage, bool piercing, bool weak)
        {
            if (_ability != null) damage = _ability.Absorb(damage, piercing, weak);
            if (damage > 0) TakeDamage(damage);
        }

        public void OnSpawned() => model.localRotation = _modelRotation;

        public void OnDespawned()
        {
            // Lets the ability clean up (a slam zone, the boss record); End is safe to call twice.
            _ability?.End();
            Stop();
            Extinguish();
            _tint.Clear();
        }

        public void ResetEnemy()
        {
            _health.Reset(MaxHealth);
            _rush = 1f;
            _rushLeft = 0f;
            healthView.gameObject.SetActive(false);
            Stop();
            _tint.Clear();
            Extinguish();
        }

        /// <summary>
        /// Incendiary perk: sets the zombie on fire for a few seconds. A new hit refreshes the time;
        /// the stronger fire wins, fires do not add up.
        /// </summary>
        public void Ignite(float damagePerSecond)
        {
            if (!gameObject.activeSelf || _health.IsDepleted || damagePerSecond <= 0f) return;

            if (_burnLeft <= 0f) _burnTick = PerkConstants.BurnTickSeconds;
            _burnDps = Mathf.Max(_burnDps, damagePerSecond);
            _burnLeft = PerkConstants.BurnSeconds;
        }

        /// <summary>
        /// Turns into the given kind, or into one of the kinds the level has unlocked when the index is out of range.
        /// A kind already at its per-level alive cap becomes the plain walker.
        /// Call before <see cref="ResetEnemy"/>.
        /// </summary>
        public void ChangeKind(int kindIndex = -1)
        {
            int index = kindIndex >= 0 && kindIndex < enemySettings.KindCount ? kindIndex : enemySettings.PickKind(_run.Level);
            if (IsCrowded(index)) index = 0;

            _ability?.End();
            _kindIndex = index;
            _kind = enemySettings.GetKind(index);
            _ability = FindAbility(_kind.behavior);
            // A giant must be hit where it is seen; ordinary zombies keep one easy size.
            shape.radius = _radius * Mathf.Max(1f, _kind.size * 0.65f);
            Lift(0f);
            _ability?.Begin();
            skin.Show(index);
            model.localScale = _modelScale * _kind.size;
        }

        public void Stop()
        {
            _rb.linearVelocity = Vector3.zero;
            _speedChange = 0;
            _push = Vector3.zero;
            _speedResetHandler.ResetAnimation(_animator);
        }

        public void Despawn() => _pools.Despawn(this);

        /// <summary>The colour an ability paints the body with; white is the plain look.</summary>
        public void Tint(Color color) => _tint.SetBase(color);

        /// <summary>A bullet or a blast: hurts, flashes and pushes back.</summary>
        public void TakeDamage(int damage)
        {
            if (!gameObject.activeSelf || _health.IsDepleted) return;

            _tint.Flash(IsBoss);
            if (!IsBoss) _push = AwayFromCar() * (PushSpeed / (_kind.size * _kind.size));
            Hurt(damage);
        }

        private void Hurt(int damage)
        {
            if (_ability != null) damage = _ability.Limit(damage);
            if (damage <= 0) return;

            healthView.gameObject.SetActive(true);
            _health.TakeDamage(damage);
            _stats.RegisterHit(transform.position, damage);

            if (_health.IsDepleted)
            {
                PlayEffect(PoolKeys.DeathFx);
                LeaveCorpse();
                // The kill is counted first: a boss death can end the run and pay the reward at once.
                _stats.RegisterKill();
                _ability?.Killed();
                Despawn();
            }
            else
            {
                PlayEffect(PoolKeys.HitFx);
                _sound.Play(SoundId.Hit);
                _ability?.Damaged(damage);
            }
        }

        public void UpdateObject()
        {
            MoveEnemy();
            if (!gameObject.activeSelf) return;

            _ability?.Tick();
            _speedAnimationHandler.UpdateAnimation(_animator, _speedChange);
            ShowHit(Time.deltaTime);
            if (_rushLeft > 0f && (_rushLeft -= Time.deltaTime) <= 0f) _rush = 1f;
            if (_burnLeft > 0f) Burn(Time.deltaTime);
        }

        // Fire damage is gathered every frame and dealt in whole points every tick; the rest goes out with the fire.
        private void Burn(float deltaTime)
        {
            float burning = Mathf.Min(deltaTime, _burnLeft);
            _burnBuffer += _burnDps * burning;
            _burnLeft -= burning;
            _burnTick -= burning;
            if (_burnTick > 0f && _burnLeft > 0f) return;

            _burnTick += PerkConstants.BurnTickSeconds;
            int damage = _burnLeft > 0f ? (int)_burnBuffer : Mathf.RoundToInt(_burnBuffer);
            _burnBuffer -= damage;
            if (_burnLeft <= 0f) Extinguish();

            // May kill and despawn this zombie, which also puts the fire out.
            if (damage > 0) Hurt(damage);
        }

        // The body swells for a moment together with the flash.
        private void ShowHit(float deltaTime)
        {
            if (_tint.FlashShare <= 0f) return;

            _tint.Tick(deltaTime);
            model.localScale = _modelScale * (_kind.size * (1f + HitPunch * _tint.FlashShare));
        }

        private Vector3 AwayFromCar()
        {
            Vector3 away = transform.position - _target.TargetPosition.position;
            away.y = 0f;
            return away.normalized;
        }

        private void LeaveCorpse()
        {
            var mesh = skin.CorpseMesh;
            if (mesh == null) return;

            float scale = _modelScale.x * _kind.size;
            Vector3 middle = model.position + Vector3.up * (mesh.bounds.extents.y * scale);
            _pools.Spawn<Corpse>(PoolKeys.Corpse, middle, model.rotation).Launch(mesh, scale, AwayFromCar(), model.position.y);
        }

        private void Extinguish()
        {
            _burnDps = 0f;
            _burnLeft = 0f;
            _burnTick = 0f;
            _burnBuffer = 0f;
        }

        private void OnCollisionEnter(Collision other)
        {
            // Only the car is hurt by a collision; enemies must not kill each other.
            if (!gameObject.activeSelf) return;
            if (_ability != null && !_ability.HurtsOnTouch) return;
            if (!other.gameObject.TryGetComponent(out Car car) || car.Invulnerable) return;

            car.TakeDamage(ContactDamage);
            PlayEffect(PoolKeys.DeathFx);
            _ability?.Touched();
            Despawn();
        }

        private void MoveEnemy()
        {
            Vector3 toTarget = _target.TargetPosition.position - transform.position;

            // Enemies that missed the car or fell off the road free their pool slot.
            if ((toTarget.z > 30f && (_ability == null || !_ability.Persistent)) || transform.position.y < -10f)
            {
                Despawn();
                return;
            }

            if (_ability != null && _ability.Drives(toTarget, out var driven))
            {
                HoldPosition(toTarget);
                _speedChange = driven.magnitude;
                _rb.linearVelocity = new Vector3(driven.x, _rb.linearVelocity.y, driven.z);
                return;
            }

            if (_ability != null && _ability.Holds(toTarget.sqrMagnitude))
            {
                HoldPosition(toTarget);
                return;
            }

            Vector3 direction = Vector3.back;

            if (_target.TargetAlive && toTarget.sqrMagnitude <= ChaseDistance * ChaseDistance)
            {
                direction = toTarget.normalized;
                _speedChange = Mathf.Lerp(_speedChange, Speed, Time.deltaTime * TurnSharpness);
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                model.rotation = Quaternion.Lerp(model.rotation, targetRotation, Time.deltaTime * TurnSharpness);
            }

            direction *= Speed;
            _push *= Mathf.Exp(-PushFade * Time.deltaTime);
            _rb.linearVelocity = new Vector3(direction.x + _push.x, _rb.linearVelocity.y, direction.z + _push.z);
        }

        // Stands still and keeps facing the car.
        private void HoldPosition(Vector3 toTarget)
        {
            _rb.linearVelocity = new Vector3(0f, _rb.linearVelocity.y, 0f);
            _speedChange = Mathf.Lerp(_speedChange, 0f, Time.deltaTime * TurnSharpness);
            if (!_target.TargetAlive || toTarget.sqrMagnitude < 0.01f) return;

            Quaternion targetRotation = Quaternion.LookRotation(toTarget.normalized);
            model.rotation = Quaternion.Lerp(model.rotation, targetRotation, Time.deltaTime * TurnSharpness);
        }

        private EnemyAbility FindAbility(EnemyBehavior behavior)
        {
            if (behavior == EnemyBehavior.None) return null;

            foreach (var ability in _abilities)
            {
                if (ability.Behavior == behavior) return ability;
            }

            return null;
        }

        // Kinds with a cap fall back to the plain walker once enough of them are on the road.
        private bool IsCrowded(int index)
        {
            int limit = enemySettings.GetKind(index).MaxAliveAt(_run.Level);
            if (limit <= 0) return false;

            int alive = 0;
            var active = _pools.GetActive(PoolKeys.Enemy);
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i] != this && ((Enemy)active[i])._kindIndex == index) alive++;
            }

            return alive >= limit;
        }

        private void PlayEffect(string key) =>
            _pools.Spawn<PooledFx>(key, transform.position + Vector3.up * 1.5f, Quaternion.identity);

        private void RefreshHealthView() => healthView.Show(_health.Current, _health.Max);
    }
}
