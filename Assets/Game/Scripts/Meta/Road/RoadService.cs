using System;
using ArmorRush.Services;

namespace ArmorRush.Meta
{
    /// <summary>The road map: chapters of ten levels, stars per level, rewards on nodes and for the stars of a chapter.</summary>
    public class RoadService
    {
        private readonly SaveService _save;
        private readonly RoadConfig _config;
        private readonly RewardService _rewards;
        private readonly ProgressService _progress;
        private readonly IAnalytics _analytics;

        public RoadService(SaveService save, RoadConfig config, RewardService rewards, ProgressService progress,
            IAnalytics analytics)
        {
            _save = save;
            _config = config;
            _rewards = rewards;
            _progress = progress;
            _analytics = analytics;
        }

        public RoadConfig Config => _config;
        public int CurrentLevel => _progress.Level;
        public int CurrentChapter => ChapterOf(CurrentLevel);

        /// <summary>Rewards waiting for a tap on the whole road.</summary>
        public int ReadyCount
        {
            get
            {
                int count = 0;
                for (int chapter = 0; chapter <= CurrentChapter; chapter++) count += ReadyIn(chapter);
                return count;
            }
        }

        private int EndlessStart => (_config.chapters.Length - 1) * _config.levelsPerChapter;

        public int ChapterOf(int level) => (level - 1) / _config.levelsPerChapter;

        public string ChapterName(int chapter) => _config.chapters[Math.Min(chapter, _config.chapters.Length - 1)];

        public int StarsOf(int level) => level <= _save.Data.levelStars.Count ? _save.Data.levelStars[level - 1] : 0;

        public int ChapterStars(int chapter) =>
            RoadRules.ChapterStars(_save.Data.levelStars, chapter, _config.levelsPerChapter);

        /// <summary>Keeps the best result. Returns how many stars are new.</summary>
        public int AddStars(int level, int stars)
        {
            var list = _save.Data.levelStars;
            while (list.Count < level) list.Add(0);
            int gained = stars - list[level - 1];
            if (gained <= 0) return 0;

            list[level - 1] = stars;
            _save.Save();
            _analytics.TrackSafely("star_earned", ("level", level), ("stars", stars));
            return gained;
        }

        /// <summary>Coins on the node of a level, 0 when it has none.</summary>
        public int NodeCoins(int level)
        {
            if (level > EndlessStart) return level % _config.levelsPerChapter == 0 ? _config.endlessCoins : 0;

            int index = Array.IndexOf(_config.nodeLevels, level);
            return index < 0 ? 0 : _config.nodeCoins[index];
        }

        public bool IsNodeClaimed(int level)
        {
            if (level > EndlessStart) return EndlessBlock(level) <= _save.Data.endlessBlocksPaid;

            int index = Array.IndexOf(_config.nodeLevels, level);
            return index >= 0 && (_save.Data.roadNodeBits & (1 << index)) != 0;
        }

        /// <summary>The endless blocks are paid in order, so only the next one can be taken.</summary>
        public bool CanClaimNode(int level)
        {
            return level < CurrentLevel && NodeCoins(level) > 0 && !IsNodeClaimed(level) &&
                   (level <= EndlessStart || EndlessBlock(level) == _save.Data.endlessBlocksPaid + 1);
        }

        public int ClaimNode(int level)
        {
            if (!CanClaimNode(level)) return 0;

            int coins = NodeCoins(level);
            if (level > EndlessStart) _save.Data.endlessBlocksPaid++;
            else _save.Data.roadNodeBits |= 1 << Array.IndexOf(_config.nodeLevels, level);
            _rewards.Grant("chapter_node", new Reward(coins));
            _analytics.TrackSafely("chapter_reward_claim", ("level", level), ("coins", coins));
            return coins;
        }

        /// <summary>The endless road has no star chests.</summary>
        public bool HasStarChests(int chapter) => chapter < _config.chapters.Length - 1;

        public bool IsStarChestClaimed(int chapter, int index) =>
            (_save.Data.roadStarChestBits & StarChestBit(chapter, index)) != 0;

        public bool CanClaimStarChest(int chapter, int index) =>
            HasStarChests(chapter) && !IsStarChestClaimed(chapter, index) &&
            ChapterStars(chapter) >= _config.starGoals[index];

        public Reward ClaimStarChest(int chapter, int index)
        {
            if (!CanClaimStarChest(chapter, index)) return new Reward();

            _save.Data.roadStarChestBits |= StarChestBit(chapter, index);
            var reward = _config.starRewards[index];
            _rewards.Grant("chapter_chest", reward);
            _analytics.TrackSafely("chapter_chest_claim", ("chapter", chapter + 1), ("chest", index + 1));
            return reward;
        }

        public int ReadyIn(int chapter)
        {
            int count = 0;
            for (int i = 1; i <= _config.levelsPerChapter; i++)
                count += CanClaimNode(chapter * _config.levelsPerChapter + i) ? 1 : 0;
            for (int i = 0; i < _config.starGoals.Length; i++)
                count += CanClaimStarChest(chapter, i) ? 1 : 0;
            return count;
        }

        private int EndlessBlock(int level) => (level - EndlessStart) / _config.levelsPerChapter;

        private int StarChestBit(int chapter, int index) => 1 << (chapter * _config.starGoals.Length + index);
    }
}
