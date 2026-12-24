using ArmorRush.Services;
using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// A burning patch of the road: sets the zombies that run through it on fire and burns the car that drives over
    /// it. A few bullets put it out.
    /// </summary>
    public class RoadFire : RoadThing
    {
        private const float Radius = 2.6f;
        private const float CarRadius = 2.4f;
        private const float CheckEvery = 0.2f;
        // Shares of a plain zombie's armor and of its bite.
        private const float BurnShare = 0.35f;
        private const float CarShare = 1.2f;

        [SerializeField] private EnemySettings enemies;
        [SerializeField] private Transform flame;

        private float _check;
        private float _flicker;
        private bool _burntCar;

        public override void OnSpawned()
        {
            base.OnSpawned();
            _burntCar = false;
            _check = 0f;
            _flicker = Random.value * 10f;
        }

        protected override void Broken()
        {
            Pools.Spawn<PooledFx>(PoolKeys.SteamFx, transform.position + Vector3.up, Quaternion.identity);
            Pools.Despawn(this);
        }

        protected override void Struck() =>
            Pools.Spawn<PooledFx>(PoolKeys.HitFx, transform.position + Vector3.up, Quaternion.identity);

        protected override void Tick()
        {
            _flicker += Time.deltaTime;
            float size = 0.45f + 0.55f * Left;
            flame.localScale = new Vector3(size, size * (1f + 0.18f * Mathf.Sin(_flicker * 17f) + 0.1f * Mathf.Sin(_flicker * 29f)), size);

            _check -= Time.deltaTime;
            if (_check > 0f) return;

            _check = CheckEvery;
            Vector3 center = transform.position;
            float burn = enemies.Health * Run.EnemyHealth * BurnShare;
            var active = Pools.GetActive(PoolKeys.Enemy);
            for (int i = 0; i < active.Count; i++)
            {
                if ((active[i].transform.position - center).sqrMagnitude <= Radius * Radius) ((Enemy)active[i]).Ignite(burn);
            }

            Vector3 toCar = Car.transform.position - center;
            if (_burntCar || Mathf.Abs(toCar.x) > CarRadius || Mathf.Abs(toCar.z) > Radius + 1f) return;

            _burntCar = true;
            Car.TakeDamage(Mathf.RoundToInt(enemies.Damage * Run.EnemyDamage * CarShare));
        }
    }
}
