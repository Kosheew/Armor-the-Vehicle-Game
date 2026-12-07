using System;
using ArmorRush.Core;
using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    public class Car : MonoBehaviour, IDamageable, ITargetHandler, IRefreshableMaxHealth, IUpdatable
    {
        [SerializeField] private CarSettings carSettings;
        [SerializeField] private HealthView healthView;
        [SerializeField] private GameObject car;

        private Animator _animator;
        private ParticleSystem _particleDie;
        private IAnimationHandler<bool> _damageAnimationHandler;
        private HealthModel _health;
        private ISoundService _sound;
        private IVibrationService _vibration;
        private RunModifiers _run;

        // Fractions of a point of armor restored by the repair perk, kept until they add up to a whole point.
        private float _regenBuffer;

        public event Action HealthChanged;

        /// <summary>The car was just hit, or blew up.</summary>
        public event Action Damaged;

        public bool TargetAlive => _health != null && !_health.IsDepleted;
        public Transform TargetPosition => transform;
        public int Health => _health.Current;
        public int MaxHealth => _health.Max;
        public int BaseHealth => carSettings.Health;

        /// <summary>Damage is ignored outside of a running fight.</summary>
        public bool Invulnerable { get; set; } = true;

        [Inject]
        public void Construct(IAnimationHandler<bool> damageAnimation, ISoundService sound, IVibrationService vibration, RunModifiers run)
        {
            _damageAnimationHandler = damageAnimation;
            _sound = sound;
            _vibration = vibration;
            _run = run;
        }

        public void Init()
        {
            _animator = GetComponent<Animator>();
            _health = new HealthModel(MaxHealthFromRun);

            _particleDie = Instantiate(carSettings.ParticleDie, transform.position, Quaternion.identity, transform);

            _health.Changed += HandleHealthChanged;
            _health.Depleted += HandleDeath;
            HandleHealthChanged();
        }

        /// <summary>Picks up upgrades bought while the car stands in the menu.</summary>
        public void ApplyUpgrades() => _health.Reset(MaxHealthFromRun);

        /// <summary>Armor Plating perk: max armor grows mid-run and the car is healed by the growth.</summary>
        public void RefreshMaxHealth()
        {
            if (_health == null || MaxHealthFromRun == _health.Max) return;

            _health.ChangeMax(MaxHealthFromRun);
        }

        /// <summary>Called every frame of a running fight while the car is alive.</summary>
        public void UpdateObject() => Regenerate(Time.deltaTime);

        private int MaxHealthFromRun => Mathf.RoundToInt(carSettings.Health * _run.CarHealth);

        // Field Repair perk: a share of max armor per second, applied in whole points.
        private void Regenerate(float deltaTime)
        {
            if (_run.RegenPerSecond <= 0f || !TargetAlive || _health.Current >= _health.Max)
            {
                _regenBuffer = 0f;
                return;
            }

            _regenBuffer += _run.RegenPerSecond * _health.Max * deltaTime;
            if (_regenBuffer < 1f) return;

            int points = (int)_regenBuffer;
            _regenBuffer -= points;
            _health.Restore(_health.Current + points);
        }

        public void TakeDamage(int damage)
        {
            if (Invulnerable || !TargetAlive) return;

            // The first levels cannot be lost: the armor stops at a floor.
            _health.TakeDamage(FtueRules.AllowedDamage(_run.Level, _health.Current, _health.Max, damage));
            _damageAnimationHandler.UpdateAnimation(_animator, true);
            _sound.Play(SoundId.CarHit);
            _vibration.Play(VibrationId.CarHit);
            Damaged?.Invoke();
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
            _vibration.Play(VibrationId.Explosion);
            Damaged?.Invoke();
        }

        private void HandleHealthChanged()
        {
            healthView.Show(_health.Current, _health.Max);
            HealthChanged?.Invoke();
        }
    }
}
