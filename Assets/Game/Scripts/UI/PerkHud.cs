using ArmorRush.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace ArmorRush.UI
{
    /// <summary>
    /// The perk part of the HUD: the toast on a pick, the row of picked perks, the time left to choose and the
    /// Reroll button. Moves on unscaled time and allocates nothing while it runs.
    /// A perk without an icon shows its name; the art goes into <see cref="PerkConfig.Icon"/>.
    /// </summary>
    public class PerkHud : MonoBehaviour
    {
        private const float ToastTime = 1.6f;
        private const float ToastPop = 0.2f;
        private const float TwoCardStep = 519f;
        private const float ThreeCardStep = 384f;

        private static readonly Color Common = new Color(0.36f, 0.47f, 0.78f, 1f);
        private static readonly Color Uncommon = new Color(0.25f, 0.72f, 0.38f, 1f);
        private static readonly Color Rare = new Color(0.69f, 0.36f, 1f, 1f);

        [SerializeField] private TMP_Text toastText;
        [SerializeField] private GameObject[] slotRoots;
        [SerializeField] private Image[] slotFrames;
        [SerializeField] private Image[] slotIcons;
        [SerializeField] private TMP_Text[] slotNames;
        [SerializeField] private TMP_Text[] slotStacks;
        [SerializeField] private GameObject windowRoot;
        [SerializeField] private Image windowFill;
        [SerializeField] private Button rerollButton;
        [SerializeField, Tooltip("The time plaque and the safe zone bar make room for the choice")]
        private GameObject clockRoot;
        [SerializeField, Tooltip("What each gate gives, left to right")]
        private RectTransform[] cards;
        [SerializeField] private Image[] cardFrames;
        [SerializeField] private Image[] cardIcons;
        [SerializeField] private TMP_Text[] cardNames;
        [SerializeField] private TMP_Text[] cardEffects;

        private PerkService _perks;
        private PerkGates _gates;
        private PerkConfig[] _slotPerks;
        private PerkConfig[] _cardPerks;
        private float _toast = ToastTime;

        [Inject]
        public void Construct(PerkService perks, PerkGates gates)
        {
            _perks = perks;
            _gates = gates;
            _slotPerks = new PerkConfig[slotRoots.Length];
            _cardPerks = new PerkConfig[cards.Length];

            perks.Picked += OnPicked;
            gates.Skipped += OnSkipped;
            rerollButton.onClick.AddListener(gates.TryReroll);

            toastText.gameObject.SetActive(false);
            windowRoot.SetActive(false);
            rerollButton.gameObject.SetActive(false);
            foreach (var root in slotRoots) root.SetActive(false);
            foreach (var card in cards) card.gameObject.SetActive(false);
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
            slotRoots[slot].SetActive(true);
            slotFrames[slot].color = TintOf(perk);

            bool hasIcon = perk.Icon != null;
            slotIcons[slot].enabled = hasIcon;
            slotIcons[slot].sprite = perk.Icon;
            slotNames[slot].text = hasIcon ? "" : perk.DisplayName;
            slotStacks[slot].text = stacks >= perk.MaxStacks ? "MAX" : stacks > 1 ? $"x{stacks}" : "";
        }

        // The gates stand far away, so the choice is spelled out here. A reroll changes the offer while it is open.
        private void ShowOffer()
        {
            var offer = _perks.CurrentOffer;
            float step = offer.Count > 2 ? ThreeCardStep : TwoCardStep;
            for (int i = 0; i < cards.Length; i++)
            {
                var perk = i < offer.Count ? offer[i] : null;
                // Set every time: the same perk can come back in an offer of another size.
                cards[i].anchoredPosition = new Vector2((i - (offer.Count - 1) * 0.5f) * step, cards[i].anchoredPosition.y);
                if (_cardPerks[i] == perk) continue;

                _cardPerks[i] = perk;
                cards[i].gameObject.SetActive(perk != null);
                if (perk == null) continue;

                cardFrames[i].color = TintOf(perk);
                cardIcons[i].enabled = perk.Icon != null;
                cardIcons[i].sprite = perk.Icon;
                cardNames[i].text = perk.DisplayName;
                cardEffects[i].text = PerkText.Effect(perk.Stat, perk.ValuePerStack);
            }
        }

        private static Color TintOf(PerkConfig perk)
        {
            switch (perk.Rarity)
            {
                case PerkRarity.Rare: return Rare;
                case PerkRarity.Uncommon: return Uncommon;
                default: return Common;
            }
        }

        private void Update()
        {
            bool open = _gates.Live && _gates.IsOpen;
            if (windowRoot.activeSelf != open)
            {
                windowRoot.SetActive(open);
                clockRoot.SetActive(!open);
            }

            if (open)
            {
                ShowOffer();
                windowFill.fillAmount = _gates.Duration > 0f ? Mathf.Clamp01(_gates.TimeLeft / _gates.Duration) : 0f;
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
