using System.Collections.Generic;
using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// The target drawn where a boss is hurt twice as much. It follows a bone; the collider is a tall column a little
    /// in front of the body, because bullets fly flat and never at the height of a giant's shoulder.
    /// </summary>
    public class WeakSpot : MonoBehaviour
    {
        private const float Front = 0.9f;
        private const float PulseSpeed = 5f;
        private const float HitSwell = 0.45f;
        private const float AlertSpin = 140f;

        // The body must not hide the target from the camera.
        private const float Closer = 1.4f;

        [SerializeField] private Enemy owner;
        [SerializeField] private Transform model;
        [SerializeField] private Transform target;
        [SerializeField, Tooltip("Width of the target on a boss of size 1")]
        private float size = 1.1f;

        private readonly Dictionary<string, Transform> _bones = new Dictionary<string, Transform>();
        private Transform _bone;
        private Vector3 _offset;
        private float _scale;
        private float _hit;
        private float _spin;
        private Transform _camera;

        public Enemy Owner => owner;

        /// <summary>True during a wind-up: the target grows and spins, a hint that shooting it stops the attack.</summary>
        public bool Alert { get; set; }

        /// <summary>Moves the target to this place with a short swell, so the jump is noticed.</summary>
        public void Show(WeakPoint point, float bossSize)
        {
            if (!_bones.TryGetValue(point.Bone, out _bone))
                _bones[point.Bone] = _bone = Find(model, "mixamorig:" + point.Bone);
            _offset = point.Offset;
            _scale = bossSize;
            _hit = 1f;
            _spin = 0f;
            if (_camera == null) _camera = Camera.main.transform;
            Alert = false;
            gameObject.SetActive(_bone != null);
            if (_bone != null) Follow();
        }

        public void Hide() => gameObject.SetActive(false);

        public void Punch() => _hit = 1f;

        private void LateUpdate()
        {
            _hit = Mathf.MoveTowards(_hit, 0f, Time.deltaTime * 6f);
            _spin = Alert ? _spin + AlertSpin * Time.deltaTime : 0f;
            Follow();
        }

        private void Follow()
        {
            Vector3 spot = _bone.position + model.rotation * (_offset * _scale);
            transform.position = new Vector3(spot.x, owner.transform.position.y, spot.z - Front * _scale);
            target.SetPositionAndRotation(Vector3.MoveTowards(spot, _camera.position, Closer * _scale),
                _camera.rotation * Quaternion.Euler(0f, 0f, _spin));
            float pulse = 1f + 0.06f * Mathf.Sin(Time.time * PulseSpeed * (Alert ? 3f : 1f)) + (Alert ? 0.3f : 0f);
            target.localScale = Vector3.one * (size * _scale * (pulse + HitSwell * _hit));
        }

        private static Transform Find(Transform root, string bone)
        {
            if (root.name == bone) return root;

            foreach (Transform child in root)
            {
                var found = Find(child, bone);
                if (found != null) return found;
            }

            return null;
        }
    }
}
