using UnityEngine;

namespace ArmorRush.Gameplay
{
    public interface ITargetHandler
    {
        bool TargetAlive { get; }
        Transform TargetPosition { get; }
    }
}
