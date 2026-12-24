using System.Collections.Generic;

namespace ArmorRush.Services
{
    /// <summary>Brings an older save up to <see cref="SaveData.CurrentVersion"/> without losing progress.</summary>
    public static class SaveMigration
    {
        public static void Upgrade(SaveData data)
        {
            data.iapTransactions ??= new List<string>();
            data.tasks ??= new List<DailyTaskState>();
            data.levelStars ??= new List<int>();
            data.ownedItems ??= new List<string>();
            data.cars ??= new List<CarUpgrades>();

            if (data.version < 2)
            {
                // Stars did not exist: every level passed before is worth one, the rest can be won by a replay.
                while (data.levelStars.Count < data.level - 1) data.levelStars.Add(1);
            }

            // A save from a newer build keeps its number, so going back and forth never migrates twice.
            if (data.version < SaveData.CurrentVersion) data.version = SaveData.CurrentVersion;
        }
    }
}
