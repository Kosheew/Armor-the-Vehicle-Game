using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    public enum CameraShot
    {
        Menu,
        Chase,
        Garage,
        Arrival,
        Look,
        BossEntry,
        BossFall
    }

    /// <summary>
    /// The one camera of the level. Every shot is an orbit around a point next to the car; moving between
    /// shots swings along that orbit, so the menu turns into the fight without a cut.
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
            Vector3 look = _car.position + _current.Look;
            Vector3 position = look + back * _current.Distance;

            var rotation = Quaternion.LookRotation(look - position);
            // Smooth noise, not a new random point every frame: the same swing at 30 and at 60 frames.
            if (_shake > 0f) position += rotation * new Vector3(Noise(time, 0f), Noise(time, 7f), 0f) * _shake;

            transform.SetPositionAndRotation(position, rotation);
            _camera.fieldOfView = _current.Fov;
        }

        private static float Noise(float time, float row) => Mathf.PerlinNoise(time * ShakeSpeed, row) * 2.6f - 1.3f;

        private static Orbit Describe(CameraShot shot)
        {
            switch (shot)
            {
                // Behind and above, the car in the lower third and the road open ahead.
                case CameraShot.Chase:
                    return new Orbit { Azimuth = 0f, Elevation = 38f, Distance = 21.4f, Fov = 60f, Look = new Vector3(0f, 3.8f, 3.4f) };
                case CameraShot.Garage:
                    return new Orbit { Azimuth = 68f, Elevation = 12f, Distance = 21f, Fov = 40f, Look = new Vector3(0f, 1.2f, 0f) };
                // Looks under the car, so the car stands above the panel of the loadout screen.
                case CameraShot.Look:
                    return new Orbit { Azimuth = 128f, Elevation = 14f, Distance = 27f, Fov = 40f, Look = new Vector3(0f, -2.4f, 0f) };
                case CameraShot.Arrival:
                    return new Orbit { Azimuth = 14f, Elevation = 27f, Distance = 44f, Fov = 40f, Look = new Vector3(0f, 1.2f, 3f) };
                // Lower than the chase and down the road: the boss comes in against the horizon.
                case CameraShot.BossEntry:
                    return new Orbit { Azimuth = 0f, Elevation = 25f, Distance = 25f, Fov = 52f, Look = new Vector3(0f, 3.8f, 8f) };
                // The place where a boss stands and falls.
                case CameraShot.BossFall:
                    return new Orbit { Azimuth = 12f, Elevation = 27f, Distance = 23f, Fov = 50f, Look = new Vector3(0f, 2.5f, 12f) };
                // A three quarter hero view between the logo and the menu cards.
                default:
                    return new Orbit { Azimuth = 44f, Elevation = 21f, Distance = 29f, Fov = 40f, Look = new Vector3(0f, 0.9f, 0f) };
            }
        }
    }
}
