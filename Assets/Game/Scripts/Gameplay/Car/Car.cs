using System;
using ArmorRush.Core;
using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    public class Car : MonoBehaviour, IDamageable, ITargetHandler
    {
        [SerializeField] private CarSettings carSettings;
        [SerializeField] private HealthView healthView;
        [SerializeField] private GameObject car;

        private Animator _animator;
        private ParticleSystem _particleDie;
        private IAnimationHandler<bool> _damageAnimationHandler;
        private HealthModel _health;
        private SoundService _sound;
        private HapticsService _haptics;
        private RunModifiers _run;

        public event Action HealthChanged;

        public bool TargetAlive => _health != null && !_health.IsDepleted;
        public Transform TargetPosition => transform;
        public int Health => _health.Current;
        public int MaxHealth => _health.Max;
        public int BaseHealth => carSettings.Health;

        /// <summary>Damage is ignored outside of a running fight.</summary>
        public bool Invulnerable { get; set; } = true;

        [Inject]
        public void Construct(IAnimationHandler<bool> damageAnimation, SoundService sound, HapticsService haptics, RunModifiers run)
        {
            _damageAnimationHandler = damageAnimation;
            _sound = sound;
            _haptics = haptics;
            _run = run;
        }

        public void Init()
        {
            _animator = GetComponent<Animator>();
            _health = new HealthModel(Mathf.RoundToInt(carSettings.Health * _run.CarHealth));

            _particleDie = Instantiate(carSettings.ParticleDie, transform.position, Quaternion.identity, transform);

            _health.Changed += HandleHealthChanged;
            _health.Depleted += HandleDeath;
            HandleHealthChanged();
        }

        public void TakeDamage(int damage)
        {
            if (Invulnerable || !TargetAlive) return;

            _health.TakeDamage(damage);
            _damageAnimationHandler.UpdateAnimation(_animator, true);
            _sound.Play(SoundId.CarHit);
            _haptics.Play(HapticId.Light);
        }

        public void Revive(float healthFraction)
        {
            car.SetActive(true);
            _particleDie.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            _health.Restore(Mathf.CeilToInt(_health.Max * healthFraction));
        }

        private void HandleDeath()
        {
            _particleDie.Play();
            car.SetActive(false);
            _sound.Play(SoundId.Explosion);
            _haptics.Play(HapticId.Heavy);
        }

        private void HandleHealthChanged()
        {
            healthView.Show(_health.Current, _health.Max);
            HealthChanged?.Invoke();
        }
    }
}
