using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>Rolls the wheels of the car by the metres it drives, on the road and into the garage.</summary>
    public class CarWheels : MonoBehaviour
    {
        [SerializeField, Tooltip("The wheels of every body; the height scale of each one is its radius")]
        private Transform[] wheels;

        private Ground _ground;
        private GarageDrive _drive;
        private float _metres;

        [Inject]
        public void Construct(Ground ground, GarageDrive drive)
        {
            _ground = ground;
            _drive = drive;
        }

        private void Update()
        {
            float step = _ground.Step + _drive.Step;
            if (step == 0f) return;

            _metres += step;
            foreach (var wheel in wheels)
            {
                if (wheel.gameObject.activeInHierarchy)
                    wheel.localRotation = Quaternion.Euler(_metres / wheel.localScale.y * Mathf.Rad2Deg % 360f, 0f, 0f);
            }
        }
    }
}
