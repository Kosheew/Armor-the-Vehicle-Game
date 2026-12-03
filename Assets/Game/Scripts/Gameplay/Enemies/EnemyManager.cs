using ArmorRush.Core;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    public class EnemyManager : MonoBehaviour, IUpdatable
    {
        private GameSettings _gameSettings;
        private EnemySpawner _spawner;
        private RunModifiers _run;
        private TimerModel _timer;

        [Inject]
        public void Construct(EnemySpawner spawner, GameSettings gameSettings, RunModifiers run, TimerModel timer)
        {
            _spawner = spawner;
            _gameSettings = gameSettings;
            _run = run;
            _timer = timer;
        }

        public void Init() => _spawner.InitialSpawn();

        public void UpdateObject()
        {
            _spawner.UpdateEnemies();
            _spawner.UpdateSpawning(_gameSettings.SpawnIntervalEnemy * _run.SpawnInterval, _timer.Progress);
        }

        public void StopAll() => _spawner.StopAll();

        public void DespawnAround(Vector3 center, float radius) => _spawner.DespawnAround(center, radius);
    }
}
