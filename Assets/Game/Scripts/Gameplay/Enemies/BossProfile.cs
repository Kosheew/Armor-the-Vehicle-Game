using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>One boss: its zombie kind, its two attacks and where it is weak.</summary>
    public class BossProfile
    {
        /// <summary>Name of the kind in the enemy settings.</summary>
        public readonly string Kind;
        public readonly string Title;
        public readonly BossAttack First;
        public readonly BossAttack Second;

        /// <summary>The bone the weak spot grows on, and its offset from it on a boss of size 1.</summary>
        public readonly string WeakBone;
        public readonly Vector3 WeakOffset;

        /// <summary>Who comes when it summons: a kind's name.</summary>
        public readonly string Helpers;

        public BossProfile(string kind, string title, BossAttack first, BossAttack second, string weakBone, Vector3 weakOffset,
            string helpers = "Walker")
        {
            Kind = kind;
            Title = title;
            First = first;
            Second = second;
            WeakBone = weakBone;
            WeakOffset = weakOffset;
            Helpers = helpers;
        }

        public BossAttack Attack(int turn) => turn % 2 == 0 ? First : Second;
    }
}
