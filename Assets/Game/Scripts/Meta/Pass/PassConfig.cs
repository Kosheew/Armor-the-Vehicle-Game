using UnityEngine;

namespace ArmorRush.Meta
{
    [CreateAssetMenu(fileName = "PassConfig", menuName = "Settings/PassConfig")]
    public class PassConfig : ScriptableObject
    {
        public int unlockLevel = 7;
        public int seasonDays = 28;
        public int pointsPerTier = 100;

        [Header("Season points")]
        public int winPoints = 10;
        public int bossPoints = 25;
        public int threeStarPoints = 5;
        public int taskPoints = 15;
        public int allTasksPoints = 20;
        public int adPoints = 50;
        public int adsPerDay = 2;

        [Header("Rewards, one per tier")]
        public Reward[] free = FreeTrack();
        public Reward[] premium = PremiumTrack();

        public int TierCount => free.Length;

        // About 5200 coins and three chests, one at the end of every ten tiers.
        private static Reward[] FreeTrack()
        {
            var rewards = new Reward[30];
            for (int i = 0; i < rewards.Length; i++)
                rewards[i] = i % 10 == 9 ? new Reward(0, 1) : new Reward(i < 10 ? 100 : i < 20 ? 200 : 280);
            return rewards;
        }

        // 8000 coins and two chests.
        private static Reward[] PremiumTrack()
        {
            var rewards = new Reward[30];
            for (int i = 0; i < rewards.Length; i++)
            {
                if (i % 15 == 14) rewards[i] = new Reward(0, 1);
                else if (i == 28) rewards[i] = new Reward(440);
                else rewards[i] = new Reward(i < 10 ? 200 : i < 20 ? 280 : 380);
            }

            return rewards;
        }
    }
}
