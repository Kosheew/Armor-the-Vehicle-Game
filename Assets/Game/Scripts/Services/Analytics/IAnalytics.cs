namespace ArmorRush.Services
{
    /// <summary>Game events. An analytics SDK is plugged in by binding another implementation in ServicesInstaller.</summary>
    public interface IAnalytics
    {
        void Track(string name, params (string key, object value)[] parameters);
    }
}
