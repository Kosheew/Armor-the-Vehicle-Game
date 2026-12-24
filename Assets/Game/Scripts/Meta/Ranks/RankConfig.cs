using UnityEngine;

namespace ArmorRush.Meta
{
    [CreateAssetMenu(fileName = "RankConfig", menuName = "Settings/RankConfig")]
    public class RankConfig : ScriptableObject
    {
        public int unlockLevel = 6;
        public int winPoints = 10;
        public int bossPoints = 20;

        public RankTier[] tiers =
        {
            new RankTier { name = "BRONZE", points = 0, coins = 0 },
            new RankTier { name = "SILVER", points = 60, coins = 200 },
            new RankTier { name = "GOLD", points = 180, coins = 300 },
            new RankTier { name = "PLATINUM", points = 400, coins = 450 },
            new RankTier { name = "DIAMOND", points = 750, coins = 650 },
            new RankTier { name = "LEGEND", points = 1200, coins = 1000 }
        };

        [Header("Local league: computer drivers, the screen says so")]
        public string[] botNames =
        {
            "Rusty", "Mad Mike", "Diesel", "Roxy", "Tank", "Vulture", "Nitro", "Gasket", "Bolt"
        };
        [Tooltip("Points of the last and of the best bot at the end of the week")]
        public int botWeekMin = 40;
        public int botWeekMax = 420;
    }
}
