using ArmorRush.Core;
using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace ArmorRush.Infrastructure
{
    public enum StepOutcome { Done, TimedOut, Failed, Cancelled }

    /// <summary>
    /// Runs one init step so that it can neither block nor throw into the caller: a timeout leaves the step
    /// running in the background (its later result is only logged), an exception is logged. Only the caller's
    /// own cancellation is reported as <see cref="StepOutcome.Cancelled"/>.
    /// </summary>
    public static class SafeInit
    {
        public static async UniTask<StepOutcome> RunAsync(string name, Func<CancellationToken, UniTask> step,
            float timeoutSeconds, CancellationToken ct, string tag = "Init")
        {
            DateTime started = DateTime.UtcNow;
            var stepCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            var delayCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            var completion = new UniTaskCompletionSource();
            Observe(name, step, stepCts, completion, tag).Forget();

            try
            {
                int winner = await UniTask.WhenAny(
                    completion.Task,
                    UniTask.Delay(TimeSpan.FromSeconds(timeoutSeconds), DelayType.Realtime, cancellationToken: delayCts.Token));

                if (winner == 0)
                {
                    GameLog.Log(tag, $"\u2713 {name} done in {Elapsed(started)} ms");
                    return StepOutcome.Done;
                }

                // a late success or failure of the abandoned step is only logged (see Observe)
                completion.TrySetCanceled();
                // the step may have finished in the same frame and Observe already disposed its source
                try { stepCts.Cancel(); }
                catch (ObjectDisposedException) { }
                GameLog.Warning(tag, $"\u23f1 {name} timed out after {timeoutSeconds:0.#} s, going on without it");
                return StepOutcome.TimedOut;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                GameLog.Log(tag, $"\u2717 {name} cancelled");
                return StepOutcome.Cancelled;
            }
            catch (Exception ex)
            {
                GameLog.Error(tag, $"\u2717 {name} failed after {Elapsed(started)} ms, going on: {ex}");
                return StepOutcome.Failed;
            }
            finally
            {
                delayCts.Cancel();
                delayCts.Dispose();
            }
        }

        private static async UniTaskVoid Observe(string name, Func<CancellationToken, UniTask> step,
            CancellationTokenSource stepCts, UniTaskCompletionSource completion, string tag)
        {
            try
            {
                await step(stepCts.Token);
                completion.TrySetResult();
            }
            catch (Exception ex)
            {
                if (!completion.TrySetException(ex) && !(ex is OperationCanceledException))
                    GameLog.Warning(tag, $"{name} failed after its timeout: {ex.GetType().Name}: {ex.Message}");
            }
            finally
            {
                stepCts.Dispose();
            }
        }

        private static int Elapsed(DateTime started) => (int)(DateTime.UtcNow - started).TotalMilliseconds;
    }
}
