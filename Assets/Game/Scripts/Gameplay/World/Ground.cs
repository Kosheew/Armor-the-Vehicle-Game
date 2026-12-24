using System;
using ArmorRush.Core;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    public class Ground : MonoBehaviour, IUpdatable
    {
        private GameSettings _gameSettings;
        private Vector3 _startPosition;
        private int _movedAt = -10;
        private float _step;

        /// <summary>The road jumped back by <see cref="GameSettings.OffsetGround"/>: what is ahead must be laid out again.</summary>
        public event Action Wrapped;

        /// <summary>Metres of road that went by in this frame; what stands on the road moves by it.</summary>
        public float Step => IsMoving ? _step : 0f;

        /// <summary>The car is driving: the road moved in this frame or the last one.</summary>
        public bool IsMoving => Time.frameCount - _movedAt <= 1;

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
            _movedAt = Time.frameCount;
            _step = _gameSettings.SpeedGround * throttle * Time.deltaTime;
            transform.position += Vector3.back * _step;

            // Keep the overshoot, otherwise the road visibly stutters on every wrap.
            if (_startPosition.z - transform.position.z >= _gameSettings.OffsetGround)
            {
                transform.position += Vector3.forward * _gameSettings.OffsetGround;
                Wrapped?.Invoke();
            }
        }
    }
}
