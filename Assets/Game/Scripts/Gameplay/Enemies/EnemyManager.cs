using ArmorRush.Core;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    public class EnemyManager : MonoBehaviour, IUpdatable
    {
        private EnemySpawner _spawner;
        private TimerModel _timer;

        [Inject]
        public void Construct(EnemySpawner spawner, TimerModel timer)
        {
            _spawner = spawner;
            _timer = timer;
        }

        public void Init() => _spawner.InitialSpawn();

        public void UpdateObject()
        {
            _spawner.UpdateEnemies();
            _spawner.UpdateSpawning(_timer.Elapsed, _timer.Progress);
        }

        public void StopAll() => _spawner.StopAll();

        public void DespawnAround(Vector3 center, float radius) => _spawner.DespawnAround(center, radius);
    }
}
