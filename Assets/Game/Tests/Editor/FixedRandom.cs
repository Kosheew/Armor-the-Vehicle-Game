using ArmorRush.Meta;

namespace ArmorRush.Tests
{
    /// <summary>Dice that always show the same number.</summary>
    internal class FixedRandom : MetaRandom
    {
        public int Roll;

        public override int Next(int max) => Roll;
    }
}
