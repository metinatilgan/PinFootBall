using System;
using System.Threading.Tasks;

namespace PinFootball.Runtime.Monetization
{
    public enum PurchaseOutcome
    {
        Success,
        UserCancelled,
        AlreadyOwned,
        ProductUnavailable,
        NetworkError,
        Unknown,
    }

    public readonly struct PurchaseResult
    {
        private PurchaseResult(bool success, string productId, PurchaseOutcome outcome, string error, string receipt)
        {
            Success = success;
            ProductId = productId;
            Outcome = outcome;
            Error = error;
            Receipt = receipt;
        }

        public bool Success { get; }
        public string ProductId { get; }
        public PurchaseOutcome Outcome { get; }
        public string Error { get; }
        // Raw store receipt used by step 5's Firebase Functions validator. Empty on failure.
        public string Receipt { get; }

        public static PurchaseResult Succeeded(string productId, string receipt) =>
            new PurchaseResult(true, productId, PurchaseOutcome.Success, string.Empty, receipt ?? string.Empty);

        public static PurchaseResult Failed(string productId, PurchaseOutcome outcome, string error) =>
            new PurchaseResult(false, productId, outcome, error ?? string.Empty, string.Empty);
    }

    public readonly struct ProductDisplay
    {
        public ProductDisplay(string productId, string displayName, string localizedPrice, bool isOwned)
        {
            ProductId = productId;
            DisplayName = displayName;
            LocalizedPrice = localizedPrice;
            IsOwned = isOwned;
        }

        public string ProductId { get; }
        public string DisplayName { get; }
        public string LocalizedPrice { get; }
        // True for non-consumables/subscriptions the player already owns. Consumables always report false.
        public bool IsOwned { get; }
    }

    public interface IPurchaseProvider
    {
        bool IsReady { get; }
        Task InitializeAsync();
        Task<PurchaseResult> PurchaseAsync(string productId);
        Task RestorePurchasesAsync();
        ProductDisplay GetDisplay(string productId);
        event Action<PurchaseResult> OnPurchaseProcessed;
    }
}
