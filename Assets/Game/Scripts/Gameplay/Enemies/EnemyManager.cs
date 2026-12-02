using System;
using System.Linq;
using ArmorRush.Core;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    public class EnemyManager : MonoBehaviour, IUpdatable
    {
        private Transform[] _spawnPoints;
        private GameSettings _gameSettings;
        private EnemySpawner _spawner;
        private RunModifiers _run;

        [Inject]
        public void Construct(EnemySpawner spawner, GameSettings gameSettings, RunModifiers run)
        {
            _spawner = spawner;
            _gameSettings = gameSettings;
            _run = run;
        }

        public void Init()
        {
            // Nearest first, so the spawner can tell the opening wave from the far points.
            _spawnPoints = GetComponentsInChildren<Transform>()
                .Where(t => t != transform)
                .OrderBy(t => t.position.z)
                .ToArray();

            if (_spawnPoints.Length == 0) throw new InvalidOperationException("EnemyManager has no spawn points.");

            _spawner.InitialSpawn(_spawnPoints);
        }

        public void UpdateObject()
        {
            _spawner.UpdateEnemies();
            _spawner.UpdateSpawning(_spawnPoints, _gameSettings.SpawnIntervalEnemy * _run.SpawnInterval);
        }

        public void StopAll() => _spawner.StopAll();

        public void DespawnAround(Vector3 center, float radius) => _spawner.DespawnAround(center, radius);
    }
}
