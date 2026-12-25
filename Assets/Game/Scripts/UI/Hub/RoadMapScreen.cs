using ArmorRush.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace ArmorRush.UI
{
    /// <summary>The road map. One page is one chapter; passed levels can be played again for missing stars.</summary>
    public class RoadMapScreen : MetaView
    {
        private const float NodeHeight = 1150f;

        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private ProgressBar bar;
        [SerializeField] private ScrollRect scroll;
        [Tooltip("The levels of a chapter, the first one at the bottom")]
        [SerializeField] private RoadNode[] nodes;
        [SerializeField] private RectTransform car;
        [Tooltip("The chests of the two boss levels of a chapter")]
        [SerializeField] private RoadChest[] nodeChests;
        [SerializeField] private RoadChest[] starChests;
        [SerializeField] private Button playButton;
        [SerializeField] private TMP_Text playText;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;

        private RoadService _road;
        private int _chapter;

        [Inject]
        public void Construct(RoadService road) => _road = road;

        public override void Show()
        {
            Turn(_road.CurrentChapter);
            base.Show();
        }

        protected override void OnBind()
        {
            for (int i = 0; i < nodes.Length; i++)
            {
                int index = i;
                nodes[i].Bind(() => TapNode(FirstLevel + index));
            }
            for (int i = 0; i < nodeChests.Length; i++)
            {
                int index = i;
                nodeChests[i].Bind(() => TapNodeChest(BossLevel(index)));
            }
            for (int i = 0; i < starChests.Length; i++)
            {
                int index = i;
                starChests[i].Bind(() => TapStarChest(index));
            }
            playButton.onClick.AddListener(() => Hub.Play(0));
            previousButton.onClick.AddListener(() => Turn(_chapter - 1));
            nextButton.onClick.AddListener(() => Turn(_chapter + 1));
        }

        private int FirstLevel => _chapter * _road.Config.levelsPerChapter + 1;

        private int BossLevel(int index) => FirstLevel - 1 + nodes.Length / nodeChests.Length * (index + 1);

        protected override void OnRefresh()
        {
            int current = _road.CurrentLevel;
            int passed = Mathf.Clamp(current - FirstLevel, 0, nodes.Length);
            title.text = _road.ChapterName(_chapter);
            progressText.text = $"AREA {_chapter + 1}  -  {passed} / {nodes.Length}";
            bar.Show((float)passed / nodes.Length);
            playText.text = $"LEVEL {current}";
            previousButton.gameObject.SetActive(_chapter > 0);
            nextButton.gameObject.SetActive(_chapter < _road.CurrentChapter);

            for (int i = 0; i < nodes.Length; i++) nodes[i].Show(FirstLevel + i, current, _road.StarsOf(FirstLevel + i));
            for (int i = 0; i < nodeChests.Length; i++)
            {
                int level = BossLevel(i);
                nodeChests[i].Show($"+{_road.NodeCoins(level)}", _road.CanClaimNode(level), _road.IsNodeClaimed(level));
            }
            for (int i = 0; i < starChests.Length; i++)
            {
                starChests[i].gameObject.SetActive(_road.HasStarChests(_chapter));
                starChests[i].Show($"{_road.ChapterStars(_chapter)}/{_road.Config.starGoals[i]}",
                    _road.CanClaimStarChest(_chapter, i), _road.IsStarChestClaimed(_chapter, i));
            }

            int at = current - FirstLevel;
            car.gameObject.SetActive(at >= 0 && at < nodes.Length);
            if (car.gameObject.activeSelf) car.position = nodes[at].CarSpot.position;
        }

        private void Turn(int chapter)
        {
            _chapter = Mathf.Clamp(chapter, 0, _road.CurrentChapter);
            Refresh();

            // The current level comes to the middle, a passed chapter opens at its start.
            var node = (RectTransform)nodes[Mathf.Clamp(_road.CurrentLevel - FirstLevel, 0, nodes.Length) % nodes.Length].transform;
            var content = scroll.content;
            scroll.StopMovement();
            float hidden = Mathf.Max(0f, content.rect.height - scroll.viewport.rect.height);
            float down = Mathf.Clamp(content.rect.height + node.anchoredPosition.y - NodeHeight, 0f, hidden);
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, -down);
        }

        private void TapNode(int level)
        {
            if (level > _road.CurrentLevel) Hub.ShowToast($"Pass level {level - 1} first");
            else Hub.Play(level == _road.CurrentLevel ? 0 : level);
        }

        private void TapNodeChest(int level)
        {
            if (_road.CanClaimNode(level)) Hub.ShowGain(_road.ClaimNode(level));
            else if (!_road.IsNodeClaimed(level)) Hub.ShowToast($"Beat the boss of level {level}: +{_road.NodeCoins(level)} coins");
        }

        private void TapStarChest(int index)
        {
            if (_road.CanClaimStarChest(_chapter, index)) Hub.ShowGain(_road.ClaimStarChest(_chapter, index));
            else if (!_road.IsStarChestClaimed(_chapter, index))
                Hub.ShowToast($"Collect {_road.Config.starGoals[index]} stars in this area");
        }
    }
}
