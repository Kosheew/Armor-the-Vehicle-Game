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
            new Kind { name = "Brute", health = 2.8f, speed = 0.7f, damage = 2f, size = 1.3f, fromLevel = 3, weight = 0.8f }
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
    }
}
