using System.Threading;
using Cysharp.Threading.Tasks;

namespace ArmorRush.Infrastructure
{
    /// <summary>
    /// A step <see cref="SceneInitializator"/> runs while the loading screen is up: scene MonoBehaviours
    /// implementing it, plus everything bound as ICustomInitializable in the ProjectContext.
    /// </summary>
    public interface ICustomInitializable
    {
        InitializePriority Priority { get; }

        /// <summary>Seconds this step may take before boot goes on without it; 0 = the default.</summary>
        float TimeoutSeconds => 0f;

        UniTask InitializeAsync(CancellationToken ct);
    }

    public enum InitializePriority
    {
        VeryHigh = -200,
        High = -100,
        AboveNormal = -50,
        Default = 0,
        BelowNormal = 50,
        Low = 100,
        VeryLow = 200
    }
}
