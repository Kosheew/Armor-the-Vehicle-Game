using System;
using UnityEngine;

namespace ArmorRush.Services
{
    /// <summary>Added by the pool to every instance. <see cref="Release"/> lets an object return itself.</summary>
    [DisallowMultipleComponent]
    public sealed class PooledItem : MonoBehaviour
    {
        private PoolService.Pool _pool;
        private IPooledObject[] _listeners = Array.Empty<IPooledObject>();

        internal Component Main { get; private set; }
        internal int ActiveIndex { get; set; } = -1;
        internal int Id { get; private set; }

        public bool IsSpawned => ActiveIndex >= 0;

        internal void Init(PoolService.Pool pool, Component main, IPooledObject[] listeners)
        {
            _pool = pool;
            Main = main;
            _listeners = listeners;
            Id = gameObject.GetInstanceID();
        }

        /// <summary>Back to the pool; nothing happens when it is already there.</summary>
        public void Release()
        {
            if (_pool != null && IsSpawned) _pool.Despawn(this);
        }

        internal void NotifySpawned()
        {
            foreach (var listener in _listeners) listener.OnSpawned();
        }

        internal void NotifyDespawned()
        {
            foreach (var listener in _listeners) listener.OnDespawned();
        }

        private void OnDestroy() => _pool?.Forget(this);
    }
}
