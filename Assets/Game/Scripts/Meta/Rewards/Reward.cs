using System;

namespace ArmorRush.Meta
{
    /// <summary>What the game can give: coins and chests to open.</summary>
    [Serializable]
    public struct Reward
    {
        public int coins;
        public int chests;

        public Reward(int coins, int chests = 0)
        {
            this.coins = coins;
            this.chests = chests;
        }

        public bool IsEmpty => coins <= 0 && chests <= 0;

        public static Reward operator +(Reward a, Reward b) => new Reward(a.coins + b.coins, a.chests + b.chests);
    }
}
