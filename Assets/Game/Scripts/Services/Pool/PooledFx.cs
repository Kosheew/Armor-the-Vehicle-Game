using UnityEngine;

namespace ArmorRush.Services
{
    /// <summary>A particle effect that plays when spawned and returns itself when it is over.</summary>
    public class PooledFx : MonoBehaviour, IPooledObject
    {
        [SerializeField, Min(0.05f)] private float lifeTime = 1f;

        private ParticleSystem[] _systems;
        private PooledItem _item;
        private float _left;

        public void OnSpawned()
        {
            if (_systems == null) _systems = GetComponentsInChildren<ParticleSystem>(true);
            if (_item == null) _item = GetComponent<PooledItem>();

            _left = lifeTime;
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
