using System.Collections.Generic;
using ArmorRush.Core;
using UnityEngine;

namespace ArmorRush.Gameplay
{
    public class EnemySpawner
    {
        private readonly List<Enemy> _enemies = new List<Enemy>();

        private readonly CustomPool<Enemy> _pool;
        private readonly int _maxEnemies;
        private float _spawnDelay;

        public EnemySpawner(CustomPool<Enemy> pool, GameSettings settings)
        {
            _pool = pool;
            _maxEnemies = settings.MaxEnemies;
        }

        public void InitialSpawn(Transform[] spawnPoints)
        {
            foreach (var spawnPoint in spawnPoints)
            {
                if (_pool.CountActive >= _maxEnemies) break;
                Spawn(spawnPoint.position);
            }
        }

        public void UpdateSpawning(Transform[] spawnPoints, float spawnInterval)
        {
            _spawnDelay += Time.deltaTime;
            if (_spawnDelay < spawnInterval) return;

            _spawnDelay = 0;
            if (_pool.CountActive >= _maxEnemies) return;

            // The near points are only for the opening wave: later ones would pop up next to the car.
            Spawn(spawnPoints[Random.Range(spawnPoints.Length / 2, spawnPoints.Length)].position);
        }

        public void UpdateEnemies()
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i].isActiveAndEnabled)
                    _enemies[i].UpdateObject();
            }
        }

        public void StopAll()
        {
            foreach (var enemy in _enemies)
            {
                if (enemy.isActiveAndEnabled) enemy.Stop();
            }
        }

        public void DespawnAround(Vector3 center, float radius)
        {
            foreach (var enemy in _enemies)
            {
                if (enemy.isActiveAndEnabled && (enemy.transform.position - center).sqrMagnitude <= radius * radius)
                    enemy.Despawn();
            }
        }

        private void Spawn(Vector3 position)
        {
            var enemy = _pool.Get();
            enemy.transform.position = position;
            enemy.ChangeKind();
            enemy.ResetEnemy();

            if (!_enemies.Contains(enemy)) _enemies.Add(enemy);
        }
    }
}
