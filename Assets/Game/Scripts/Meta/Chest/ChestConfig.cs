using UnityEngine;

namespace ArmorRush.Meta
{
    [CreateAssetMenu(fileName = "ChestConfig", menuName = "Settings/ChestConfig")]
    public class ChestConfig : ScriptableObject
    {
        [Tooltip("Wins for the very first chest")]
        public int firstWins = 3;
        public int nextWins = 5;
        [Tooltip("Coins inside and their weights, entry by entry; the odds panel shows the same table")]
        public int[] coins = { 100, 200, 300, 500, 1000 };
        public int[] weights = { 35, 30, 20, 10, 5 };
        [Tooltip("The rewarded double is offered from this level")]
        public int doubleFromLevel = 4;
    }
}
