using ArmorRush.Gameplay;
using ArmorRush.Meta;
using UnityEngine;

namespace ArmorRush.UI
{
    /// <summary>
    /// The live car of the garage: a second car on its own stage, filmed into the screen. It drives onto the
    /// pedestal, and hops when something is bolted onto it.
    /// </summary>
    public class GaragePreview : MonoBehaviour
    {
        private const float Swing = 26f;
        private const float SwingSpeed = 0.55f;
        private const float DriveTime = 0.85f;
        private const float DriveDistance = 10f;
        private const float HopTime = 0.45f;

        [SerializeField] private GameObject stage;
        [SerializeField] private Transform turntable;
        [SerializeField] private CarKit kit;
        [SerializeField] private RectTransform banner;

        private Vector3 _rest;
        private bool _rested;
        private float _drive = 1f, _hop = 1f, _banner = 10f, _delay;

        public void Refresh() => kit.Apply();

        /// <summary>The car rolls in, after the door has let the player see it.</summary>
        public void DriveIn(float delay)
        {
            _delay = delay;
            _drive = 0f;
            _banner = 10f;
            banner.gameObject.SetActive(false);
            Pose();
        }

        /// <summary>Mounts what the new levels bring. True when the car got a new part or paint.</summary>
        public bool Upgrade(ProgressService progress)
        {
            _hop = 0f;
            bool changed = kit.Apply(progress.GetUpgradeLevel, true);
            if (changed)
            {
                _banner = 0f;
                banner.gameObject.SetActive(true);
            }

            return changed;
        }

        private void OnEnable()
        {
            stage.SetActive(true);
        }

        private void OnDisable()
        {
            if (stage != null) stage.SetActive(false);
        }

        private void Update()
        {
            float delta = Time.unscaledDeltaTime;
            if (_delay > 0f) _delay -= delta;
            else _drive = Mathf.Min(1f, _drive + delta / DriveTime);

            _hop = Mathf.Min(1f, _hop + delta / HopTime);
            Pose();

            if (!banner.gameObject.activeSelf) return;

            _banner += delta;
            float x = Mathf.Clamp01(_banner / 0.35f) - 1f;
            float pop = 1f + 2.7f * x * x * x + 1.7f * x * x;
            banner.localScale = Vector3.one * pop;
            if (_banner > 1.5f) banner.gameObject.SetActive(false);
        }

        private void Pose()
        {
            if (!_rested)
            {
                _rest = turntable.localPosition;
                _rested = true;
            }

            float left = 1f - _drive;
            float height = Mathf.Sin(_hop * Mathf.PI) * 0.45f;
            // Rolls in along its own length and dips its nose as it brakes.
            float pitch = Mathf.Sin(Mathf.Clamp01((_drive - 0.55f) / 0.45f) * Mathf.PI) * 4f;
            float yaw = Mathf.Sin(Time.unscaledTime * SwingSpeed) * Swing * _drive;

            turntable.localPosition = _rest + new Vector3(0f, height, -DriveDistance * left * left * left);
            turntable.localRotation = Quaternion.Euler(pitch, yaw, 0f);
        }
    }
}
