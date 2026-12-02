using ArmorRush.Core;
using ArmorRush.Services;
using UnityEngine;
using UnityEngine.SceneManagement;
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
        private Vector3 _modelScale;

        private CustomPool<Enemy> _objectPool;
        private HealthModel _health;
        private Rigidbody _rb;
        private Animator _animator;
        private ParticleSystem _particles;
        private RunModifiers _run;
        private RunStats _stats;
        private SoundService _sound;

        private ITargetHandler _target;
        private IAnimationHandler<float> _speedAnimationHandler;
        private IAnimationResetHandler _speedResetHandler;

        private int MaxHealth => Mathf.RoundToInt(enemySettings.Health * _kind.health * _run.EnemyHealth);
        private float Speed => enemySettings.Speed * _kind.speed;

        public void SetPool<T>(CustomPool<T> pool) where T : Component
        {
            if (_objectPool != null) return;
            _objectPool = pool as CustomPool<Enemy>;
        }

        [Inject]
        public void Construct(ITargetHandler target, IAnimationHandler<float> speedAnimation, IAnimationResetHandler speedReset,
            RunModifiers run, RunStats stats, SoundService sound)
        {
            _target = target;
            _speedAnimationHandler = speedAnimation;
            _speedResetHandler = speedReset;
            _run = run;
            _stats = stats;
            _sound = sound;

            _rb = GetComponent<Rigidbody>();
            _animator = GetComponent<Animator>();

            // Not parented: the effect has to outlive the enemy going back to the pool.
            _particles = Instantiate(enemySettings.ParticleHit);
            SceneManager.MoveGameObjectToScene(_particles.gameObject, gameObject.scene);

            _modelScale = model.localScale;
            _kind = enemySettings.GetKind(0);
            _health = new HealthModel(MaxHealth);
            _health.Changed += RefreshHealthView;
        }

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
            _kind = enemySettings.GetKind(index);
            skin.Show(index);
            model.localScale = _modelScale * _kind.size;
        }

        public void Stop()
        {
            _rb.linearVelocity = Vector3.zero;
            _speedChange = 0;
            _speedResetHandler.ResetAnimation(_animator);
        }

        public void Despawn()
        {
            // An inactive enemy is already in the pool: a second Release would throw.
            if (!gameObject.activeSelf) return;

            Stop();
            _objectPool.Release(this);
        }

        public void TakeDamage(int damage)
        {
            if (!gameObject.activeSelf || _health.IsDepleted) return;

            PlayHitEffect();
            healthView.gameObject.SetActive(true);
            _health.TakeDamage(damage);
            _stats.RegisterHit(transform.position, damage);

            if (_health.IsDepleted)
            {
                _stats.RegisterKill();
                _sound.Play(SoundId.Kill);
                Despawn();
            }
            else
            {
                _sound.Play(SoundId.Hit);
            }
        }

        public void UpdateObject()
        {
            MoveEnemy();
            if (gameObject.activeSelf) _speedAnimationHandler.UpdateAnimation(_animator, _speedChange);
        }

        private void OnCollisionEnter(Collision other)
        {
            // Only the car is hurt by a collision; enemies must not kill each other.
            if (!gameObject.activeSelf) return;
            if (!other.gameObject.TryGetComponent(out Car car) || car.Invulnerable) return;

            car.TakeDamage(Mathf.RoundToInt(enemySettings.Damage * _kind.damage * _run.EnemyDamage));
            PlayHitEffect();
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

        private void PlayHitEffect()
        {
            _particles.transform.position = transform.position + new Vector3(0, 1.5f, 0);
            _particles.Play();
        }

        private void RefreshHealthView() => healthView.Show(_health.Current, _health.Max);
    }
}
