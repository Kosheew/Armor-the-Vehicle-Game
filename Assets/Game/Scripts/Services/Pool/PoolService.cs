using System;
using System.Collections.Generic;
using ArmorRush.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;
using Object = UnityEngine.Object;

namespace ArmorRush.Services
{
    /// <summary>
    /// One instance per scene: the instances are made by the scene's container, so their injected services
    /// are the ones of the running level.
    /// </summary>
    public class PoolService : IPoolService
    {
        private const string Tag = "Pool";

        private readonly DiContainer _container;
        private readonly Scene _scene;
        private readonly Dictionary<string, Pool> _pools = new Dictionary<string, Pool>();
        private readonly Dictionary<int, PooledItem> _items = new Dictionary<int, PooledItem>(256);

        private readonly PoolsConfiguration _configuration;
        private Transform _root;

        public PoolService(DiContainer container, PoolsConfiguration configuration, Scene scene)
        {
            _container = container;
            _scene = scene;

            _configuration = configuration;
            if (configuration == null) GameLog.Error(Tag, "PoolsConfiguration is missing");
        }

        /// <summary>Creates every configured pool. Call once the scene is injected.</summary>
        public void Prewarm()
        {
            if (_configuration == null) return;

            foreach (var entry in _configuration.Entries)
            {
                if (entry != null && !HasPool(entry.PoolName)) CreatePool(entry.PoolName, entry.Prefab, entry.InitialSize);
            }
        }

        public bool HasPool(string key) => _pools.ContainsKey(key);

        public void CreatePool(string key, Component prefab, int initialSize)
        {
            if (string.IsNullOrEmpty(key) || prefab == null || _pools.ContainsKey(key))
            {
                GameLog.Error(Tag, $"Cannot create pool '{key}'");
                return;
            }

            if (_root == null)
            {
                _root = new GameObject("Pools").transform;
                // An explicit scene keeps pooled objects with the level while Loading is still the active one.
                if (_scene.IsValid()) SceneManager.MoveGameObjectToScene(_root.gameObject, _scene);
            }

            var poolRoot = new GameObject(key).transform;
            poolRoot.SetParent(_root, false);

            var pool = new Pool(this, key, prefab, poolRoot, initialSize);
            _pools.Add(key, pool);
            pool.Prewarm(initialSize);
        }

        public T Spawn<T>(string key, Vector3 position, Quaternion rotation) where T : Component
        {
            if (!_pools.TryGetValue(key, out var pool))
                throw new InvalidOperationException($"[Pool] No pool '{key}'. Add a PoolEntry to PoolsConfiguration.");

            return (T)pool.Spawn(position, rotation);
        }

        public void Despawn(Component instance)
        {
            if (instance == null) return;

            if (_items.TryGetValue(instance.gameObject.GetInstanceID(), out var item) && item != null) item.Release();
            else Object.Destroy(instance.gameObject);
        }

        public IReadOnlyList<Component> GetActive(string key) =>
            _pools.TryGetValue(key, out var pool) ? pool.Active : (IReadOnlyList<Component>)Array.Empty<Component>();

        /// <summary>One prefab's instances: a stack of free ones and a swap-remove list of active ones.</summary>
        internal sealed class Pool
        {
            private readonly PoolService _service;
            private readonly string _key;
            private readonly Component _prefab;
            private readonly Transform _root;
            private readonly Stack<PooledItem> _free;
            private readonly List<Component> _active;
            private readonly List<PooledItem> _activeItems;
            private bool _warned;

            public IReadOnlyList<Component> Active => _active;

            public Pool(PoolService service, string key, Component prefab, Transform root, int capacity)
            {
                _service = service;
                _key = key;
                _prefab = prefab;
                _root = root;
                capacity = Mathf.Max(4, capacity);
                _free = new Stack<PooledItem>(capacity);
                _active = new List<Component>(capacity);
                _activeItems = new List<PooledItem>(capacity);
            }

            public void Prewarm(int count)
            {
                for (int i = 0; i < count; i++) _free.Push(Create());
            }

            public Component Spawn(Vector3 position, Quaternion rotation)
            {
                PooledItem item = null;
                while (_free.Count > 0 && item == null) item = _free.Pop();

                if (item == null)
                {
                    if (!_warned)
                    {
                        _warned = true;
                        GameLog.Warning(Tag, $"'{_key}' grew past its initial size, raise it in its PoolEntry");
                    }

                    item = Create();
                }

                item.transform.SetPositionAndRotation(position, rotation);
                item.ActiveIndex = _active.Count;
                _active.Add(item.Main);
                _activeItems.Add(item);
                item.gameObject.SetActive(true);
                item.NotifySpawned();
                return item.Main;
            }

            public void Despawn(PooledItem item)
            {
                if (!RemoveActive(item)) return;

                item.NotifyDespawned();
                item.gameObject.SetActive(false);
                _free.Push(item);
            }

            /// <summary>The GameObject is gone (destroyed with its scene): stop tracking it.</summary>
            public void Forget(PooledItem item)
            {
                RemoveActive(item);
                _service._items.Remove(item.Id);
            }

            private PooledItem Create()
            {
                // Through the container, so [Inject] on the prefab's components runs.
                var instance = (Component)_service._container.InstantiatePrefabForComponent(_prefab.GetType(), _prefab, _root,
                    Array.Empty<object>());
                var go = instance.gameObject;
                go.SetActive(false);

                if (!go.TryGetComponent(out PooledItem item)) item = go.AddComponent<PooledItem>();
                item.Init(this, instance, go.GetComponentsInChildren<IPooledObject>(true));
                _service._items[item.Id] = item;
                return item;
            }

            private bool RemoveActive(PooledItem item)
            {
                int index = item.ActiveIndex;
                if (index < 0 || index >= _activeItems.Count || !ReferenceEquals(_activeItems[index], item)) return false;

                int last = _active.Count - 1;
                if (index != last)
                {
                    _active[index] = _active[last];
                    _activeItems[index] = _activeItems[last];
                    _activeItems[index].ActiveIndex = index;
                }

                _active.RemoveAt(last);
                _activeItems.RemoveAt(last);
                item.ActiveIndex = -1;
                return true;
            }
        }
    }
}
