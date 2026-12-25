using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// What is left of a shot zombie: a frozen copy of its body that flies back from the bullet, falls, slides away with
    /// the road and shrinks. No skeleton and no physics, so a crowd can die at once.
    /// </summary>
    public class Corpse : MonoBehaviour, IPooledObject
    {
        private const float LifeTime = 0.85f;
        private const float ShrinkFrom = 0.5f;
        private const float Gravity = 46f;
        private const float RestHeight = 0.45f;
        private const float Bounce = 0.32f;
        private const float BounceFrom = 6f;
        private const float Friction = 9f;

        [SerializeField] private MeshFilter body;

        private GameSettings _settings;
        private PooledItem _item;
        private Vector3 _velocity;
        private Vector3 _spinAxis;
        private float _spin;
        private float _age;
        private float _floor;
        private float _scale;

        [Inject]
        public void Construct(GameSettings settings)
        {
            _settings = settings;
        }

        public void OnSpawned() => _age = 0f;

        public void OnDespawned() { }

        /// <summary>Throws the body along a flat direction. The floor is the height of the feet.</summary>
        public void Launch(Mesh mesh, float scale, Vector3 direction, float floor)
        {
            body.sharedMesh = mesh;
            _scale = scale;
            _floor = floor + RestHeight * scale;
            transform.localScale = Vector3.one * scale;
            _velocity = direction * Random.Range(9f, 15f) + Vector3.up * Random.Range(9f, 14f);
            _velocity.x += Random.Range(-4f, 4f);
            _spinAxis = Vector3.Cross(Vector3.up, direction);
            _spin = Random.Range(380f, 640f);
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            _age += deltaTime;
            if (_age >= LifeTime)
            {
                if (_item == null) _item = GetComponent<PooledItem>();
                _item.Release();
                return;
            }

            var position = transform.position;
            _velocity.y -= Gravity * deltaTime;
            position += _velocity * deltaTime;
            if (position.y <= _floor && _velocity.y < 0f)
            {
                // One low bounce, then it rolls to a stop and leaves with the road.
                position.y = _floor;
                _velocity.y = _velocity.y < -BounceFrom ? -_velocity.y * Bounce : 0f;
                float stop = 1f - Mathf.Exp(-Friction * deltaTime);
                _velocity.x = Mathf.Lerp(_velocity.x, 0f, stop);
                _velocity.z = Mathf.Lerp(_velocity.z, -_settings.SpeedGround, stop);
                _spin = Mathf.Lerp(_spin, 0f, stop);
            }

            transform.position = position;
            if (_spin > 0f) transform.Rotate(_spinAxis, _spin * deltaTime, Space.World);
            float shrink = Mathf.InverseLerp(LifeTime, ShrinkFrom, _age);
            transform.localScale = Vector3.one * (_scale * shrink);
        }
    }
}
