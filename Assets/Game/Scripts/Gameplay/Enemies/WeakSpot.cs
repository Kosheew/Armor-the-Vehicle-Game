using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// The glowing place where a boss is hurt twice as much. It follows a bone; the collider is a tall column a little
    /// in front of the body, because bullets fly flat and never at the height of a giant's shoulder.
    /// </summary>
    public class WeakSpot : MonoBehaviour
    {
        private const float Front = 0.9f;
        private const float PulseSpeed = 5f;
        private const float HitSwell = 0.7f;

        [SerializeField] private Enemy owner;
        [SerializeField] private Transform model;
        [SerializeField] private Transform glow;
        [SerializeField, Tooltip("Width of the glowing ball on a boss of size 1")]
        private float size = 0.62f;

        private Transform _bone;
        private Vector3 _offset;
        private float _scale;
        private float _hit;

        public Enemy Owner => owner;

        /// <summary>True during a wind-up: the spot glows bigger, a hint that shooting it stops the attack.</summary>
        public bool Alert { get; set; }

        public void Show(string bone, Vector3 offset, float bossSize)
        {
            _bone = Find(model, "mixamorig:" + bone);
            _offset = offset;
            _scale = bossSize;
            _hit = 0f;
            Alert = false;
            gameObject.SetActive(_bone != null);
            if (_bone != null) Follow();
        }

        public void Hide() => gameObject.SetActive(false);

        public void Punch() => _hit = 1f;

        private void LateUpdate()
        {
            _hit = Mathf.MoveTowards(_hit, 0f, Time.deltaTime * 6f);
            Follow();
        }

        private void Follow()
        {
            Vector3 spot = _bone.position + model.rotation * (_offset * _scale);
            transform.position = new Vector3(spot.x, owner.transform.position.y, spot.z - Front * _scale);
            glow.position = spot;
            float pulse = 1f + 0.12f * Mathf.Sin(Time.time * PulseSpeed * (Alert ? 3f : 1f)) + (Alert ? 0.35f : 0f);
            glow.localScale = Vector3.one * (size * _scale * (pulse + HitSwell * _hit));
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
