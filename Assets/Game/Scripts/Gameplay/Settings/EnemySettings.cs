using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ArmorRush.Gameplay
{
    [CreateAssetMenu(fileName = "EnemySettings", menuName = "Settings/EnemySettings")]
    public class EnemySettings : ScriptableObject
    {
        /// <summary>One kind of zombie, as multipliers of the base values. The order matches the looks on the prefab.</summary>
        [Serializable]
        public class Kind
        {
            public string name;
            public float health = 1f;
            public float speed = 1f;
            public float damage = 1f;
            public float size = 1f;
            public int fromLevel = 1;
            [Tooltip("How often it spawns compared with the others")]
            public float weight = 1f;
            public EnemyBehavior behavior;
            [Tooltip("How many of this kind may be alive at once, 0 for no limit")]
            public int maxAlive;
            [Tooltip("Up to this level (inclusive) only one may be alive")]
            public int singleUntilLevel;
            [Tooltip("Wears the look of this kind (its index); 0 keeps the kind's own look")]
            public int lookOf;

            /// <summary>The cap on live zombies of this kind at a level, 0 for none.</summary>
            public int MaxAliveAt(int level) => maxAlive > 0 && level <= singleUntilLevel ? 1 : maxAlive;
        }

        [SerializeField, Tooltip("Particle effect triggered when the enemy is hit")]
        private ParticleSystem particleHit;

        [SerializeField, Tooltip("Damage dealt by the enemy")]
        private int damage;

        [SerializeField, Tooltip("Speed of the enemy")]
        private float speed;

        [SerializeField, Tooltip("Health of the enemy")]
        private int health;

        [SerializeField, Tooltip("Zombie kinds, unlocked by level")]
        private Kind[] kinds =
        {
            new Kind { name = "Walker", weight = 5f },
            new Kind { name = "Worker", health = 1.2f, speed = 0.9f, weight = 3f },
            new Kind { name = "Punk", health = 0.6f, speed = 1.5f, damage = 0.8f, size = 0.9f, fromLevel = 2, weight = 2.5f },
            new Kind { name = "Brute", health = 2.8f, speed = 0.7f, damage = 2f, size = 1.3f, fromLevel = 3, weight = 0.8f },
            new Kind { name = "Exploder", health = 0.7f, speed = 1.25f, damage = 4f, fromLevel = 6, weight = 1.2f, behavior = EnemyBehavior.Exploder, maxAlive = 3, singleUntilLevel = 10 },
            new Kind { name = "Spitter", health = 0.8f, speed = 0.8f, damage = 0.9f, fromLevel = 8, weight = 1.5f, behavior = EnemyBehavior.Spitter, maxAlive = 2, singleUntilLevel = 12 }
        };

        public ParticleSystem ParticleHit => particleHit;
        public int Damage => damage;
        public float Speed => speed;
        public int Health => health;
        public int KindCount => kinds.Length;

        /// <summary>A weighted random kind among those the level has unlocked.</summary>
        public int PickKind(int level)
        {
            float total = 0f;
            foreach (var kind in kinds)
            {
                if (level >= kind.fromLevel) total += kind.weight;
            }

            float roll = Random.value * total;
            for (int i = 0; i < kinds.Length; i++)
            {
                if (level < kinds[i].fromLevel) continue;

                roll -= kinds[i].weight;
                if (roll <= 0f) return i;
            }

            return 0;
        }

        public Kind GetKind(int index) => kinds[index];

        /// <summary>The kind with this name, or -1.</summary>
        public int FindKind(string kindName)
        {
            for (int i = 0; i < kinds.Length; i++)
            {
                if (kinds[i].name == kindName) return i;
            }

            return -1;
        }

        /// <summary>The first kind with this behaviour, or -1.</summary>
        public int FindKind(EnemyBehavior behavior)
        {
            for (int i = 0; i < kinds.Length; i++)
            {
                if (kinds[i].behavior == behavior) return i;
            }

            return -1;
        }
    }
}
