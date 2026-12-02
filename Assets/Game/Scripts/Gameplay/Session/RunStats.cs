using System;

namespace ArmorRush.Gameplay
{
    public class RunStats
    {
        public int Kills { get; private set; }

        public event Action Changed;

        /// <summary>Where an enemy was hit and for how much.</summary>
        public event Action<UnityEngine.Vector3, int> EnemyHit;

        public void RegisterHit(UnityEngine.Vector3 position, int damage) => EnemyHit?.Invoke(position, damage);

        public void RegisterKill()
        {
            Kills++;
            Changed?.Invoke();
        }
    }
}
