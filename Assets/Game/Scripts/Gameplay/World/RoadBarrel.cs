using ArmorRush.Services;
using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>A fuel barrel: one bullet blows it up together with the zombies and the barrels around.</summary>
    public class RoadBarrel : RoadThing
    {
        private const float Radius = 8f;
        // In armor points of a plain zombie: kills the small ones, bites the big ones.
        private const float Power = 2.6f;

        [SerializeField] private EnemySettings enemies;

        protected override void Broken()
        {
            Vector3 center = transform.position;
            Pools.Spawn<PooledFx>(PoolKeys.BlastFx, center + Vector3.up * 1.5f, Quaternion.identity);
            Pools.Despawn(this);

            int damage = Mathf.RoundToInt(enemies.Health * Run.EnemyHealth * Power);
            // Walked backwards: the killed leave the list at once.
            var active = Pools.GetActive(PoolKeys.Enemy);
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (i < active.Count && IsNear(active[i], center)) ((Enemy)active[i]).TakeDamage(damage);
            }

            var barrels = Pools.GetActive(PoolKeys.RoadBarrel);
            for (int i = barrels.Count - 1; i >= 0; i--)
            {
                if (i < barrels.Count && IsNear(barrels[i], center)) ((RoadBarrel)barrels[i]).Hit(1);
            }
        }

        private static bool IsNear(Component other, Vector3 center) =>
            (other.transform.position - center).sqrMagnitude <= Radius * Radius;
    }
}
