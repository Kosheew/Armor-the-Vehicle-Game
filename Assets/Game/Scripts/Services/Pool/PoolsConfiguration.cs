using UnityEngine;

namespace ArmorRush.Services
{
    /// <summary>All pools of a level. Asset: Resources/Configs/PoolsConfiguration.</summary>
    [CreateAssetMenu(fileName = "PoolsConfiguration", menuName = "Settings/Pools Configuration")]
    public class PoolsConfiguration : ScriptableObject
    {
        [SerializeField] private PoolEntry[] entries = new PoolEntry[0];

        public PoolEntry[] Entries => entries;
    }
}
