using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;

namespace PinFootball.Runtime.Monetization
{
    public sealed class UnityIapProvider : IPurchaseProvider, IDetailedStoreListener
    {
        private IStoreController _controller;
        private IExtensionProvider _extensions;
        private TaskCompletionSource<bool> _initializationTcs;
        private readonly Dictionary<string, TaskCompletionSource<PurchaseResult>> _pending =
            new Dictionary<string, TaskCompletionSource<PurchaseResult>>();

        public bool IsReady => _controller != null;
        public event Action<PurchaseResult> OnPurchaseProcessed;

        public Task InitializeAsync()
        {
            if (IsReady)
                return Task.CompletedTask;
            if (_initializationTcs != null)
                return _initializationTcs.Task;

            _initializationTcs = new TaskCompletionSource<bool>();

            try
            {
                ConfigurationBuilder builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
                foreach (PurchaseProduct product in PurchaseCatalog.Products)
                    builder.AddProduct(product.Id, ToUnityProductType(product.Kind));

                UnityPurchasing.Initialize(this, builder);
            }
            catch (Exception ex)
            {
                Debug.LogError($"UnityIapProvider: initialization threw: {ex.GetBaseException().Message}");
                _initializationTcs.TrySetResult(false);
            }

            return _initializationTcs.Task;
        }

        public async Task<PurchaseResult> PurchaseAsync(string productId)
        {
            if (!IsReady)
            {
                await InitializeAsync();
                if (!IsReady)
                    return PurchaseResult.Failed(productId, PurchaseOutcome.NetworkError, "Store is not initialized.");
            }

            Product product = _controller.products.WithID(productId);
            if (product == null)
                return PurchaseResult.Failed(productId, PurchaseOutcome.ProductUnavailable, "Product not found in store catalog.");
            if (!product.availableToPurchase)
                return PurchaseResult.Failed(productId, PurchaseOutcome.ProductUnavailable, "Product is not available to purchase right now.");

            var tcs = new TaskCompletionSource<PurchaseResult>();
            _pending[productId] = tcs;

            try
            {
                _controller.InitiatePurchase(product);
            }
            catch (Exception ex)
            {
                _pending.Remove(productId);
                return PurchaseResult.Failed(productId, PurchaseOutcome.Unknown, ex.GetBaseException().Message);
            }

            return await tcs.Task;
        }

        public Task RestorePurchasesAsync()
        {
            if (!IsReady)
                return Task.CompletedTask;

            try
            {
                IAppleExtensions apple = _extensions?.GetExtension<IAppleExtensions>();
                apple?.RestoreTransactions(success =>
                {
                    Debug.Log($"UnityIapProvider: RestoreTransactions completed (success={success}).");
                });
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"UnityIapProvider: RestoreTransactions threw: {ex.GetBaseException().Message}");
            }

            return Task.CompletedTask;
        }

        public ProductDisplay GetDisplay(string productId)
        {
            if (!IsReady)
            {
                if (PurchaseCatalog.TryGet(productId, out PurchaseProduct fallback))
                    return new ProductDisplay(productId, fallback.DisplayName, $"${fallback.SuggestedPriceUsd:0.00}", false);
                return new ProductDisplay(productId, productId, string.Empty, false);
            }

            Product product = _controller.products.WithID(productId);
            if (product == null)
                return new ProductDisplay(productId, productId, string.Empty, false);

            return new ProductDisplay(
                productId,
                string.IsNullOrEmpty(product.metadata.localizedTitle) ? product.definition.id : product.metadata.localizedTitle,
                product.metadata.localizedPriceString,
                product.hasReceipt);
        }

        public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
        {
            _controller = controller;
            _extensions = extensions;
            _initializationTcs?.TrySetResult(true);
        }

        public void OnInitializeFailed(InitializationFailureReason error)
        {
            Debug.LogWarning($"UnityIapProvider: initialize failed ({error}).");
            _initializationTcs?.TrySetResult(false);
        }

        public void OnInitializeFailed(InitializationFailureReason error, string message)
        {
            Debug.LogWarning($"UnityIapProvider: initialize failed ({error}): {message}");
            _initializationTcs?.TrySetResult(false);
        }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
        {
            string productId = args.purchasedProduct.definition.id;
            string receipt = args.purchasedProduct.receipt ?? string.Empty;

            PurchaseResult result = PurchaseResult.Succeeded(productId, receipt);
            DispatchPurchaseResult(productId, result);

            // Consumables get marked complete here; non-consumables retain their receipt via the store.
            return PurchaseProcessingResult.Complete;
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason)
        {
            string productId = product?.definition.id ?? string.Empty;
            DispatchPurchaseResult(productId, PurchaseResult.Failed(productId, MapFailure(failureReason), failureReason.ToString()));
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureDescription failureDescription)
        {
            string productId = product?.definition.id ?? failureDescription?.productId ?? string.Empty;
            string message = failureDescription?.message ?? failureDescription?.reason.ToString() ?? "Unknown purchase failure";
            DispatchPurchaseResult(productId, PurchaseResult.Failed(productId, MapFailure(failureDescription?.reason ?? PurchaseFailureReason.Unknown), message));
        }

        private void DispatchPurchaseResult(string productId, PurchaseResult result)
        {
            if (!string.IsNullOrEmpty(productId) && _pending.TryGetValue(productId, out TaskCompletionSource<PurchaseResult> tcs))
            {
                _pending.Remove(productId);
                tcs.TrySetResult(result);
            }

            OnPurchaseProcessed?.Invoke(result);
        }

        private static ProductType ToUnityProductType(PurchaseKind kind)
        {
            switch (kind)
            {
                case PurchaseKind.Consumable: return ProductType.Consumable;
                case PurchaseKind.NonConsumable: return ProductType.NonConsumable;
                default: return ProductType.NonConsumable;
            }
        }

        private static PurchaseOutcome MapFailure(PurchaseFailureReason reason)
        {
            switch (reason)
            {
                case PurchaseFailureReason.UserCancelled: return PurchaseOutcome.UserCancelled;
                case PurchaseFailureReason.DuplicateTransaction: return PurchaseOutcome.AlreadyOwned;
                case PurchaseFailureReason.ProductUnavailable: return PurchaseOutcome.ProductUnavailable;
                case PurchaseFailureReason.ExistingPurchasePending: return PurchaseOutcome.Unknown;
                case PurchaseFailureReason.PurchasingUnavailable: return PurchaseOutcome.NetworkError;
                case PurchaseFailureReason.PaymentDeclined: return PurchaseOutcome.Unknown;
                case PurchaseFailureReason.SignatureInvalid: return PurchaseOutcome.Unknown;
                default: return PurchaseOutcome.Unknown;
            }
        }
    }
}
