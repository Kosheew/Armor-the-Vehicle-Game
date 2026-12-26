using ArmorRush.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using Zenject;

namespace ArmorRush.UI
{
    /// <summary>The free part of a garage screen: a finger drawn across it turns the car on the lift.</summary>
    public class CarTurner : MonoBehaviour, IDragHandler
    {
        private const float DegreesPerScreen = 260f;

        private GarageDrive _drive;

        [Inject]
        public void Construct(GarageDrive drive) => _drive = drive;

        public void OnDrag(PointerEventData eventData) =>
            _drive.Turn(-eventData.delta.x / Screen.width * DegreesPerScreen);
    }
}
