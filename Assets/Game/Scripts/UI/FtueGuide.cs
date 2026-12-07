using ArmorRush.Gameplay;
using ArmorRush.Meta;
using ArmorRush.Services;
using TMPro;
using UnityEngine;
using Zenject;

namespace ArmorRush.UI
{
    /// <summary>
    /// Decides where the tutorial hand stands (soft launch 1 spec, section 4): level 1 shows how to aim, level 2
    /// points at the left gate of the first choice, the garage points at the Damage upgrade until the first one is
    /// bought. Runs on unscaled time; walks the active enemies only while the aim hint is shown.
    /// </summary>
    public class FtueGuide : MonoBehaviour
    {
        private enum Mode
        {
            None,
            Aim,
            Gate,
            Garage
        }

        // No touch for this long brings the aim hand back.
        private const float AimIdleSeconds = 4f;
        private const float AimGiveUpSeconds = 25f;
        private const float AimCaptionDelay = 0.8f;
        private const float AimDragDistance = 120f;
        private const float CaptionRise = 0.1f;

        [SerializeField] private HintFinger finger;
        [SerializeField] private TMP_Text caption;
        [SerializeField] private GarageScreen garage;

        private GameSession _session;
        private RunModifiers _run;
        private PerkGates _gates;
        private ProgressService _progress;
        private FtueService _ftue;
        private ITouchHandler _touch;
        private IPoolService _pools;
        private Car _car;
        private Camera _camera;

        private Mode _mode;
        private float _aimTime;
        private float _aimIdle = AimIdleSeconds;
        private bool _aimDone;
        private bool _touching;
        private Vector2 _touchStart;
        private int _gateDismissedMoment = -1;
        private bool _wasPlaying;

        [Inject]
        public void Construct(GameSession session, RunModifiers run, PerkGates gates, ProgressService progress,
            FtueService ftue, ITouchHandler touch, IPoolService pools, Car car)
        {
            _session = session;
            _run = run;
            _gates = gates;
            _progress = progress;
            _ftue = ftue;
            _touch = touch;
            _pools = pools;
            _car = car;

            finger.Hide();
            caption.gameObject.SetActive(false);
        }

        private void Update()
        {
            // Update can run before Construct injects the dependencies.
            if (_session == null) return;

            if (_camera == null) _camera = Camera.main;

            bool playing = _session.State == GameState.Playing && _car.TargetAlive;
            if (playing && !_wasPlaying) ResetRun();
            _wasPlaying = playing;

            var mode = Mode.None;
            if (garage.IsShown) mode = WantsGarage() ? Mode.Garage : Mode.None;
            else if (playing && _run.Level == 1 && !_aimDone) mode = Mode.Aim;
            else if (playing && _run.Level == 2 && WantsGate()) mode = Mode.Gate;

            if (mode != _mode)
            {
                _mode = mode;
                finger.Hide();
                caption.gameObject.SetActive(false);
            }

            switch (mode)
            {
                case Mode.Aim: UpdateAim(); break;
                case Mode.Gate: UpdateGate(); break;
                case Mode.Garage: UpdateGarage(); break;
            }
        }

        private void ResetRun()
        {
            _aimTime = 0f;
            _aimIdle = AimIdleSeconds;
            _aimDone = false;
            _touching = false;
        }

        // The first upgrade is offered once the player has won level 1 and can pay for it.
        private bool WantsGarage()
        {
            return !_ftue.IsDone(FtueStep.FirstUpgrade) && _progress.Level >= 2 && !_progress.IsMaxed(UpgradeType.Damage) &&
                   _progress.Coins >= _progress.GetUpgradeCost(UpgradeType.Damage);
        }

        private bool WantsGate()
        {
            if (!_gates.Live || _gates.LeftGate == null) return false;

            // The first hit or pick ends the hint of this choice.
            if (_gates.AnyGateHit) _gateDismissedMoment = _gates.Moment;
            return _gateDismissedMoment != _gates.Moment;
        }

        private void UpdateAim()
        {
            float delta = Time.unscaledDeltaTime;
            _aimTime += delta;
            if (_aimTime > AimGiveUpSeconds)
            {
                _aimDone = true;
                return;
            }

            TrackTouch();
            if (_aimDone) return;

            _aimIdle = _touching ? 0f : _aimIdle + delta;
            if (_aimIdle < AimIdleSeconds)
            {
                finger.Hide();
                caption.gameObject.SetActive(false);
                return;
            }

            var from = new Vector2(Screen.width * 0.5f, Screen.height * 0.3f);
            finger.ShowDrag(from, AimTarget());
            _ftue.Complete(FtueStep.HintAimShown, _run.Level);

            bool captionOn = _aimTime >= AimCaptionDelay;
            if (caption.gameObject.activeSelf != captionOn) caption.gameObject.SetActive(captionOn);
            caption.text = "Drag your finger. The car shoots by itself";
            caption.rectTransform.position = new Vector3(Screen.width * 0.5f, Screen.height * 0.42f, 0f);
        }

        // A drag of some length counts as aiming; a plain tap does not.
        private void TrackTouch()
        {
            bool active = _touch.IsTouchActive();
            if (active)
            {
                Vector2 position = _touch.GetTouchPosition();
                if (!_touching) _touchStart = position;
                else if ((position - _touchStart).sqrMagnitude >= AimDragDistance * AimDragDistance) _aimDone = true;
            }

            _touching = active;
        }

        // Toward the closest zombie ahead of the car; the middle of the road while none is there.
        private Vector2 AimTarget()
        {
            var result = new Vector2(Screen.width * 0.5f, Screen.height * 0.6f);
            if (_camera == null) return result;

            var enemies = _pools.GetActive(PoolKeys.Enemy);
            float carZ = _car.TargetPosition.position.z;
            float best = float.MaxValue;
            for (int i = 0; i < enemies.Count; i++)
            {
                Vector3 position = enemies[i].transform.position;
                if (position.z <= carZ || position.z >= best) continue;

                Vector3 screen = _camera.WorldToScreenPoint(position);
                if (screen.z <= 0f) continue;

                best = position.z;
                result = new Vector2(screen.x, screen.y);
            }

            return result;
        }

        private void UpdateGate()
        {
            var gate = _gates.LeftGate;
            if (_camera == null || gate == null) return;

            Vector3 screen = _camera.WorldToScreenPoint(gate.transform.position);
            if (screen.z <= 0f)
            {
                finger.Hide();
                return;
            }

            var point = new Vector2(screen.x, screen.y);
            finger.ShowTap(point);
            ShowCaption("Shoot a gate to pick a perk!", point);
        }

        private void UpdateGarage()
        {
            var buy = garage.BuyButtonOf(UpgradeType.Damage);
            if (buy == null) return;

            Vector2 point = buy.position;
            finger.ShowTap(point);
            _ftue.Complete(FtueStep.GarageHintShown, _progress.Level);
            ShowCaption("Upgrade your car!", point);
        }

        private void ShowCaption(string text, Vector2 point)
        {
            if (!caption.gameObject.activeSelf) caption.gameObject.SetActive(true);
            if (caption.text != text) caption.text = text;
            caption.rectTransform.position = new Vector3(point.x, point.y + Screen.height * CaptionRise * 2f, 0f);
        }
    }
}
