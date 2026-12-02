using UnityEngine;

namespace ArmorRush.Core
{
    public interface IPooledObject
    {
        void SetPool<T>(CustomPool<T> pool) where T : Component;
    }
}
