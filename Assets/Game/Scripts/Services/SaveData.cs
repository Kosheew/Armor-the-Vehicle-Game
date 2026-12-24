using System;
using System.Collections.Generic;

namespace ArmorRush.Services
{
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 2;

        public int version = CurrentVersion;
        public int coins;
        public int level = 1;
        /// <summary>Runs started on <see cref="attemptsLevel"/>.</summary>
        public int attempts;
        public int attemptsLevel;
        public int armorLevel;
        public int damageLevel;
        public int fireRateLevel;
        public int coinBonusLevel;
        public int lastDailyDay;
        public int dailyStreak;
        public bool sound = true;
        public bool music = true;
        public bool vibration = true;
        /// <summary>Bits of the tutorial_step markers already reported (see FtueStep). 0 in old saves.</summary>
        public int ftueSteps;
        /// <summary>Unix seconds of the first launch, 0 until it is set.</summary>
        public long firstOpenUnix;

        // Version 2: the hub (chest, shop, wheel, tasks, ranks, road, pass). Old saves are filled in by SaveMigration.

        /// <summary>The latest trusted time seen and what is added to the device clock to keep it from going back.</summary>
        public long clockMax;
        public long clockOffset;

        /// <summary>Wins towards the next chest, chests earned by wins, and chests waiting to be opened (from any source).</summary>
        public int chestWins;
        public int chestsEarned;
        public int chestsPending;
        public int chestsOpened;

        public bool noAdsOwned;
        public int starterState;
        public long starterEndUnix;
        public int starterShownCount;
        public int freeCoinsDay;
        public int freeCoinsToday;
        /// <summary>Store transactions already paid out, so one purchase never pays twice.</summary>
        public List<string> iapTransactions = new List<string>();

        public long wheelNextFreeUnix;
        public int wheelAdDay;
        public int wheelAdSpins;

        public int tasksDay;
        public bool tasksBonusClaimed;
        public List<DailyTaskState> tasks = new List<DailyTaskState>();

        public int rankPoints;
        /// <summary>The highest tier whose reward was paid, and the highest one shown to the player.</summary>
        public int rankTierPaid;
        public int rankTierShown;
        public int leagueWeek;
        public int leaguePoints;

        /// <summary>Best stars per level; index 0 is level 1.</summary>
        public List<int> levelStars = new List<int>();
        public int roadNodeBits;
        public int roadStarChestBits;
        public int endlessBlocksPaid;

        public int passSeason;
        public int passStartDay;
        public int passSp;
        /// <summary>Bit i is tier i + 1.</summary>
        public int passClaimedFree;
        public int passClaimedPremium;
        public bool passPremiumOwned;
        public int passAdDay;
        public int passAdToday;

        /// <summary>Ids of what is put on for a run; empty means the free first one.</summary>
        public string weapon = "";
        public string car = "";
        public string paint = "";
        public string trail = "";
        public List<string> ownedItems = new List<string>();
        /// <summary>Levels of every bought car. The first car lives in armorLevel, damageLevel and fireRateLevel.</summary>
        public List<CarUpgrades> cars = new List<CarUpgrades>();

        /// <summary>The day the challenge was made and the level it was made for; the last day and weekend with a prize.</summary>
        public int eventDay;
        public int eventLevel;
        public int dailyRunDone;
        public int rushDone;

        /// <summary>Null for the first car.</summary>
        public CarUpgrades FindCar(string id)
        {
            foreach (var entry in cars)
            {
                if (entry.id == id) return entry;
            }

            return null;
        }
    }
}
