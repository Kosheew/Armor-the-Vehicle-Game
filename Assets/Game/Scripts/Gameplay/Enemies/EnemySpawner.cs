using ArmorRush.Services;
using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// Spawns what the level's <see cref="LevelWaves"/> say: bursts at a set time and streams whose gap shrinks as the
    /// safe zone gets closer. Everything it needs per wave is allocated once, when the run starts.
    /// </summary>
    public class EnemySpawner
    {
        private const float RoadHalfWidth = 7.5f;
        private const float SpawnHeight = 1.435f;
        private const float PairOffset = 4f;

        private readonly IPoolService _pools;
        private readonly ITargetHandler _target;
        private readonly WaveCatalog _catalog;
        private readonly RunModifiers _run;
        private readonly BossRun _boss;
        private readonly PerkGates _gates;
        private readonly int _maxEnemies;

        private WaveConfig[] _waves = System.Array.Empty<WaveConfig>();
        private float[] _delay = System.Array.Empty<float>();
        private int[] _spawned = System.Array.Empty<int>();
        private bool[] _launched = System.Array.Empty<bool>();

        public EnemySpawner(IPoolService pools, ITargetHandler target, GameSettings settings, WaveCatalog catalog,
            RunModifiers run, BossRun boss, PerkGates gates)
        {
            _gates = gates;
            _boss = boss;
            _pools = pools;
            _target = target;
            _catalog = catalog;
            _run = run;
            _maxEnemies = settings.MaxEnemies;
        }

        public void InitialSpawn()
        {
            var level = _catalog.Get(_run.WaveLevel);
            if (level == null || level.Waves == null)
            {
                Debug.LogError($"[EnemySpawner] No waves for level {_run.WaveLevel}");
                return;
            }

            _waves = level.Waves;
            _delay = new float[_waves.Length];
            _spawned = new int[_waves.Length];
            _launched = new bool[_waves.Length];

            for (int i = 0; i < _waves.Length; i++)
            {
                if (_waves[i].interval <= 0f && _waves[i].startTime <= 0f) LaunchBurst(i);
            }
        }

        public void UpdateSpawning(float elapsed, float progress)
        {
            if (_boss.ShouldSpawn(elapsed)) SpawnBoss();

            for (int i = 0; i < _waves.Length; i++)
            {
                var wave = _waves[i];
                if (elapsed < wave.startTime) continue;

                if (wave.interval <= 0f)
                {
                    LaunchBurst(i);
                    continue;
                }

                if (wave.duration > 0f && elapsed >= wave.startTime + wave.duration) continue;
                if (wave.count > 0 && _spawned[i] >= wave.count) continue;

                // No new zombies while a perk choice is open; the ones already walking keep coming.
                if (!_gates.IsOpen) _delay[i] += Time.deltaTime;
                float gap = wave.interval * _run.SpawnInterval * Mathf.Lerp(wave.paceStart, wave.paceEnd, progress) /
                            _boss.Density;
                if (_delay[i] < gap) continue;

                _delay[i] = 0;
                _spawned[i]++;
                Spawn(wave, Random.Range(wave.minDistance, wave.maxDistance));
                if (progress > wave.pairFromProgress && Random.value < wave.pairChance)
                    Spawn(wave, wave.maxDistance + PairOffset);
            }
        }

        private void LaunchBurst(int index)
        {
            if (_launched[index]) return;

            _launched[index] = true;
            var wave = _waves[index];
            for (int i = 0; i < wave.count; i++)
                Spawn(wave, wave.minDistance + i * wave.distanceStep + Random.Range(0f, wave.maxDistance - wave.minDistance));
        }

        // Walked backwards: a despawn moves the last enemy into the freed place.
        public void UpdateEnemies()
        {
            var active = _pools.GetActive(PoolKeys.Enemy);
            for (int i = active.Count - 1; i >= 0; i--)
            {
                // One update can kill several: a blast takes its neighbours along.
                if (i < active.Count) ((Enemy)active[i]).UpdateObject();
            }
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
                var enemy = (Enemy)active[i];
                if (enemy.IsBoss) continue;

                if ((enemy.transform.position - center).sqrMagnitude <= radius * radius) enemy.Despawn();
            }
        }

        // Ignores the cap on live zombies: the boss must always come.
        private void SpawnBoss()
        {
            var position = new Vector3(0f, SpawnHeight, _target.TargetPosition.position.z + BossConstants.SpawnDistance);
            var enemy = _pools.Spawn<Enemy>(PoolKeys.Enemy, position, Quaternion.identity);
            int kind = enemy.FindKind(_boss.Profile.Kind);
            if (kind < 0)
            {
                Debug.LogError($"[EnemySpawner] Level {_run.Level}: EnemySettings has no kind {_boss.Profile.Kind}");
                enemy.Despawn();
                _boss.Fail();
                return;
            }

            enemy.ChangeKind(kind);
            if (!enemy.IsBoss)
            {
                Debug.LogError("[EnemySpawner] The boss kind turned into a plain zombie");
                enemy.Despawn();
                _boss.Fail();
                return;
            }

            enemy.ResetEnemy();
        }

        private void Spawn(WaveConfig wave, float distance)
        {
            if (_pools.GetActive(PoolKeys.Enemy).Count >= _maxEnemies) return;

            var car = _target.TargetPosition.position;
            float x = Mathf.Clamp((wave.lane + Random.Range(-wave.spread, wave.spread)) * RoadHalfWidth, -RoadHalfWidth,
                RoadHalfWidth);
            var position = new Vector3(x, SpawnHeight, car.z + distance);
            var enemy = _pools.Spawn<Enemy>(PoolKeys.Enemy, position, Quaternion.identity);
            enemy.ChangeKind(wave.kind);
            enemy.ResetEnemy();
        }
    }
}
