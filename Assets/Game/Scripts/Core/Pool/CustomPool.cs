using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace ArmorRush.Core
{
    public class CustomPool<T> where T : Component
    {
        private readonly ObjectPool<T> pool;
        private readonly System.Func<T> factory;
        private readonly HashSet<T> activeObjects;

        public CustomPool(System.Func<T> factory, int maxSize)
        {
            activeObjects = new HashSet<T>();
            this.factory = factory;
            pool = new ObjectPool<T>(
                OnCreateObject,
                OnGet,
                OnRelease,
                OnDestroy,
                maxSize: maxSize
            );
        }

        private void OnDestroy(T obj)
        {
            Object.Destroy(obj.gameObject);
        }

        private void OnRelease(T obj)
        {
            obj.gameObject.SetActive(false);
            activeObjects.Remove(obj);
        }

        private void OnGet(T obj)
        {
            obj.gameObject.SetActive(true);
            activeObjects.Add(obj);
            
        }

        private T OnCreateObject()
        {
            var obj = factory();
            obj.gameObject.SetActive(false);
            var script = obj.GetComponent<IPooledObject>();
            script.SetPool(this);
            return obj;
        }

        public T Get()
        {
            return pool.Get();
        }

        public void Release(T obj)
        {
            pool.Release(obj);
        }

        public int CountInactive => pool.CountInactive;

        public int CountActive => activeObjects.Count;

        public int PoolSize => pool.CountAll;
    }
}