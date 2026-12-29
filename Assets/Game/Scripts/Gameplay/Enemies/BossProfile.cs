namespace ArmorRush.Gameplay
{
    /// <summary>One boss: its zombie kind, its attacks in every phase and where it is weak.</summary>
    public class BossProfile
    {
        /// <summary>Name of the kind in the enemy settings.</summary>
        public readonly string Kind;
        public readonly string Title;

        /// <summary>The weak spot jumps between these places.</summary>
        public readonly WeakPoint[] WeakPoints;

        /// <summary>Carries a shield until the last phase: bullets into the body lose most of their damage.</summary>
        public readonly bool Shielded;

        /// <summary>Who comes when it summons: a kind's name.</summary>
        public readonly string Helpers;

        private readonly BossAttack[][] _phases;

        public BossProfile(string kind, string title, bool shielded, string helpers, WeakPoint[] weakPoints,
            params BossAttack[][] phases)
        {
            Kind = kind;
            Title = title;
            Shielded = shielded;
            Helpers = helpers;
            WeakPoints = weakPoints;
            _phases = phases;
        }

        /// <summary>The attacks of a phase take turns; turns are counted from the start of the phase.</summary>
        public BossAttack Attack(int phase, int turn)
        {
            var attacks = _phases[phase];
            return attacks[turn % attacks.Length];
        }
    }
}
