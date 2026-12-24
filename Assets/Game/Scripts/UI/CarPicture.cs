using ArmorRush.Meta;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace ArmorRush.UI
{
    /// <summary>The picture of a car on a screen shows the car the player drives.</summary>
    [RequireComponent(typeof(Image))]
    public class CarPicture : MonoBehaviour
    {
        private LoadoutService _loadout;
        private Image _image;

        [Inject]
        public void Construct(LoadoutService loadout) => _loadout = loadout;

        private void OnEnable()
        {
            if (_image == null) _image = GetComponent<Image>();
            if (_loadout != null && _loadout.Car.icon != null) _image.sprite = _loadout.Car.icon;
        }
    }
}
