using UnityEngine;
using Zenject;

namespace ArmorRush.Services
{
    /// <summary>A particle effect that plays when spawned and returns itself when it is over.</summary>
    public class PooledFx : MonoBehaviour, IPooledObject
    {
        [SerializeField, Min(0.05f)] private float lifeTime = 1f;
        [SerializeField, Tooltip("Heard with the effect when Loud is on")] private SoundId sound = SoundId.Blast;
        [SerializeField] private bool loud;

        private ISoundService _sound;

        private ParticleSystem[] _systems;
        private PooledItem _item;
        private float _left;

        [Inject]
        public void Construct(ISoundService soundService) => _sound = soundService;

        public void OnSpawned()
        {
            if (_systems == null) _systems = GetComponentsInChildren<ParticleSystem>(true);
            if (_item == null) _item = GetComponent<PooledItem>();

            _left = lifeTime;
            if (loud) _sound.Play(sound);
            foreach (var system in _systems)
            {
                system.Clear(false);
                system.Play(false);
            }
        }

        public void OnDespawned()
        {
            foreach (var system in _systems) system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void Update()
        {
            _left -= Time.deltaTime;
            if (_left <= 0f) _item.Release();
        }
    }
}
