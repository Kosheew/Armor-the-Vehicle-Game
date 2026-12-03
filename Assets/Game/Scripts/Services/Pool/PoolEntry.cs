using UnityEngine;

namespace ArmorRush.Services
{
    /// <summary>One pool: its key, the pooled component of a prefab and how many to make up front.</summary>
    [CreateAssetMenu(fileName = "PoolEntry", menuName = "Settings/Pool Entry")]
    public class PoolEntry : ScriptableObject
    {
        [SerializeField] private string poolName;
        [SerializeField, Min(0), Tooltip("Size it to the peak on screen: growing past it allocates")]
        private int initialSize = 8;
        [SerializeField, Tooltip("Drag the pooled component of the prefab here")]
        private Component prefab;

        public string PoolName => poolName;
        public int InitialSize => initialSize;
        public Component Prefab => prefab;
    }
}
