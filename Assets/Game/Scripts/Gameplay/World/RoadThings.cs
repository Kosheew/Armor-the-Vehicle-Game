using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>Puts the barrels or the fires of the biome on the road as it scrolls by.</summary>
    public class RoadThings : ITickable
    {
        private const float Ahead = 105f;
        private const float FirstAfter = 20f;
        private const float RoadSide = 6.5f;
        // Barrels never stand in the way of the car.
        private const float BarrelInner = 3.6f;

        private readonly IPoolService _pools;
        private readonly Ground _ground;
        private readonly Car _car;
        private readonly BiomeRule _rule;
        private float _left = FirstAfter;
        private int _count;

        public RoadThings(IPoolService pools, Ground ground, Car car, BiomeConfig biome)
        {
            _pools = pools;
            _ground = ground;
            _car = car;
            _rule = biome.rule;
        }

        public void Tick()
        {
            if (_rule != BiomeRule.Barrels && _rule != BiomeRule.Fire || !_ground.IsMoving) return;

            _left -= _ground.Step;
            if (_left > 0f) return;

            _count++;
            if (_rule == BiomeRule.Barrels) PlaceBarrels();
            else PlaceFire();
        }

        private void PlaceBarrels()
        {
            _left += Random.Range(34f, 52f);
            float side = _count % 2 == 0 ? 1f : -1f;
            float x = side * Random.Range(BarrelInner, RoadSide);
            Place<RoadBarrel>(PoolKeys.RoadBarrel, x, 0f);
            // Every third time a couple: the one sets off the other.
            if (_count % 3 == 0) Place<RoadBarrel>(PoolKeys.RoadBarrel, x - side * 0.8f, 5f);
        }

        private void PlaceFire()
        {
            _left += Random.Range(26f, 40f);
            // Every third fire lies in front of the car: it must be shot out.
            float x = _count % 3 == 0 ? Random.Range(-1f, 1f) : (_count % 2 == 0 ? 1f : -1f) * Random.Range(3.4f, RoadSide);
            Place<RoadFire>(PoolKeys.RoadFire, x, 0f);
        }

        private void Place<T>(string key, float x, float further) where T : RoadThing =>
            _pools.Spawn<T>(key, new Vector3(_car.transform.position.x + x, 0f, _car.transform.position.z + Ahead + further),
                Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
    }
}
