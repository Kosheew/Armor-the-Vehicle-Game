using ArmorRush.Core;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    public class Ground : MonoBehaviour, IUpdatable
    {
        private GameSettings _gameSettings;
        private Vector3 _startPosition;

        [Inject]
        public void Construct(GameSettings gameSettings)
        {
            _gameSettings = gameSettings;
            _startPosition = transform.position;
        }

        public void UpdateObject() => Drive(1f);

        /// <summary>Scrolls the road at a share of the driving speed.</summary>
        public void Drive(float throttle)
        {
            transform.position += Vector3.back * (_gameSettings.SpeedGround * throttle * Time.deltaTime);

            // Keep the overshoot, otherwise the road visibly stutters on every wrap.
            if (_startPosition.z - transform.position.z >= _gameSettings.OffsetGround)
            {
                transform.position += Vector3.forward * _gameSettings.OffsetGround;
            }
        }
    }
}
