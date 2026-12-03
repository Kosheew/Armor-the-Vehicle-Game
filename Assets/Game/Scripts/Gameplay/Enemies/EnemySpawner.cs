using ArmorRush.Services;
using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// A run opens with a thin first wave and builds up: the gap between zombies shrinks as the safe zone gets
    /// closer, and pairs start to show up in the second half.
    /// </summary>
    public class EnemySpawner
    {
        private const float RoadHalfWidth = 7.5f;
        private const float SpawnHeight = 1.435f;

        private const int FirstWave = 5;
        private const float FirstWaveDistance = 62f;
        private const float FirstWaveSpacing = 13f;
        private const float NearDistance = 92f;
        private const float FarDistance = 112f;

        private const float OpeningPace = 1.45f;
        private const float FinalPace = 0.68f;
        private const float PairChance = 0.2f;

        private readonly IPoolService _pools;
        private readonly ITargetHandler _target;
        private readonly int _maxEnemies;
        private float _spawnDelay;

        public EnemySpawner(IPoolService pools, ITargetHandler target, GameSettings settings)
        {
            _pools = pools;
            _target = target;
            _maxEnemies = settings.MaxEnemies;
        }

        public void InitialSpawn()
        {
            for (int i = 0; i < FirstWave; i++)
                Spawn(FirstWaveDistance + i * FirstWaveSpacing + Random.Range(0f, 5f));
        }

        public void UpdateSpawning(float baseInterval, float progress)
        {
            _spawnDelay += Time.deltaTime;
            if (_spawnDelay < baseInterval * Mathf.Lerp(OpeningPace, FinalPace, progress)) return;

            _spawnDelay = 0;
            Spawn(Random.Range(NearDistance, FarDistance));
            if (progress > 0.5f && Random.value < PairChance) Spawn(FarDistance + 4f);
        }

        // Walked backwards: a despawn moves the last enemy into the freed place.
        public void UpdateEnemies()
        {
            var active = _pools.GetActive(PoolKeys.Enemy);
            for (int i = active.Count - 1; i >= 0; i--) ((Enemy)active[i]).UpdateObject();
        }

        public void StopAll()
        {
            foreach (var enemy in _pools.GetActive(PoolKeys.Enemy)) ((Enemy)enemy).Stop();
        }

        public void DespawnAround(Vector3 center, float radius)
        {
            var active = _pools.GetActive(PoolKeys.Enemy);
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if ((active[i].transform.position - center).sqrMagnitude <= radius * radius) ((Enemy)active[i]).Despawn();
            }
        }

        private void Spawn(float distance)
        {
            if (_pools.GetActive(PoolKeys.Enemy).Count >= _maxEnemies) return;

            var car = _target.TargetPosition.position;
            var position = new Vector3(Random.Range(-RoadHalfWidth, RoadHalfWidth), SpawnHeight, car.z + distance);
            var enemy = _pools.Spawn<Enemy>(PoolKeys.Enemy, position, Quaternion.identity);
            enemy.ChangeKind();
            enemy.ResetEnemy();
        }
    }
}
