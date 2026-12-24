using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>The bosses in the order the player meets them; they take turns on every boss level.</summary>
    public static class BossRoster
    {
        public static readonly BossProfile[] All =
        {
            new BossProfile("Boss", "BUTCHER", BossAttack.Slam, BossAttack.Throw, "LeftArm", new Vector3(-0.35f, 0.15f, 0.2f)),
            new BossProfile("Boss Plague", "PLAGUE QUEEN", BossAttack.Volley, BossAttack.Summon, "RightArm",
                new Vector3(0.4f, 0.1f, 0.15f), "Runner"),
            new BossProfile("Boss Iron", "IRON JAW", BossAttack.Charge, BossAttack.Slam, "LeftArm",
                new Vector3(-0.4f, 0.3f, -0.05f))
        };

        public static BossProfile For(int level)
        {
            int turn = Mathf.Max(0, level / BossConstants.EveryLevels - 1);
            return All[turn % All.Length];
        }
    }
}
