namespace ArmorRush.Gameplay
{
    /// <summary>Multipliers for one run, built from the level and the bought upgrades.</summary>
    public class RunModifiers
    {
        public int Level = 1;
        public float CarHealth = 1f;
        public float Damage = 1f;
        public float FireRate = 1f;
        public float EnemyHealth = 1f;
        public float EnemyDamage = 1f;
        public float SpawnInterval = 1f;

        /// <summary>Everything holds a reference to this object, so new values are copied into it.</summary>
        public void CopyFrom(RunModifiers other)
        {
            Level = other.Level;
            CarHealth = other.CarHealth;
            Damage = other.Damage;
            FireRate = other.FireRate;
            EnemyHealth = other.EnemyHealth;
            EnemyDamage = other.EnemyDamage;
            SpawnInterval = other.SpawnInterval;
        }
    }
}
