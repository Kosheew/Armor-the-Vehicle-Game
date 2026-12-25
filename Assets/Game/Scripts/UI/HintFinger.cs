using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>
    /// The tutorial hand (the code-driven fallback of the hint-finger skill: there is no Spine runtime in the
    /// project). The pivot of <see cref="hand"/> sits on the fingertip, so the tip is exactly on the point that
    /// is shown. Positions are screen pixels (the overlay canvas has one world unit per pixel).
    /// Either taps one point in a loop or drags from one point to another in a loop. Runs on unscaled time and
    /// allocates nothing.
    /// </summary>
    public class HintFinger : MonoBehaviour
    {
        private enum Motion
        {
            None,
            Tap,
            Drag
        }

        private const float EnterTime = 0.25f;
        private const float PressTime = 0.3f;
        private const float ReleaseTime = 0.27f;
        private const float RingTime = 0.6f;
        private const float DragTime = 0.9f;
        private const float TapPause = 0.5f;
        private const float DragPause = 0.6f;
        private const float PressedScale = 0.88f;
        private const float EnterOffset = 40f;

        [SerializeField] private RectTransform hand;
        [SerializeField] private CanvasGroup handGroup;
        [SerializeField] private RectTransform ring;
        [SerializeField] private Image ringImage;

        private Motion _motion;
        private Vector2 _from;
        private Vector2 _to;
        private float _time;

        public bool IsShown => _motion != Motion.None;

        /// <summary>Taps the point in a loop. Calling it again only moves the point.</summary>
        public void ShowTap(Vector2 screen)
        {
            Begin(Motion.Tap);
            _from = screen;
        }

        /// <summary>Drags from one point to another in a loop. Calling it again only moves the points.</summary>
        public void ShowDrag(Vector2 from, Vector2 to)
        {
            Begin(Motion.Drag);
            _from = from;
            _to = to;
        }

        public void Hide()
        {
            _motion = Motion.None;
            gameObject.SetActive(false);
        }

        private void Begin(Motion motion)
        {
            if (_motion == motion) return;

            _motion = motion;
            _time = 0f;
            gameObject.SetActive(true);
            Apply(_from, 0f, 0f);
        }

        private void Update()
        {
            if (_motion == Motion.None) return;

            _time += Time.unscaledDeltaTime;
            if (_motion == Motion.Tap) UpdateTap();
            else UpdateDrag();
        }

        private void UpdateTap()
        {
            const float period = PressTime + ReleaseTime + RingTime + TapPause;
            float phase = _time % period;
            float press = Pressure(phase);
            Apply(_from, press, phase - PressTime);
        }

        private void UpdateDrag()
        {
            const float moveEnd = PressTime + DragTime;
            const float period = moveEnd + ReleaseTime + DragPause;
            float phase = _time % period;

            Vector2 position = _from;
            float press;
            float ringPhase;
            if (phase < PressTime)
            {
                press = phase / PressTime;
                ringPhase = phase - PressTime;
            }
            else if (phase < moveEnd)
            {
                press = 1f;
                float t = (phase - PressTime) / DragTime;
                position = Vector2.Lerp(_from, _to, 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI));
                ringPhase = phase - PressTime;
            }
            else
            {
                position = _to;
                press = Mathf.Clamp01(1f - (phase - moveEnd) / ReleaseTime);
                ringPhase = -1f;
            }

            Apply(position, press, ringPhase);
        }

        // 0 at rest, 1 fully pressed: pressing takes PressTime, releasing ReleaseTime.
        private static float Pressure(float phase)
        {
            if (phase < PressTime) return phase / PressTime;
            return Mathf.Clamp01(1f - (phase - PressTime) / ReleaseTime);
        }

        // The ring pulses from the press moment: ringPhase is the time since it, negative before it.
        private void Apply(Vector2 position, float press, float ringPhase)
        {
            float enter = Mathf.Clamp01(_time / EnterTime);
            float ease = 1f - (1f - enter) * (1f - enter) * (1f - enter);

            transform.position = new Vector3(position.x, position.y, 0f);
            hand.anchoredPosition = new Vector2(EnterOffset, -EnterOffset) * (1f - ease);
            hand.localScale = Vector3.one * Mathf.Lerp(1f, PressedScale, press);
            handGroup.alpha = ease;

            float ringT = ringPhase / RingTime;
            bool ringOn = ringPhase >= 0f && ringT < 1f;
            ringImage.enabled = ringOn;
            if (!ringOn) return;

            ring.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.25f, ringT);
            var color = ringImage.color;
            color.a = Mathf.Min(1f, ringPhase / 0.1f) * 0.95f * (1f - ringT);
            ringImage.color = color;
        }
    }
}
