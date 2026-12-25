using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// The bosses in the order the player meets them; they take turns on every boss level. Each one is beaten its own way:
    /// the Butcher by shooting his barrels back at him, the Plague Queen by shooting down everything she spits, Iron Jaw
    /// by hitting the target while he charges.
    /// </summary>
    public static class BossRoster
    {
        public static readonly BossProfile[] All =
        {
            new BossProfile("Boss", "BUTCHER", false, "Walker",
                new[] { new WeakPoint("LeftArm", -0.35f, 0.15f, 0.2f), new WeakPoint("RightArm", 0.35f, 0.15f, 0.2f) },
                new[] { BossAttack.Throw },
                new[] { BossAttack.Throw, BossAttack.Slam },
                new[] { BossAttack.Throw, BossAttack.Slam }),
            new BossProfile("Boss Plague", "PLAGUE QUEEN", false, "Runner",
                new[] { new WeakPoint("RightArm", 0.4f, 0.1f, 0.15f), new WeakPoint("LeftArm", -0.4f, 0.1f, 0.15f) },
                new[] { BossAttack.Volley },
                new[] { BossAttack.Summon, BossAttack.Volley },
                new[] { BossAttack.Volley, BossAttack.Summon }),
            new BossProfile("Boss Iron", "IRON JAW", true, "Walker",
                new[] { new WeakPoint("LeftArm", -0.4f, 0.3f, -0.05f), new WeakPoint("RightArm", 0.4f, 0.3f, -0.05f) },
                new[] { BossAttack.Charge },
                new[] { BossAttack.Slam, BossAttack.Charge },
                new[] { BossAttack.Charge, BossAttack.Charge, BossAttack.Slam })
        };

        public static BossProfile For(int level)
        {
            int turn = Mathf.Max(0, level / BossConstants.EveryLevels - 1);
            return All[turn % All.Length];
        }
    }
}
