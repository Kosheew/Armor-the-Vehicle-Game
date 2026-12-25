#if UNITY_EDITOR
using System;
using System.Globalization;
using System.IO;
using ArmorRush.Infrastructure;
using ArmorRush.Meta;
using ArmorRush.Services;
using ArmorRush.UI;
using UnityEngine;
using Zenject;
using Random = UnityEngine.Random;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// Plays the game by itself in the Editor: for videos, and for the run through all levels that checks the balance.
    /// It aims like a finger does, with a late reaction and a miss, and writes every finished run to a CSV line.
    /// </summary>
    public class AutoPilot : ITouchHandler, ITickable, IInitializable, IDisposable
    {
        private const float MuzzleHeight = 2.5f;
        private const float ResultSeconds = 1.5f;
        private const float BossFocusDistance = 24f;

        // The place in the list of levels outlives the scene.
        private static int _listIndex;

        private readonly AutoPilotConfig _config = AutoPilotConfig.Load();
        private readonly LazyInject<UIRoot> _ui;
        private readonly LazyInject<GameSession> _session;
        private readonly LazyInject<PerkGates> _gates;
        private readonly LazyInject<PerkService> _perks;
        private readonly LazyInject<Car> _car;
        private readonly IPoolService _pools;
        private readonly GameFlowStateMachine _flow;
        private readonly GameLaunch _launch;
        private readonly ProgressService _progress;
        private readonly SaveService _save;
        private readonly RunStats _stats;
        private readonly TimerModel _timer;

        private Camera _camera;
        private Enemy _target;
        private BossProjectile _shot;
        private float _retarget;
        private float _error;
        private int _gate = -1;
        private int _gateMoment;
        private float _resultTime;
        private bool _started;
        private bool _finished;
        private int? _vSync;

        public AutoPilot(LazyInject<UIRoot> ui, LazyInject<GameSession> session, LazyInject<PerkGates> gates,
            LazyInject<PerkService> perks, LazyInject<Car> car, IPoolService pools, GameFlowStateMachine flow,
            GameLaunch launch, ProgressService progress, SaveService save, RunStats stats, TimerModel timer)
        {
            _ui = ui;
            _session = session;
            _gates = gates;
            _perks = perks;
            _car = car;
            _pools = pools;
            _flow = flow;
            _launch = launch;
            _progress = progress;
            _save = save;
            _stats = stats;
            _timer = timer;
        }

        public void Initialize()
        {
            Directory.CreateDirectory(AutoPilotConfig.Folder);
            Application.logMessageReceived += KeepError;
            Debug.Log("[AutoPilot] On");
        }

        public void Dispose()
        {
            Application.logMessageReceived -= KeepError;
            // The Editor writes it into ProjectSettings.
            if (_vSync.HasValue) QualitySettings.vSyncCount = _vSync.Value;
        }

        private static void KeepError(string message, string stack, LogType type)
        {
            if (type != LogType.Log && type != LogType.Warning)
                File.AppendAllText(AutoPilotConfig.ErrorsPath, $"{type}: {message}\n{stack}\n");
        }

        public bool IsTouchActive() => TryFindAim(out _);

        public Vector2 GetTouchPosition()
        {
            TryFindAim(out var point);
            return _camera.WorldToScreenPoint(point);
        }

        public void Tick()
        {
            if (_camera == null)
            {
                _camera = Camera.main;
                if (_config.fast) SpeedUp();
            }

            if (_config.idle || _flow.IsTransitioning || _finished) return;

            var session = _session.Value;
            switch (session.State)
            {
                case GameState.Menu:
                    if (_started || _flow.ActiveStateType == null) return;
                    _started = true;
                    if (ChooseLevel()) _flow.ForceEnter<EnterLevelFlowState>();
                    else if (_flow.ActiveStateType == typeof(EnterMenuFlowState)) _ui.Value.StartRun();
                    break;
                case GameState.Playing:
                    Look();
                    if (_config.secondsPerLevel > 0f && _timer.Elapsed >= _config.secondsPerLevel) Leave(false);
                    break;
                case GameState.Won:
                case GameState.OutOfArmor:
                    _resultTime += Time.unscaledDeltaTime;
                    if (_resultTime >= ResultSeconds) Leave(session.State == GameState.Won);
                    break;
            }
        }

        private void SpeedUp()
        {
            Time.captureDeltaTime = 1f / 30f;
            _vSync ??= QualitySettings.vSyncCount;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            _camera.cullingMask = 0;
            AudioListener.volume = 0f;
        }

        // True when the save has to be moved to another level, which needs a fresh scene.
        private bool ChooseLevel()
        {
            if (!string.IsNullOrEmpty(_config.mode))
            {
                var mode = Enum.Parse<RunMode>(_config.mode);
                if (_launch.Mode == mode) return false;
                _launch.Mode = mode;
                return true;
            }

            if (_config.levels.Length == 0) return false;

            var data = _save.Data;
            int level = _config.levels[_listIndex % _config.levels.Length];
            bool same = data.level == level;
            data.level = level;
            if (_config.upgrades.Length > 0)
            {
                var steps = _config.upgrades[_listIndex % _config.upgrades.Length].Split('/');
                same &= Upgrade(steps[0], ref data.armorLevel);
                same &= Upgrade(steps[1], ref data.damageLevel);
                same &= Upgrade(steps[2], ref data.fireRateLevel);
                same &= Upgrade(steps[3], ref data.coinBonusLevel);
            }

            same &= PutOn(_config.weapons, ref data.weapon);
            same &= PutOn(_config.cars, ref data.car);
            same &= PutOn(_config.paints, ref data.paint);
            same &= PutOn(_config.trails, ref data.trail);
            if (same) return false;

            _save.Save();
            return true;
        }

        // True when nothing had to change.
        private static bool Upgrade(string text, ref int current)
        {
            int level = int.Parse(text);
            bool same = current == level;
            current = level;
            return same;
        }

        // True when nothing had to change.
        private static bool PutOn(string[] ids, ref string chosen)
        {
            if (ids.Length == 0) return true;

            string id = ids[_listIndex % ids.Length];
            bool same = chosen == id;
            chosen = id;
            return same;
        }

        private void Leave(bool won)
        {
            _finished = true;
            var session = _session.Value;
            int level = session.Level;
            session.Abandon();
            Report(level, won);

            bool last = false;
            if (_config.levels.Length > 0)
            {
                _listIndex++;
                last = _listIndex >= _config.levels.Length;
                ChooseLevel();
            }
            else
            {
                if (!won && _progress.Attempts >= _config.maxAttempts) _save.Data.level = level + 1;
                last = _save.Data.level > _config.lastLevel;
            }

            if (_config.buy) Buy();
            if (last && _config.fast)
            {
                Debug.Log("[AutoPilot] Finished");
                UnityEditor.EditorApplication.isPlaying = false;
                return;
            }

            _flow.ForceEnter<EnterLevelFlowState>();
        }

        private void Buy()
        {
            while (true)
            {
                var cheapest = UpgradeType.Armor;
                int cost = int.MaxValue;
                foreach (UpgradeType type in Enum.GetValues(typeof(UpgradeType)))
                {
                    if (_progress.IsMaxed(type) || _progress.GetUpgradeCost(type) >= cost) continue;

                    cheapest = type;
                    cost = _progress.GetUpgradeCost(type);
                }

                if (cost == int.MaxValue || !_progress.TryUpgrade(cheapest)) return;
            }
        }

        private void Report(int level, bool won)
        {
            var car = _car.Value;
            var perks = "";
            foreach (var perk in _perks.Value.AllPerks)
            {
                if (_perks.Value.GetStacks(perk.Id) > 0) perks += $"{perk.Id}x{_perks.Value.GetStacks(perk.Id)} ";
            }

            string line = string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3:0.0},{4:0.00},{5},{6},{7},{8}/{9}/{10}/{11},{12}",
                level, _progress.Attempts, won ? 1 : 0, _timer.Elapsed, (float)Mathf.Max(0, car.Health) / car.MaxHealth,
                _stats.Kills, _session.Value.Reward, _progress.Coins, _save.Data.armorLevel, _save.Data.damageLevel,
                _save.Data.fireRateLevel, _save.Data.coinBonusLevel, perks.Trim());
            File.AppendAllText(AutoPilotConfig.ReportPath, line + "\n");
        }

        // Once per reaction time the bot looks at the road again and picks what to shoot.
        private void Look()
        {
            _retarget -= Time.deltaTime;
            if (_retarget > 0f) return;

            _retarget = _config.reaction;
            _error = Random.Range(-_config.aimError, _config.aimError);

            var gates = _gates.Value;
            if (gates.IsOpen && gates.Moment != _gateMoment)
            {
                _gateMoment = gates.Moment;
                _gate = Random.Range(0, gates.Count);
            }

            _target = FindTarget();
            _shot = _config.precise ? FindShot(PoolKeys.ThrownBarrel) ?? FindShot(PoolKeys.BossSpit) : null;
        }

        // The one with the target on it, then the one that lands first.
        private BossProjectile FindShot(string key)
        {
            BossProjectile best = null;
            foreach (var item in _pools.GetActive(key))
            {
                var shot = (BossProjectile)item;
                if (shot.Returning || shot.transform.position.z < 4f) continue;
                bool sooner = best == null || shot.transform.position.z < best.transform.position.z;
                if (best == null || shot.Shootable == best.Shootable ? sooner : shot.Shootable) best = shot;
            }

            return best;
        }

        private Enemy FindTarget()
        {
            Vector3 car = _car.Value.TargetPosition.position;
            Enemy best = null;
            Enemy boss = null;
            float nearest = float.MaxValue;

            foreach (var item in _pools.GetActive(PoolKeys.Enemy))
            {
                var enemy = (Enemy)item;
                Vector3 offset = enemy.transform.position - car;
                if (offset.z < 1f) continue;
                if (enemy.IsBoss)
                {
                    boss = enemy;
                    continue;
                }

                float distance = offset.magnitude;
                if (distance >= nearest) continue;

                nearest = distance;
                best = enemy;
            }

            // The brood covers the weak spot of its queen.
            bool brood = _config.precise && boss != null && best != null && !boss.WeakSpot.gameObject.activeSelf;
            return boss != null && nearest > BossFocusDistance && !brood ? boss : best;
        }

        private bool TryFindAim(out Vector3 point)
        {
            point = default;
            if (_camera == null || _session.Value.State != GameState.Playing) return false;

            Vector3 car = _car.Value.TargetPosition.position;
            var gates = _gates.Value;
            if (gates.IsOpen && _gate >= 0 && _gate < gates.Count && gates.GateAt(_gate) != null)
                point = gates.GateAt(_gate).transform.position;
            else if (_shot != null && _shot.gameObject.activeSelf && !_shot.Returning)
                point = _shot.transform.position;
            else if (_target != null && _target.gameObject.activeSelf)
                point = _config.precise && _target.IsBoss && _target.WeakSpot.gameObject.activeSelf
                    ? _target.WeakSpot.transform.position
                    : _target.transform.position;
            else return false;

            point.x += Mathf.Tan(_error * Mathf.Deg2Rad) * (point.z - car.z);
            point.y = MuzzleHeight;
            return true;
        }
    }
}
#endif
