using System.Collections;
using ArmorRush.Meta;
using ArmorRush.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace ArmorRush.UI
{
    /// <summary>The lucky wheel. The service has already chosen and paid the prize, the disc only turns to it.</summary>
    public class WheelScreen : MetaView
    {
        private const float SpinTime = 4f;
        private const float StopHold = 0.45f;
        private const int Turns = 5;

        [SerializeField] private WheelDial dial;
        [SerializeField] private RectTransform pointer;
        [SerializeField] private Button spinButton;
        [SerializeField] private Button againButton;
        [SerializeField] private TMP_Text ruleText;
        [SerializeField] private TMP_Text leftText;
        [SerializeField] private TMP_Text nextText;

        private LuckyWheelService _wheel;
        private ISoundService _sound;
        private IVibrationService _vibration;
        private float _angle;
        private bool _spinning;

        [Inject]
        public void Construct(LuckyWheelService wheel, ISoundService sound, IVibrationService vibration)
        {
            _wheel = wheel;
            _sound = sound;
            _vibration = vibration;
        }

        public override bool HoldsBack => _spinning;

        protected override void OnBind()
        {
            dial.Fill(_wheel.Config.segments);
            dial.Turn(0f);
            ruleText.text = $"1 free spin every {_wheel.Config.freeEveryHours:0} hours";
            spinButton.onClick.AddListener(() => Spin(_wheel.SpinFree()));
            againButton.onClick.AddListener(SpinAgain);
        }

        protected override void OnRefresh()
        {
            spinButton.interactable = _wheel.IsFreeReady;
            againButton.interactable = _wheel.AdSpinsLeft > 0;
            leftText.text = $"{_wheel.AdSpinsLeft} left today";
            Tick();
        }

        public override void Tick()
        {
            if (_spinning) return;

            bool ready = _wheel.IsFreeReady;
            nextText.text = ready ? "The free spin is ready!" : $"Next free spin in {UIText.Clock(_wheel.SecondsToFree)}";
            spinButton.interactable = ready;
        }

        private void SpinAgain()
        {
            Hub.ShowAd("wheel_extra", () =>
            {
                Hub.CloseSequence();
                Spin(_wheel.SpinForAd());
            });
        }

        private void Spin(int segment)
        {
            if (segment < 0 || _spinning) return;

            Tick(); // the free spin is spent already, so the caption goes back to the timer
            _spinning = true;
            spinButton.interactable = againButton.interactable = false;
            StartCoroutine(SpinRoutine(segment));
        }

        private IEnumerator SpinRoutine(int segment)
        {
            _sound.Play(SoundId.Whoosh);
            float from = Mathf.Repeat(_angle, 360f);
            float to = dial.AngleOf(segment) - 360f * Turns;
            int passed = 0;
            for (float t = 0f; t < SpinTime; t += Time.unscaledDeltaTime)
            {
                float left = 1f - t / SpinTime;
                _angle = Mathf.Lerp(to, from, left * left * left);
                dial.Turn(_angle);
                pointer.localEulerAngles =
                    new Vector3(0f, 0f, Mathf.MoveTowards(pointer.localEulerAngles.z, 0f, 90f * Time.unscaledDeltaTime));
                // The pointer clicks when a new segment comes under it.
                int now = Mathf.FloorToInt((from - _angle) / dial.SegmentAngle + 0.5f);
                if (now != passed)
                {
                    passed = now;
                    pointer.localEulerAngles = new Vector3(0f, 0f, 14f);
                    _sound.Play(SoundId.Click);
                    _vibration.Play(VibrationId.Selection);
                }
                yield return null;
            }

            _angle = to;
            dial.Turn(to);
            pointer.localEulerAngles = Vector3.zero;
            yield return new WaitForSecondsRealtime(StopHold);

            _spinning = false;
            Hub.PlayWheel(segment, SpinAgain);
        }

        private void OnDisable() => _spinning = false;
    }
}
