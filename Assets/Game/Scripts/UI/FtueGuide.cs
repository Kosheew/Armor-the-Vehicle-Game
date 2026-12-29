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
    /// bought. Runs on unscaled time.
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
        private const float AimDragDistance = 120f;
        private const float CaptionRise = 0.06f;

        [SerializeField] private HintFinger finger;
        [SerializeField] private TMP_Text caption;
        [SerializeField] private GarageScreen garage;
        [SerializeField] private PerkHud perks;
        [SerializeField, Tooltip("The dim, the words and the two circles of the aim hint")]
        private GameObject aimRoot;
        [SerializeField] private RectTransform aimFrom;
        [SerializeField] private RectTransform aimTo;

        private GameSession _session;
        private RunModifiers _run;
        private PerkGates _gates;
        private ProgressService _progress;
        private FtueService _ftue;
        private ITouchHandler _touch;
        private Car _car;
        private GarageDrive _drive;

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
            FtueService ftue, ITouchHandler touch, Car car,
            GarageDrive drive)
        {
            _session = session;
            _run = run;
            _gates = gates;
            _progress = progress;
            _ftue = ftue;
            _touch = touch;
            _car = car;
            _drive = drive;

            HideAll();
        }

        private void HideAll()
        {
            finger.Hide();
            caption.gameObject.SetActive(false);
            aimRoot.SetActive(false);
        }

        private void Update()
        {
            // Update can run before Construct injects the dependencies.
            if (_session == null) return;

            bool playing = _session.State == GameState.Playing && _car.TargetAlive;
            if (playing && !_wasPlaying) ResetRun();
            _wasPlaying = playing;

            var mode = Mode.None;
            if (garage.IsShown) mode = !_drive.IsBusy && WantsGarage() ? Mode.Garage : Mode.None;
            else if (playing && _run.Level == 1 && !_aimDone) mode = Mode.Aim;
            else if (playing && _run.Level == 2 && WantsGate()) mode = Mode.Gate;

            if (mode != _mode)
            {
                _mode = mode;
                HideAll();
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
            if (!_gates.Live || !_gates.IsOpen) return false;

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
                HideAll();
                return;
            }

            aimRoot.SetActive(true);
            finger.ShowDrag(aimFrom.position, aimTo.position);
            _ftue.Complete(FtueStep.HintAimShown, _run.Level);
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

        // The words stand in the perk window itself.
        private void UpdateGate() => finger.ShowTap(perks.FirstGate.position);

        private void UpdateGarage()
        {
            var buy = garage.BuyButtonOf(UpgradeType.Damage);
            if (buy == null) return;

            // The cards drive in from the side: the hand waits for its button.
            Vector2 point = buy.position;
            if (point.x < 0f || point.x > Screen.width)
            {
                HideAll();
                return;
            }

            finger.ShowTap(point);
            _ftue.Complete(FtueStep.GarageHintShown, _progress.Level);
            ShowCaption("Upgrade your car!", point.y);
        }

        private void ShowCaption(string text, float y)
        {
            if (!caption.gameObject.activeSelf) caption.gameObject.SetActive(true);
            if (caption.text != text) caption.text = text;
            caption.rectTransform.position = new Vector3(Screen.width * 0.5f, y + Screen.height * CaptionRise, 0f);
        }
    }
}
