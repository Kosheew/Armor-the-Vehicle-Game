using System.Linq;
using ArmorRush.Core;

namespace ArmorRush.Services
{
    /// <summary>Writes the events to the console until an SDK is added.</summary>
    public class LogAnalytics : IAnalytics
    {
        public void Track(string name, params (string key, object value)[] parameters) =>
            GameLog.Log("Analytics", $"{name} {string.Join(" ", parameters.Select(p => $"{p.key}={p.value}"))}");
    }
}
