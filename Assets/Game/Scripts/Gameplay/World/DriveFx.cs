using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>The wind lines and the dust behind the wheels, only while the road is moving.</summary>
    public class DriveFx : MonoBehaviour
    {
        private const float DriveScale = 0.45f;

        [SerializeField, Tooltip("Only while the road runs")]
        private ParticleSystem[] systems;
        [SerializeField, Tooltip("In the drives to the garage too; takes the dust colour of the biome")]
        private ParticleSystem[] dust;

        private Ground _ground;
        private GarageDrive _drive;
        private Transform _car;
        private Vector3 _home;
        private bool _on, _dustOn;

        [Inject]
        public void Construct(Ground ground, BiomeConfig biome, GarageDrive drive, Car car)
        {
            _ground = ground;
            _drive = drive;
            _car = car.transform;
            _home = transform.position;
            foreach (var system in dust)
            {
                var main = system.main;
                var color = biome.dust;
                color.a = main.startColor.color.a;
                main.startColor = color;
            }
        }

        private void Update()
        {
            bool driving = _drive.Step != 0f;
            // Between the road and the garage the dust goes with the car, before the wheels in reverse.
            if (driving)
                transform.SetPositionAndRotation(_car.position, Quaternion.Euler(0f, _car.eulerAngles.y + (_drive.Reversing ? 180f : 0f), 0f));

            bool moving = _ground.IsMoving;
            if (moving && !_on) transform.SetPositionAndRotation(_home, Quaternion.identity);
            if (_on != moving) Switch(systems, _on = moving);
            if (_dustOn == (moving || driving)) return;

            _dustOn = moving || driving;
            // The scale of a system is the size and the speed of its puffs: slow drives raise small ones.
            if (_dustOn) foreach (var system in dust) system.transform.localScale = Vector3.one * (moving ? 1f : DriveScale);
            Switch(dust, _dustOn);
        }

        private static void Switch(ParticleSystem[] list, bool on)
        {
            foreach (var system in list)
            {
                if (on) system.Play(false);
                else system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }
}
