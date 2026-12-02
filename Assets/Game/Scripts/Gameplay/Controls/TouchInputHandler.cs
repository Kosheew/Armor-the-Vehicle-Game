using UnityEngine;
using UnityEngine.EventSystems;

namespace ArmorRush.Gameplay
{
    /// <summary>Finger on a device, left mouse button in the Editor. Presses on UI do not aim.</summary>
    public class TouchInputHandler : ITouchHandler
    {
        public Vector2 GetTouchPosition()
        {
            return Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
        }

        public bool IsTouchActive()
        {
            var events = EventSystem.current;

            if (Input.touchCount > 0)
                return events == null || !events.IsPointerOverGameObject(Input.GetTouch(0).fingerId);

            return Input.GetMouseButton(0) && (events == null || !events.IsPointerOverGameObject());
        }
    }
}
