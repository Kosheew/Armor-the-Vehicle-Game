using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>The wind lines and the dust behind the wheels, only while the road is moving.</summary>
    public class DriveFx : MonoBehaviour
    {
        [SerializeField] private ParticleSystem[] systems;
        [SerializeField, Tooltip("These take the dust colour of the biome")]
        private ParticleSystem[] dust;

        private Ground _ground;
        private bool _on;

        [Inject]
        public void Construct(Ground ground, BiomeConfig biome)
        {
            _ground = ground;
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
            if (_on == _ground.IsMoving) return;

            _on = !_on;
            foreach (var system in systems)
            {
                if (_on) system.Play(false);
                else system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }
}
