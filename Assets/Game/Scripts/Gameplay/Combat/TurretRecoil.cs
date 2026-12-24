using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>Kicks the visible gun back along its barrel on every shot; the muzzle and the aim do not move.</summary>
    public class TurretRecoil : MonoBehaviour
    {
        private const float KickSharpness = 60f;
        private const float ReturnSharpness = 13f;

        [SerializeField] private float distance = 0.55f;

        private Vector3 _rest;
        private Vector3 _back;
        private float _target;
        private float _offset;

        private void Awake() => _rest = transform.localPosition;

        /// <summary>Strength 1 is one machine gun shot; the direction is where the barrel points, in world space.</summary>
        public void Kick(Vector3 worldForward, float strength = 1f)
        {
            _back = transform.parent.InverseTransformVector(-worldForward * distance);
            _target = Mathf.Max(_target, strength);
        }

        private void LateUpdate()
        {
            if (_target <= 0f && _offset <= 0f) return;

            _offset = Mathf.Lerp(_offset, _target, Time.deltaTime * KickSharpness);
            _target = Mathf.Lerp(_target, 0f, Time.deltaTime * ReturnSharpness);
            if (_target < 0.01f && _offset < 0.01f) _target = _offset = 0f;
            transform.localPosition = _rest + _back * _offset;
        }
    }
}
