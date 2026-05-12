using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace PinFootball.Runtime.Monetization
{
    // Editor-only stand-in for Unity IAP. It pretends to "own" non-consumables once purchased so the
    // PurchaseManager's downstream wiring (Remove Ads flag, coin grants) can be exercised without
    // hitting the real App Store sandbox.
    public sealed class MockPurchaseProvider : IPurchaseProvider
    {
        private const string OwnedPlayerPrefsPrefix = "MockIap.Owned.";

        public bool IsReady { get; private set; }
        public event Action<PurchaseResult> OnPurchaseProcessed;

        public Task InitializeAsync()
        {
            IsReady = true;
            Debug.Log("MockPurchaseProvider: initialized (editor / fallback).");
            return Task.CompletedTask;
        }

        public Task<PurchaseResult> PurchaseAsync(string productId)
        {
            if (!PurchaseCatalog.TryGet(productId, out PurchaseProduct product))
            {
                PurchaseResult missing = PurchaseResult.Failed(productId, PurchaseOutcome.ProductUnavailable, "Product not found in catalog.");
                OnPurchaseProcessed?.Invoke(missing);
                return Task.FromResult(missing);
            }

            if (product.Kind == PurchaseKind.NonConsumable && IsOwned(productId))
            {
                PurchaseResult duplicate = PurchaseResult.Failed(productId, PurchaseOutcome.AlreadyOwned, "Already owned.");
                OnPurchaseProcessed?.Invoke(duplicate);
                return Task.FromResult(duplicate);
            }

            if (product.Kind == PurchaseKind.NonConsumable)
                MarkOwned(productId);

            PurchaseResult success = PurchaseResult.Succeeded(productId, $"mock-receipt:{productId}:{Guid.NewGuid():N}");
            Debug.Log($"MockPurchaseProvider: granted {productId} ({product.DisplayName}).");
            OnPurchaseProcessed?.Invoke(success);
            return Task.FromResult(success);
        }

        public Task RestorePurchasesAsync()
        {
            // Re-emit success for everything stored as owned so the manager can re-apply entitlements.
            foreach (PurchaseProduct product in PurchaseCatalog.Products)
            {
                if (product.Kind == PurchaseKind.NonConsumable && IsOwned(product.Id))
                    OnPurchaseProcessed?.Invoke(PurchaseResult.Succeeded(product.Id, $"mock-receipt-restored:{product.Id}"));
            }
            return Task.CompletedTask;
        }

        public ProductDisplay GetDisplay(string productId)
        {
            if (!PurchaseCatalog.TryGet(productId, out PurchaseProduct product))
                return new ProductDisplay(productId, productId, string.Empty, false);

            return new ProductDisplay(
                productId,
                product.DisplayName,
                $"${product.SuggestedPriceUsd:0.00}",
                product.Kind == PurchaseKind.NonConsumable && IsOwned(productId));
        }

        private static bool IsOwned(string productId) => PlayerPrefs.GetInt(OwnedKey(productId), 0) == 1;
        private static void MarkOwned(string productId)
        {
            PlayerPrefs.SetInt(OwnedKey(productId), 1);
            PlayerPrefs.Save();
        }

        private static string OwnedKey(string productId) => OwnedPlayerPrefsPrefix + productId;
    }
}
