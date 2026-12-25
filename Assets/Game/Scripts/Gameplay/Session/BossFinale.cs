using System;
using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>The big moment when a boss falls: slow motion, a closer camera, a chain of blasts and a fountain of coins.</summary>
    public class BossFinale : IInitializable, ITickable, IDisposable
    {
        // Real seconds: the win screen waits for BossFallDelay of the session, a little longer than this.
        private const float Seconds = 1.2f;
        private const float SlowMotion = 0.25f;
        private const float CameraIn = 0.25f;
        private const float CameraOut = 0.5f;
        private const float BlastEvery = 0.22f;
        private const float BlastSpread = 2.6f;

        private readonly BossRun _boss;
        private readonly CameraRig _camera;
        private readonly IPoolService _pools;
        private float _left;
        private float _blast;
        private int _blasts;

        public BossFinale(BossRun boss, CameraRig camera, IPoolService pools)
        {
            _boss = boss;
            _camera = camera;
            _pools = pools;
        }

        public void Initialize() => _boss.Fell += Begin;

        public void Dispose()
        {
            _boss.Fell -= Begin;
            if (_left > 0f) Time.timeScale = 1f;
        }

        private void Begin()
        {
            _left = Seconds;
            _blast = BlastEvery;
            _blasts = 0;
            Time.timeScale = SlowMotion;
            _camera.MoveTo(CameraShot.BossFall, CameraIn);
            _pools.Spawn<PooledFx>(PoolKeys.LootFx, _boss.FallPoint, Quaternion.identity);
        }

        public void Tick()
        {
            // Paused in a Boss Rush: the pause gives the normal speed back by itself.
            if (_left <= 0f || Time.timeScale <= 0f) return;

            float deltaTime = Time.deltaTime / Time.timeScale;
            _left -= deltaTime;
            _blast -= deltaTime;
            if (_blast <= 0f)
            {
                _blast += BlastEvery;
                float angle = _blasts++ * 2.4f;
                Vector3 place = _boss.FallPoint + new Vector3(Mathf.Cos(angle), 0.4f * _blasts - 0.8f, Mathf.Sin(angle)) * BlastSpread;
                _pools.Spawn<PooledFx>(PoolKeys.BlastFx, place, Quaternion.identity);
                _camera.Shake(0.25f);
            }

            if (_left > 0f) return;

            Time.timeScale = 1f;
            _camera.MoveTo(CameraShot.Chase, CameraOut);
        }
    }
}
