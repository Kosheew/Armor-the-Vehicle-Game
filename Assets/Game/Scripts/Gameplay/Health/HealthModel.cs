using System;

namespace ArmorRush.Gameplay
{
    public class HealthModel
    {
        private int _maxHealth;
        private int _currentHealth;

        public event Action Depleted;
        public event Action Changed;

        public int Current => _currentHealth;
        public int Max => _maxHealth;
        public bool IsDepleted => _currentHealth <= 0;

        public HealthModel(int health)
        {
            Reset(health);
        }

        public void TakeDamage(int damage)
        {
            if (IsDepleted || damage <= 0) return;

            _currentHealth = Math.Max(0, _currentHealth - damage);
            Changed?.Invoke();

            if (IsDepleted) Depleted?.Invoke();
        }

        public void Reset(int maxHealth)
        {
            _maxHealth = Math.Max(1, maxHealth);
            Restore(_maxHealth);
        }

        public void Restore(int health)
        {
            _currentHealth = Math.Max(0, Math.Min(health, _maxHealth));
            Changed?.Invoke();
        }

        /// <summary>
        /// A new max that keeps the current value: a growth is added to it, a drop only clamps it.
        /// A depleted model stays depleted.
        /// </summary>
        public void ChangeMax(int maxHealth)
        {
            maxHealth = Math.Max(1, maxHealth);
            int growth = Math.Max(0, maxHealth - _maxHealth);
            _maxHealth = maxHealth;
            Restore(IsDepleted ? 0 : _currentHealth + growth);
        }
    }
}
