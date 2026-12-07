using ArmorRush.Gameplay;

namespace ArmorRush.Tests
{
    /// <summary>Counts how often the perk service asked the car to re-read its max health.</summary>
    public class FakeMaxHealth : IRefreshableMaxHealth
    {
        public int RefreshCount;

        public void RefreshMaxHealth() => RefreshCount++;
    }
}
