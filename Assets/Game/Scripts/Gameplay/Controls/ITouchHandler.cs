using UnityEngine;

namespace ArmorRush.Gameplay
{
    public interface ITouchHandler
    {
        Vector2 GetTouchPosition();
        bool IsTouchActive();
    }
}
