using System.Threading;
using Cysharp.Threading.Tasks;

namespace ArmorRush.Infrastructure
{
    public abstract class GameFlowStateBase
    {
        public virtual UniTask EnterAsync(CancellationToken ct = default) => UniTask.CompletedTask;

        public virtual UniTask ExitAsync(CancellationToken ct = default) => UniTask.CompletedTask;
    }
}
