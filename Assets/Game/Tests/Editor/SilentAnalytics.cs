using ArmorRush.Services;

namespace ArmorRush.Tests
{
    internal class SilentAnalytics : IAnalytics
    {
        public void Track(string name, params (string key, object value)[] parameters)
        {
        }
    }
}
