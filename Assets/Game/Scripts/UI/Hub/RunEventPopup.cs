using ArmorRush.Gameplay;
using ArmorRush.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace ArmorRush.UI
{
    /// <summary>What waits in the Daily Run or the Boss Rush, and the button into it. One popup for both.</summary>
    public class RunEventPopup : MetaView
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private Image art;
        [SerializeField] private Sprite dailyArt;
        [SerializeField] private Sprite rushArt;
        [SerializeField] private TMP_Text road;
        [SerializeField] private Image ruleIcon;
        [SerializeField] private TMP_Text rule;
        [SerializeField] private Image prizeIcon;
        [SerializeField] private Sprite chestIcon;
        [SerializeField] private Sprite paintIcon;
        [SerializeField] private TMP_Text prize;
        [SerializeField] private Button playButton;
        [SerializeField] private TMP_Text timer;

        private RunEventsService _events;

        [Inject]
        public void Construct(RunEventsService events) => _events = events;

        public RunMode Mode { get; set; }

        protected override void OnBind() => playButton.onClick.AddListener(() => Hub.PlayEvent(Mode));

        protected override void OnRefresh()
        {
            bool rush = Mode == RunMode.BossRush;
            title.text = rush ? "BOSS RUSH" : "DAILY RUN";
            art.sprite = rush ? rushArt : dailyArt;
            road.text = _events.Biome(Mode).title;
            if (rush)
            {
                ruleIcon.sprite = rushArt;
                rule.text = $"{BossRoster.All.Length} bosses in a row";
            }
            else
            {
                var perk = _events.PerkOfDay;
                ruleIcon.sprite = perk.Icon;
                rule.text = $"You start with {perk.DisplayName}";
            }

            prizeIcon.sprite = rush ? paintIcon : chestIcon;
            prize.text = _events.PrizeText(Mode);
            Tick();
        }

        public override void Tick()
        {
            bool open = _events.IsOpen(Mode);
            playButton.gameObject.SetActive(open);
            string time = UIText.Clock(_events.SecondsLeft(Mode));
            timer.text = open ? $"Ends in {time}" : Mode == RunMode.BossRush ? "Won! See you next weekend" : $"Won! Next one in {time}";
        }
    }
}
