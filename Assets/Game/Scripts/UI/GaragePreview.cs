using ArmorRush.Gameplay;
using ArmorRush.Meta;
using UnityEngine;

namespace ArmorRush.UI
{
    /// <summary>
    /// The painted car of the garage: it drives onto the pedestal, and hops when something is bolted onto it.
    /// The new parts themselves go straight to the car that waits on the road.
    /// </summary>
    public class GaragePreview : MonoBehaviour
    {
        private const float DriveTime = 0.85f;
        private const float HopTime = 0.45f;
        private const float HopHeight = 60f;
        private const float DriveDistance = 1100f;

        [SerializeField] private CarKit kit;
        [SerializeField] private RectTransform banner;

        private RectTransform _rect;
        private Vector2 _rest;
        private float _drive = 1f, _hop = 1f, _banner = 10f, _delay;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _rest = _rect.anchoredPosition;
        }

        /// <summary>The car rolls in, after the door has let the player see it.</summary>
        public void DriveIn(float delay)
        {
            _delay = delay;
            _drive = 0f;
            _hop = 1f;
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
            float left = 1f - _drive;
            _rect.anchoredPosition = _rest + new Vector2(-DriveDistance * left * left * left,
                Mathf.Sin(_hop * Mathf.PI) * HopHeight);
        }
    }
}
