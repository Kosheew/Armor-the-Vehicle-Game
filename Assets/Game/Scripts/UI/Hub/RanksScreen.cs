using ArmorRush.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace ArmorRush.UI
{
    /// <summary>The weekly table of the player's league and the way to the next one.</summary>
    public class RanksScreen : MetaView
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text endsText;
        [SerializeField] private TMP_Text nextText;
        [Tooltip("Places 1, 2 and 3")]
        [SerializeField] private LeagueCard[] podium;
        [SerializeField] private LeagueCard[] rows;
        [SerializeField] private Sprite[] avatars;
        [SerializeField] private Button playButton;

        private RankService _ranks;

        [Inject]
        public void Construct(RankService ranks) => _ranks = ranks;

        protected override void OnBind() => playButton.onClick.AddListener(() => Hub.Play(0));

        protected override void OnRefresh()
        {
            title.text = $"{_ranks.Current.name} LEAGUE";
            var next = _ranks.Next;
            nextText.text = next == null
                ? "You are in the top league!"
                : $"{next.points - _ranks.Points} points to {next.name}: +{next.coins} coins";

            var table = _ranks.BuildTable();
            for (int i = 0; i < podium.Length; i++) Fill(podium[i], table[i], i + 1);

            // Five rows hold the places after the podium, and move down when the player is below them.
            int first = podium.Length;
            int at = table.FindIndex(row => row.IsPlayer);
            if (at >= first + rows.Length) first = table.Count - rows.Length;
            for (int i = 0; i < rows.Length; i++) Fill(rows[i], table[first + i], first + i + 1);
            Tick();
        }

        public override void Tick() => endsText.text = $"ENDS IN {UIText.Days(_ranks.SecondsToWeekEnd)}";

        private void Fill(LeagueCard card, LeagueRow row, int place) =>
            card.Show(place, row.Name, row.Points, row.IsPlayer,
                avatars[row.IsPlayer ? avatars.Length - 1 : row.Bot % (avatars.Length - 1)]);
    }
}
