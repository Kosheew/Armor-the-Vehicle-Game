using UnityEngine;

namespace ArmorRush.Gameplay
{
    public interface IAnimationHandler<T>
    {
        void UpdateAnimation(Animator animator, T context);
    }
}
