using ArmorRush.Meta;
using TMPro;
using UnityEngine;
using Zenject;

namespace ArmorRush.UI
{
    /// <summary>What a chest may hold and how likely it is, from the same table that opens it.</summary>
    public class ChestOddsPopup : MetaView
    {
        [SerializeField] private TMP_Text[] coinTexts;
        [SerializeField] private TMP_Text[] chanceTexts;
        [SerializeField] private TMP_Text hintText;

        private ChestService _chest;

        [Inject]
        public void Construct(ChestService chest) => _chest = chest;

        protected override void OnRefresh()
        {
            var config = _chest.Config;
            float total = 0f;
            foreach (int weight in config.weights) total += weight;
            for (int i = 0; i < coinTexts.Length; i++)
            {
                bool shown = i < config.coins.Length;
                coinTexts[i].transform.parent.gameObject.SetActive(shown);
                if (!shown) continue;
                coinTexts[i].text = $"{UIText.Number(config.coins[i])} coins";
                chanceTexts[i].text = $"{config.weights[i] / total * 100f:0.#}%";
            }
            int left = _chest.WinsNeeded - _chest.Wins;
            hintText.text = _chest.Pending > 0 ? "A chest is waiting on the main screen"
                : left == 1 ? "Win 1 more level to get a chest" : $"Win {left} more levels to get a chest";
        }
    }
}
