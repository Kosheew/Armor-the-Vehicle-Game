using System;
using ArmorRush.Meta;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>The swappable parts of the car: which ones show depends on the bought upgrades.</summary>
    public class CarKit : MonoBehaviour
    {
        [Serializable]
        public class Module
        {
            public GameObject part;
            public UpgradeType upgrade;
            [Tooltip("Upgrade levels at which the part is mounted, both ends included")]
            public int fromLevel;
            public int toLevel = int.MaxValue;
        }

        [SerializeField] private Module[] modules;

        private ProgressService _progress;

        [Inject]
        public void Construct(ProgressService progress)
        {
            _progress = progress;
            Apply();
        }

        public void Apply()
        {
            if (_progress != null) Apply(_progress.GetUpgradeLevel);
        }

        public void Apply(Func<UpgradeType, int> levelOf)
        {
            foreach (var module in modules)
            {
                int level = levelOf(module.upgrade);
                module.part.SetActive(level >= module.fromLevel && level <= module.toLevel);
            }
        }
    }
}
