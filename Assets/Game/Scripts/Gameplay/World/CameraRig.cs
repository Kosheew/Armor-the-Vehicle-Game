using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    public enum CameraShot
    {
        Menu,
        Chase,
        Garage,
        Look,
        BossEntry,
        BossFall
    }

    /// <summary>
    /// The one camera of the level. Every shot is an orbit around a point by the car of the player, and it goes with
    /// the car between the road and the garage; moving between shots swings along that orbit, so nothing in the game cuts.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraRig : MonoBehaviour
    {
        private const float SwayAngle = 4f;
        private const float SwaySpeed = 0.55f;
        private const float ShakeFade = 3.2f;
        private const float ShakeSpeed = 22f;

        private struct Orbit
        {
            public float Azimuth, Elevation, Distance, Fov;
            public Vector3 Look;

            public static Orbit Lerp(Orbit a, Orbit b, float t) => new Orbit
            {
                Azimuth = Mathf.Lerp(a.Azimuth, b.Azimuth, t),
                Elevation = Mathf.Lerp(a.Elevation, b.Elevation, t),
                Distance = Mathf.Lerp(a.Distance, b.Distance, t),
                Fov = Mathf.Lerp(a.Fov, b.Fov, t),
                Look = Vector3.Lerp(a.Look, b.Look, t)
            };
        }

        private Camera _camera;
        private Transform _car;
        private float _ground;
        private Orbit _from, _to, _current;
        private float _time, _duration, _shake, _sway;
        private bool _swaying;

        /// <summary>0..1 progress of the running move, 1 when the camera rests.</summary>
        public float Blend => _duration <= 0f ? 1f : Mathf.Clamp01(_time / _duration);

        public bool Arrived => Blend >= 1f;

        [Inject]
        public void Construct(Car car)
        {
            _car = car.transform;
            _ground = _car.position.y;
        }

        public void Cut(CameraShot shot)
        {
            _from = _to = _current = Describe(shot);
            _duration = 0f;
            _swaying = shot == CameraShot.Menu;
            Apply(0f);
        }

        public void MoveTo(CameraShot shot, float duration)
        {
            _from = _current;
            _to = Describe(shot);
            _time = 0f;
            _duration = duration;
            _swaying = shot == CameraShot.Menu;
        }

        public void Shake(float strength) => _shake = Mathf.Max(_shake, strength);

        public void Tick(float deltaTime)
        {
            _time += deltaTime;
            float t = Blend;
            // Smoother step: no jerk at either end.
            t = t * t * t * (t * (t * 6f - 15f) + 10f);
            _current = Orbit.Lerp(_from, _to, t);
            _sway = Mathf.MoveTowards(_sway, _swaying ? 1f : 0f, deltaTime * 2f);
            _shake = Mathf.MoveTowards(_shake, 0f, deltaTime * ShakeFade * Mathf.Max(0.2f, _shake));
            Apply(Time.unscaledTime);
        }

        private void Apply(float time)
        {
            if (_camera == null) _camera = GetComponent<Camera>();

            float azimuth = _current.Azimuth + Mathf.Sin(time * SwaySpeed) * SwayAngle * _sway;
            Vector3 back = Quaternion.Euler(0f, azimuth, 0f) *
                           (Quaternion.Euler(_current.Elevation, 0f, 0f) * Vector3.back);
            Vector3 car = _car.position;
            Vector3 look = new Vector3(car.x, _ground, car.z) + _current.Look;
            Vector3 position = look + back * _current.Distance;

            var rotation = Quaternion.LookRotation(look - position);
            // Smooth noise, not a new random point every frame: the same swing at 30 and at 60 frames.
            if (_shake > 0f) position += rotation * new Vector3(Noise(time, 0f), Noise(time, 7f), 0f) * _shake;

            transform.SetPositionAndRotation(position, rotation);
            _camera.fieldOfView = _current.Fov;
        }

        private static float Noise(float time, float row) => Mathf.PerlinNoise(time * ShakeSpeed, row) * 2.6f - 1.3f;

        private Orbit Describe(CameraShot shot)
        {
            switch (shot)
            {
                // Behind and above, the car in the lower third and the road open ahead.
                case CameraShot.Chase:
                    return new Orbit { Azimuth = 0f, Elevation = 38f, Distance = 21.4f, Fov = 60f, Look = new Vector3(0f, 3.8f, 3.4f) };
                // Through the open gate, under the car: it stands above the upgrade cards.
                case CameraShot.Garage:
                    return new Orbit { Azimuth = 112f, Elevation = 9f, Distance = 20f, Fov = 45f, Look = new Vector3(0f, -0.8f, 0f) };
                // The other side of the car, above the panel of the loadout screen.
                case CameraShot.Look:
                    return new Orbit { Azimuth = 72f, Elevation = 9f, Distance = 20f, Fov = 45f, Look = new Vector3(0f, -0.8f, 0f) };
                // Lower than the chase and down the road: the boss comes in against the horizon.
                case CameraShot.BossEntry:
                    return new Orbit { Azimuth = 0f, Elevation = 30f, Distance = 24f, Fov = 56f, Look = new Vector3(0f, 3.8f, 4f) };
                // The place where a boss stands and falls.
                case CameraShot.BossFall:
                    return new Orbit { Azimuth = 0f, Elevation = 30f, Distance = 30f, Fov = 44f, Look = new Vector3(0f, 1.5f, 7f) };
                // The nose of the car with the garage behind it, between the logo and the menu cards.
                default:
                    return new Orbit { Azimuth = 128f, Elevation = 13f, Distance = 30f, Fov = 40f, Look = new Vector3(0f, 0.9f, 0f) };
            }
        }
    }
}
