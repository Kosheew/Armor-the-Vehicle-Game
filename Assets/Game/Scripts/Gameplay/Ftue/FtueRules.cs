using System;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// The one rule of the tutorial levels (soft launch 1 spec, section 4.1): on levels 1-3 the car cannot be
    /// destroyed, its armor never drops below a floor. Pure functions, no engine state.
    /// </summary>
    public static class FtueRules
    {
        public const int LastUnlosableLevel = 3;

        /// <summary>The share of max armor that is always left on an unlosable level.</summary>
        public const float ArmorFloorShare = 0.2f;

        public static bool IsUnlosable(int level) => level >= 1 && level <= LastUnlosableLevel;

        /// <summary>The armor that cannot be taken away: 0 when the level is a normal one, at least 1 otherwise.</summary>
        public static int ArmorFloor(int level, int maxArmor)
        {
            if (!IsUnlosable(level)) return 0;

            return Math.Min(Math.Max(1, maxArmor), Math.Max(1, (int)Math.Ceiling(maxArmor * ArmorFloorShare)));
        }

        /// <summary>How much of a hit really lands: on an unlosable level the armor stops at the floor.</summary>
        public static int AllowedDamage(int level, int currentArmor, int maxArmor, int damage)
        {
            int floor = ArmorFloor(level, maxArmor);
            if (floor == 0) return damage;

            return Math.Max(0, Math.Min(damage, currentArmor - floor));
        }
    }
}
