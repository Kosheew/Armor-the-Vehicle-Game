namespace ArmorRush.Gameplay
{
    /// <summary>Something whose max health follows <see cref="RunModifiers.CarHealth"/> during a run.</summary>
    public interface IRefreshableMaxHealth
    {
        /// <summary>Re-reads the max from the run modifiers; a growth also heals by the same amount.</summary>
        void RefreshMaxHealth();
    }
}
