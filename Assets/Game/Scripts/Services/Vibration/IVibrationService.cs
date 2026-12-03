namespace ArmorRush.Services
{
    /// <summary>The moments of the game that are felt. Append only.</summary>
    public enum VibrationId
    {
        None,
        Selection,
        Light,
        Medium,
        Heavy,
        Success,
        Failure,
        Kill,
        CarHit,
        Explosion,
        Triumph,
        Upgrade,
        EngineStart,
        DoorSlam,
        Coin
    }

    /// <summary>Every haptic of the game goes through here.</summary>
    public interface IVibrationService
    {
        bool Enabled { get; set; }
        void Play(VibrationId id);
    }
}
