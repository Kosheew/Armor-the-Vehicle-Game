using ArmorRush.Core;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    public class CameraMove : MonoBehaviour, IUpdatable
    {
        [SerializeField] private Transform target;
        [SerializeField] private Transform endPoint;

        private GameSettings _gameSettings;
        private bool _finished;

        [Inject]
        public void Construct(GameSettings gameSettings)
        {
            _gameSettings = gameSettings;
        }

        public void UpdateObject()
        {
            if (_finished) return;

            transform.position = Vector3.MoveTowards(transform.position, endPoint.position, _gameSettings.SpeedCamera * Time.deltaTime);

            Quaternion look = Quaternion.LookRotation(target.position - transform.position) *
                              Quaternion.Euler(-_gameSettings.CameraOffsetAngleX, 0f, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, Time.deltaTime * _gameSettings.SpeedCamera);

            _finished = transform.position == endPoint.position && Quaternion.Angle(transform.rotation, look) < 0.1f;
        }
    }
}
