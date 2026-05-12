using System;
using System.Threading.Tasks;
using PinFootball.Runtime.Backend;
using PinFootball.Runtime.Progression;
using UnityEngine;

namespace PinFootball.Runtime.Monetization
{
    public class PurchaseManager : MonoBehaviour
    {
        public static PurchaseManager Instance { get; private set; }

        public bool IsReady => _provider != null && _provider.IsReady;
        public string ProviderName => _provider?.GetType().Name ?? "None";

        public event Action<PurchaseResult> OnPurchaseProcessed;

        private IPurchaseProvider _provider;
        private Task _initialization;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            _provider = CreateProvider();
            _provider.OnPurchaseProcessed += HandlePurchaseProcessed;
            _initialization = _provider.InitializeAsync();
        }

        private void OnDestroy()
        {
            if (_provider != null)
                _provider.OnPurchaseProcessed -= HandlePurchaseProcessed;
            if (Instance == this)
                Instance = null;
        }

        public async Task<PurchaseResult> PurchaseAsync(string productId)
        {
            if (_provider == null)
                return PurchaseResult.Failed(productId, PurchaseOutcome.NetworkError, "No purchase provider available.");

            if (_initialization != null && !_initialization.IsCompleted)
            {
                try { await _initialization; }
                catch (Exception ex) { Debug.LogWarning($"PurchaseManager: init wait threw: {ex.GetBaseException().Message}"); }
            }

            return await _provider.PurchaseAsync(productId);
        }

        public Task RestorePurchasesAsync()
        {
            if (_provider == null)
                return Task.CompletedTask;
            return _provider.RestorePurchasesAsync();
        }

        public ProductDisplay GetDisplay(string productId)
        {
            return _provider != null
                ? _provider.GetDisplay(productId)
                : new ProductDisplay(productId, productId, string.Empty, false);
        }

        private void HandlePurchaseProcessed(PurchaseResult result)
        {
            if (result.Success)
            {
                ApplyEntitlement(result.ProductId);
                _ = UploadReceiptAsync(result);
            }

            OnPurchaseProcessed?.Invoke(result);
        }

        private static async Task UploadReceiptAsync(PurchaseResult result)
        {
            // Mock receipts (editor) start with the "mock-receipt" prefix — they have no Apple
            // payload to validate. Skip the upload but treat the local apply as authoritative.
            if (string.IsNullOrEmpty(result.Receipt) || result.Receipt.StartsWith("mock-receipt"))
                return;
            if (!BackendConfig.IsConfigured)
                return;

            try
            {
                await EntitlementSync.UploadReceiptAsync(result.ProductId, result.Receipt);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"PurchaseManager: receipt upload for {result.ProductId} threw: {ex.GetBaseException().Message}");
            }
        }

        private void ApplyEntitlement(string productId)
        {
            if (!PurchaseCatalog.TryGet(productId, out PurchaseProduct product))
                return;

            switch (productId)
            {
                case PurchaseCatalog.RemoveAdsProductId:
                    AdManager.Instance?.DisableAds();
                    break;
            }

            if (product.Kind == PurchaseKind.Consumable && product.CoinsAwarded > 0)
                ProgressionManager.Instance?.AddCoins(product.CoinsAwarded);
        }

        private static IPurchaseProvider CreateProvider()
        {
#if UNITY_EDITOR
            return new MockPurchaseProvider();
#elif UNITY_IOS || UNITY_ANDROID
            return new UnityIapProvider();
#else
            return new MockPurchaseProvider();
#endif
        }
    }
}
