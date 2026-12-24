using UnityEngine;

namespace ArmorRush.Meta
{
    [CreateAssetMenu(fileName = "DailyTasksConfig", menuName = "Settings/DailyTasksConfig")]
    public class DailyTasksConfig : ScriptableObject
    {
        public int unlockLevel = 3;
        public int perDay = 3;
        [Tooltip("Coins for claiming all of today's tasks")]
        public int allDoneCoins = 40;

        public DailyTaskDefinition[] pool =
        {
            Task("kill_100", DailyTaskKind.KillZombies, "Smash 100 zombies", 100, 40),
            Task("kill_250", DailyTaskKind.KillZombies, "Smash 250 zombies", 250, 70),
            Task("win_3", DailyTaskKind.WinLevels, "Win 3 levels", 3, 50),
            Task("win_5", DailyTaskKind.WinLevels, "Win 5 levels", 5, 70),
            Task("play_5", DailyTaskKind.PlayRuns, "Finish 5 runs", 5, 40),
            Task("perk_5", DailyTaskKind.PickPerks, "Drive through 5 perk gates", 5, 40),
            Task("perk_10", DailyTaskKind.PickPerks, "Drive through 10 perk gates", 10, 60),
            Task("upgrade_2", DailyTaskKind.BuyUpgrades, "Buy 2 upgrades", 2, 50),
            Task("boss_1", DailyTaskKind.BeatBosses, "Beat a boss", 1, 60, 6),
            Task("healthy_2", DailyTaskKind.WinHealthy, "Win 2 levels with 80% armor", 2, 60),
            Task("wheel_1", DailyTaskKind.SpinWheel, "Spin the lucky wheel", 1, 30, 5),
            Task("coins_500", DailyTaskKind.EarnRunCoins, "Earn 500 coins in runs", 500, 50)
        };

        private static DailyTaskDefinition Task(string id, DailyTaskKind kind, string title, int goal, int coins,
            int minLevel = 3)
        {
            return new DailyTaskDefinition
                { id = id, kind = kind, title = title, goal = goal, coins = coins, minLevel = minLevel };
        }
    }
}
