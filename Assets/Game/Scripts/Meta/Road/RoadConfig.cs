using UnityEngine;

namespace ArmorRush.Meta
{
    [CreateAssetMenu(fileName = "RoadConfig", menuName = "Settings/RoadConfig")]
    public class RoadConfig : ScriptableObject
    {
        public int levelsPerChapter = 10;
        [Tooltip("The last one is the endless road: it has no star chests")]
        public string[] chapters = { "DUSTY OUTSKIRTS", "RUSTY JUNKYARD", "DEAD CITY", "ENDLESS ROAD" };

        [Header("Rewards waiting on the road, by passed level")]
        public int[] nodeLevels = { 5, 10, 15, 20, 25, 30 };
        public int[] nodeCoins = { 100, 250, 150, 350, 200, 500 };
        [Tooltip("Coins for every ten levels passed on the endless road")]
        public int endlessCoins = 300;

        [Header("Stars")]
        [Range(0, 1)] public float twoStarHealth = 0.5f;
        [Range(0, 1)] public float threeStarHealth = 0.8f;
        [Tooltip("Stars in a chapter for its two chests")]
        public int[] starGoals = { 15, 24 };
        public Reward[] starRewards = { new Reward(0, 1), new Reward(1000) };
        [Tooltip("Share of the usual coins for playing a passed level again")]
        [Range(0, 1)] public float replayCoins = 0.5f;
    }
}
