using System.Collections.Generic;
using Cysharp.Threading.Tasks;

namespace ArmorRush.Services
{
    /// <summary>
    /// The app store. A real one (Unity IAP) is plugged in by binding another implementation in ServicesInstaller.
    /// It must report a transaction again after a restart until the game has saved it: the game skips known ids.
    /// </summary>
    public interface IStore
    {
        /// <summary>False: nothing can be bought, every buy button is inactive.</summary>
        bool IsReady { get; }

        /// <summary>The transaction id of a confirmed purchase, or null when it was cancelled or failed.</summary>
        UniTask<string> BuyAsync(string productId);

        /// <summary>Product ids of the non-consumables this account owns (iOS restore).</summary>
        UniTask<IReadOnlyList<string>> RestoreAsync();
    }
}
