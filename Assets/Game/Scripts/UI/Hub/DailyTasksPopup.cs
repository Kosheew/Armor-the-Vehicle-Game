using ArmorRush.Meta;
using TMPro;
using UnityEngine;
using Zenject;

namespace ArmorRush.UI
{
    /// <summary>Three tasks of the day and a bonus for all of them.</summary>
    public class DailyTasksPopup : MetaView
    {
        [SerializeField] private DailyTaskCard[] cards;
        [SerializeField] private DailyTaskCard bonusCard;
        [SerializeField] private TMP_Text resetText;
        [SerializeField] private ProgressBar bar;
        [SerializeField] private TMP_Text barText;
        [Tooltip("One per task, over the gifts")]
        [SerializeField] private GameObject[] marks;
        [Tooltip("One per DailyTaskKind, in its order")]
        [SerializeField] private Sprite[] icons;

        private DailyTasksService _tasks;
        private SeasonPassService _pass;

        [Inject]
        public void Construct(DailyTasksService tasks, SeasonPassService pass)
        {
            _tasks = tasks;
            _pass = pass;
        }

        protected override void OnBind()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                cards[i].Bind(() => Hub.ShowGain(_tasks.Claim(index)));
            }
            bonusCard.Bind(() => Hub.ShowGain(_tasks.ClaimBonus()));
        }

        protected override void OnRefresh()
        {
            var today = _tasks.Today;
            int points = _pass.IsUnlocked ? _pass.Config.taskPoints : 0;
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].gameObject.SetActive(i < today.Count);
                if (i >= today.Count) continue;
                var definition = _tasks.Find(today[i].id);
                cards[i].Show(icons[(int)definition.kind], definition.title, today[i].progress, definition.goal,
                    definition.coins, points, _tasks.CanClaim(today[i]), today[i].claimed);
            }
            int claimed = _tasks.ClaimedCount;
            bonusCard.Show(null, "Complete all tasks", claimed, Mathf.Max(1, today.Count), _tasks.Config.allDoneCoins,
                _pass.IsUnlocked ? _pass.Config.allTasksPoints : 0, _tasks.IsBonusReady, _tasks.IsBonusClaimed);
            bar.Show((float)claimed / Mathf.Max(1, today.Count));
            barText.text = $"{claimed} / {today.Count} done";
            for (int i = 0; i < marks.Length; i++) marks[i].SetActive(i < claimed);
            ShowReset();
        }

        public override void Tick()
        {
            // At midnight the new tasks appear by themselves.
            if (_tasks.SecondsToReset >= MetaClock.DaySeconds - 2) Refresh();
            else ShowReset();
        }

        private void ShowReset()
        {
            int seconds = _tasks.SecondsToReset;
            resetText.text = $"RESET IN {seconds / 3600:00}:{seconds / 60 % 60:00}";
        }
    }
}
