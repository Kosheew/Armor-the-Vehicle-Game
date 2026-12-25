using ArmorRush.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace ArmorRush.UI
{
    /// <summary>
    /// The perk part of the HUD: the toast on a pick, the row of picked perks, the gates of the choice, the time left
    /// and the Reroll button. Moves on unscaled time and allocates nothing while it runs.
    /// </summary>
    public class PerkHud : MonoBehaviour
    {
        private const float ToastTime = 1.6f;
        private const float ToastPop = 0.2f;
        private const float TwoCardStep = 539f;
        private const float ThreeCardStep = 384f;
        private const float ThreeCardScale = 0.72f;

        // By the place on the road, as the frame shows them: blue on the left, purple on the right.
        private static readonly Color[] Tints =
        {
            new Color32(0x14, 0xAD, 0xF9, 0xFF), new Color32(0x9B, 0x4B, 0xFF, 0xFF), new Color32(0xFF, 0x9D, 0x1C, 0xFF)
        };

        [SerializeField] private TMP_Text toastText;
        [SerializeField] private Image[] slotFrames;
        [SerializeField] private Image[] slotIcons;
        [SerializeField] private TMP_Text[] slotStacks;
        [SerializeField] private Sprite emptySlot;
        [SerializeField] private Sprite takenSlot;
        [SerializeField] private GameObject windowRoot;
        [SerializeField] private ProgressBar window;
        [SerializeField] private Button rerollButton;
        [SerializeField, Tooltip("The gates, left to right")]
        private PerkGateCard[] cards;

        private readonly Vector3[] _corners = new Vector3[4];
        private readonly float[] _left = new float[PerkGateConstants.MaxGates];
        private readonly float[] _right = new float[PerkGateConstants.MaxGates];
        private PerkService _perks;
        private PerkGates _gates;
        private PerkConfig[] _slotPerks;
        private ITargetHandler _car;
        private Camera _camera;
        private float _toast = ToastTime;

        /// <summary>Where the tutorial finger points.</summary>
        public Transform FirstGate => cards[0].Panel;

        [Inject]
        public void Construct(PerkService perks, PerkGates gates, ITargetHandler car)
        {
            _car = car;
            _perks = perks;
            _gates = gates;
            _slotPerks = new PerkConfig[slotFrames.Length];

            perks.Picked += OnPicked;
            gates.Skipped += OnSkipped;
            rerollButton.onClick.AddListener(gates.TryReroll);

            toastText.gameObject.SetActive(false);
            windowRoot.SetActive(false);
            rerollButton.gameObject.SetActive(false);
            for (int i = 0; i < slotFrames.Length; i++)
            {
                slotFrames[i].sprite = emptySlot;
                slotIcons[i].enabled = false;
                slotStacks[i].text = "";
            }
        }

        private void OnDestroy()
        {
            if (_perks != null) _perks.Picked -= OnPicked;
            if (_gates != null) _gates.Skipped -= OnSkipped;
        }

        private void OnPicked(PerkConfig perk, int stacks)
        {
            Toast(stacks > 1 ? $"{perk.DisplayName} x{stacks}" : perk.DisplayName);
            ShowInRow(perk, stacks);
        }

        private void OnSkipped() => Toast("NO PERK");

        private void Toast(string text)
        {
            toastText.text = text;
            toastText.gameObject.SetActive(true);
            _toast = 0f;
        }

        // The same perk keeps its slot; a new one takes the first free slot, and there are as many as a run can give.
        private void ShowInRow(PerkConfig perk, int stacks)
        {
            int slot = -1;
            for (int i = 0; i < _slotPerks.Length; i++)
            {
                if (_slotPerks[i] == perk)
                {
                    slot = i;
                    break;
                }

                if (slot < 0 && _slotPerks[i] == null) slot = i;
            }

            if (slot < 0) return;

            _slotPerks[slot] = perk;
            slotFrames[slot].sprite = takenSlot;
            slotIcons[slot].enabled = perk.Icon != null;
            slotIcons[slot].sprite = perk.Icon;
            slotStacks[slot].text = stacks >= perk.MaxStacks ? "MAX" : stacks > 1 ? $"x{stacks}" : "";
        }

        private void ShowGates()
        {
            int count = _gates.Count;
            float step = count > 2 ? ThreeCardStep : TwoCardStep;
            for (int i = 0; i < cards.Length; i++)
            {
                bool on = i < count;
                if (cards[i].gameObject.activeSelf != on) cards[i].gameObject.SetActive(on);
                if (!on) continue;

                var gate = _gates.GateAt(i);
                cards[i].Place((i - (count - 1) * 0.5f) * step, count > 2 ? ThreeCardScale : 1f);
                cards[i].Show(gate.Perk, Tints[i], gate.Hits, gate.MaxHits);
            }

            StandGates(count);
        }

        // The road moves the real gates under the drawn ones: a shot toward a pane always meets its gate.
        private void StandGates(int count)
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;

            var car = _car.TargetPosition.position;
            var road = new Plane(Vector3.up, new Vector3(0f, PerkGateConstants.Height, 0f));
            for (int i = 0; i < count; i++)
            {
                cards[i].Panel.GetWorldCorners(_corners);
                for (int c = 0; c < _corners.Length; c++)
                {
                    var ray = _camera.ScreenPointToRay(_corners[c]);
                    // A corner above the horizon falls nowhere: the car's own place is skipped by the lane.
                    _corners[c] = road.Raycast(ray, out float distance) ? ray.GetPoint(distance) : car;
                }

                if (!GateLane.TryGet(car, _corners, _gates.GateAt(i).transform.position.z, out _left[i], out _right[i])) return;
            }

            // Neighbours meet halfway: a bullet can never be in two gates.
            for (int i = 1; i < count; i++)
            {
                if (_right[i - 1] > _left[i]) _right[i - 1] = _left[i] = (_right[i - 1] + _left[i]) * 0.5f;
            }

            for (int i = 0; i < count; i++) _gates.GateAt(i).Stand(_left[i], _right[i]);
        }

        private void Update()
        {
            bool open = _gates.Live && _gates.IsOpen;
            if (windowRoot.activeSelf != open) windowRoot.SetActive(open);

            if (open)
            {
                ShowGates();
                window.Show(_gates.Duration > 0f ? _gates.TimeLeft / _gates.Duration : 0f);
            }

            bool canReroll = _gates.CanReroll;
            if (rerollButton.gameObject.activeSelf != canReroll) rerollButton.gameObject.SetActive(canReroll);

            if (_toast >= ToastTime) return;

            _toast += Time.unscaledDeltaTime;
            float pop = Mathf.Clamp01(_toast / ToastPop);
            toastText.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.4f, 1f, pop);
            var color = toastText.color;
            color.a = Mathf.Clamp01((ToastTime - _toast) / 0.4f);
            toastText.color = color;
            if (_toast >= ToastTime) toastText.gameObject.SetActive(false);
        }
    }
}
