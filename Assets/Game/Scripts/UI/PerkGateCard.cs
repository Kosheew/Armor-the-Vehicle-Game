using ArmorRush.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>One gate of the choice as the player sees it. It fills with colour and jumps with every hit.</summary>
    public class PerkGateCard : MonoBehaviour
    {
        private const float IdleAlpha = 0.45f;
        private const float BrokenAlpha = 0.9f;
        private const float PunchDecay = 7f;
        private const float PunchSize = 0.06f;

        [SerializeField] private Image panel;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text effectText;

        private PerkConfig _perk;
        private int _hits;
        private float _punch;
        private float _scale = 1f;

        /// <summary>The coloured pane between the posts: this is what the player aims at.</summary>
        public RectTransform Panel => panel.rectTransform;

        public void Place(float x, float scale)
        {
            var rect = (RectTransform)transform;
            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
            _scale = scale;
        }

        /// <summary>Called every frame of the choice; the texts change only with the perk.</summary>
        public void Show(PerkConfig perk, Color tint, int hits, int maxHits)
        {
            tint.a = Mathf.Lerp(IdleAlpha, BrokenAlpha, maxHits > 0 ? (float)hits / maxHits : 0f);
            panel.color = tint;
            if (hits > _hits) _punch = 1f;
            _hits = hits;
            if (_perk == perk) return;

            _perk = perk;
            icon.enabled = perk.Icon != null;
            icon.sprite = perk.Icon;
            nameText.text = perk.DisplayName;
            effectText.text = PerkText.Effect(perk.Stat, perk.ValuePerStack);
        }

        private void Update()
        {
            _punch = Mathf.Max(0f, _punch - Time.unscaledDeltaTime * PunchDecay);
            transform.localScale = Vector3.one * (_scale * (1f + PunchSize * _punch));
        }
    }
}
