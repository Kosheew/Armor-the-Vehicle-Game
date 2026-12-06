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

        [SerializeField] private EnemySettings enemySettings;
        [SerializeField] private HealthView healthView;
        [SerializeField] private Transform model;
        [SerializeField] private EnemySkin skin;

        private float _speedChange;
        private EnemySettings.Kind _kind;
        private int _kindIndex;
        private EnemyAbility[] _abilities;
        private EnemyAbility _ability;
        private Vector3 _modelScale;
        private Quaternion _modelRotation;

        private IPoolService _pools;
        private IVibrationService _vibration;
        private HealthModel _health;
        private Rigidbody _rb;
        private Animator _animator;
        private RunModifiers _run;
        private RunStats _stats;
        private ISoundService _sound;

        private ITargetHandler _target;
        private IAnimationHandler<float> _speedAnimationHandler;
        private IAnimationResetHandler _speedResetHandler;

        private int MaxHealth => Mathf.RoundToInt(enemySettings.Health * _kind.health * _run.EnemyHealth);
        public int KindIndex => _kindIndex;

        /// <summary>What this zombie deals to the car: on contact, as a blast, or as a spit.</summary>
        public int ContactDamage => Mathf.RoundToInt(enemySettings.Damage * _kind.damage * _run.EnemyDamage);

        private float Speed => enemySettings.Speed * _kind.speed;

        [Inject]
        public void Construct(ITargetHandler target, IAnimationHandler<float> speedAnimation, IAnimationResetHandler speedReset,
            RunModifiers run, RunStats stats, ISoundService sound, IVibrationService vibration, IPoolService pools)
        {
            _target = target;
            _speedAnimationHandler = speedAnimation;
            _speedResetHandler = speedReset;
            _run = run;
            _stats = stats;
            _sound = sound;
            _vibration = vibration;
            _pools = pools;

            _rb = GetComponent<Rigidbody>();
            _animator = GetComponent<Animator>();

            _modelScale = model.localScale;
            _modelRotation = model.localRotation;
            _kind = enemySettings.GetKind(0);
            _abilities = GetComponents<EnemyAbility>();
            foreach (var ability in _abilities) ability.Bind(this);
            _health = new HealthModel(MaxHealth);
            _health.Changed += RefreshHealthView;
        }

        public void OnSpawned() => model.localRotation = _modelRotation;

        public void OnDespawned() => Stop();

        public void ResetEnemy()
        {
            _health.Reset(MaxHealth);
            healthView.gameObject.SetActive(false);
            Stop();
        }

        /// <summary>Turns into one of the kinds the level has unlocked. Call before <see cref="ResetEnemy"/>.</summary>
        public void ChangeKind()
        {
            int index = enemySettings.PickKind(_run.Level);
            if (IsCrowded(index)) index = 0;

            _ability?.End();
            _kindIndex = index;
            _kind = enemySettings.GetKind(index);
            _ability = FindAbility(_kind.behavior);
            _ability?.Begin();
            skin.Show(index);
            model.localScale = _modelScale * _kind.size;
        }

        public void Stop()
        {
            _rb.linearVelocity = Vector3.zero;
            _speedChange = 0;
            _speedResetHandler.ResetAnimation(_animator);
        }

        public void Despawn() => _pools.Despawn(this);

        public void TakeDamage(int damage)
        {
            if (!gameObject.activeSelf || _health.IsDepleted) return;

            healthView.gameObject.SetActive(true);
            _health.TakeDamage(damage);
            _stats.RegisterHit(transform.position, damage);

            if (_health.IsDepleted)
            {
                PlayEffect(PoolKeys.DeathFx);
                _ability?.Killed();
                _stats.RegisterKill();
                _sound.Play(SoundId.Kill);
                _vibration.Play(VibrationId.Kill);
                Despawn();
            }
            else
            {
                PlayEffect(PoolKeys.HitFx);
                _sound.Play(SoundId.Hit);
            }
        }

        public void UpdateObject()
        {
            MoveEnemy();
            if (!gameObject.activeSelf) return;

            _ability?.Tick();
            _speedAnimationHandler.UpdateAnimation(_animator, _speedChange);
        }

        private void OnCollisionEnter(Collision other)
        {
            // Only the car is hurt by a collision; enemies must not kill each other.
            if (!gameObject.activeSelf) return;
            if (!other.gameObject.TryGetComponent(out Car car) || car.Invulnerable) return;

            car.TakeDamage(Mathf.RoundToInt(enemySettings.Damage * _kind.damage * _run.EnemyDamage));
            PlayEffect(PoolKeys.DeathFx);
            _ability?.Touched();
            Despawn();
        }

        private void MoveEnemy()
        {
            Vector3 toTarget = _target.TargetPosition.position - transform.position;

            // Enemies that missed the car or fell off the road free their pool slot.
            if (toTarget.z > 30f || transform.position.y < -10f)
            {
                Despawn();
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
            _rb.linearVelocity = new Vector3(direction.x, _rb.linearVelocity.y, direction.z);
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
