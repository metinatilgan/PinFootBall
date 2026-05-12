using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using PinFootball.Runtime.Monetization;
using UnityEngine;

namespace PinFootball.Runtime.Backend
{
    // Talks to the Firebase Functions defined in firebase/functions/src/index.ts.
    //   UploadReceiptAsync — sends a Unity IAP receipt to the validateAppleReceipt function.
    //   FetchEntitlementsAsync — pulls the current entitlement map after sign-in.
    //   ApplyEntitlements — translates the server response into local effects (Remove Ads,
    //   later: premium cosmetic unlocks).
    //
    // Receipt parsing is intentionally regex-based and tolerant: Firebase callable functions
    // return JSON, but we don't want to take a hard JSON.NET dependency for this small surface.
    public static class EntitlementSync
    {
        private static readonly CallableFunctionsClient Client = new CallableFunctionsClient();

        public static async Task<bool> UploadReceiptAsync(string productId, string unityReceipt)
        {
            if (string.IsNullOrEmpty(productId) || string.IsNullOrEmpty(unityReceipt))
                return false;
            if (!BackendConfig.IsConfigured)
            {
                Debug.LogWarning("EntitlementSync: BackendConfig.FirebaseProjectId is not set; skipping upload.");
                return false;
            }

            try
            {
                string payload = $"{{\"productId\":{JsonString(productId)},\"unityReceipt\":{JsonString(unityReceipt)}}}";
                string response = await Client.InvokeAsync(BackendConfig.ValidateAppleReceiptFunction, payload);
                EntitlementSnapshot snapshot = ParseEntitlements(response);
                ApplyEntitlements(snapshot);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"EntitlementSync: UploadReceipt for {productId} failed: {ex.GetBaseException().Message}");
                return false;
            }
        }

        public static async Task<EntitlementSnapshot> FetchEntitlementsAsync()
        {
            if (!BackendConfig.IsConfigured)
            {
                Debug.LogWarning("EntitlementSync: BackendConfig.FirebaseProjectId is not set; returning empty snapshot.");
                return new EntitlementSnapshot();
            }

            try
            {
                string response = await Client.InvokeAsync(BackendConfig.GetEntitlementsFunction, string.Empty);
                EntitlementSnapshot snapshot = ParseEntitlements(response);
                ApplyEntitlements(snapshot);
                return snapshot;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"EntitlementSync: FetchEntitlements failed: {ex.GetBaseException().Message}");
                return new EntitlementSnapshot();
            }
        }

        public static void ApplyEntitlements(EntitlementSnapshot snapshot)
        {
            if (snapshot == null) return;

            if (snapshot.HasEntitlement(PurchaseCatalog.RemoveAdsProductId))
                AdManager.Instance?.DisableAds();
        }

        // Parses the callable function response. Successful payloads look like:
        //   {"result":{"entitlements":{"com.x.remove_ads":{"productId":"...","transactionId":"..."}}}}
        // Errors throw before we get here, so we only need to handle the success shape.
        private static EntitlementSnapshot ParseEntitlements(string responseBody)
        {
            var snapshot = new EntitlementSnapshot();
            if (string.IsNullOrEmpty(responseBody)) return snapshot;

            // Extract the entitlements object via a forgiving regex. Each top-level field inside
            // the entitlements map is a product id mapped to a JSON object; we keep only the
            // productId/transactionId fields the client cares about.
            Match outer = Regex.Match(responseBody, "\"entitlements\"\\s*:\\s*\\{(?<body>.*?)\\}\\s*\\}");
            if (!outer.Success) return snapshot;

            string body = outer.Groups["body"].Value;
            MatchCollection entries = Regex.Matches(body, "\"(?<id>[^\"]+)\"\\s*:\\s*\\{(?<fields>[^\\}]*)\\}");
            foreach (Match entry in entries)
            {
                string productId = entry.Groups["id"].Value;
                string fields = entry.Groups["fields"].Value;
                var record = new EntitlementRecord { productId = productId };

                Match transactionMatch = Regex.Match(fields, "\"transactionId\"\\s*:\\s*\"(?<v>[^\"]*)\"");
                if (transactionMatch.Success) record.transactionId = transactionMatch.Groups["v"].Value;

                Match originalMatch = Regex.Match(fields, "\"originalTransactionId\"\\s*:\\s*\"(?<v>[^\"]*)\"");
                if (originalMatch.Success) record.originalTransactionId = originalMatch.Groups["v"].Value;

                Match dateMatch = Regex.Match(fields, "\"purchaseDateMs\"\\s*:\\s*(?<v>\\d+)");
                if (dateMatch.Success && long.TryParse(dateMatch.Groups["v"].Value, out long ms))
                    record.purchaseDateMs = ms;

                snapshot.Entitlements[productId] = record;
            }

            return snapshot;
        }

        private static string JsonString(string value)
        {
            if (value == null) return "null";
            var sb = new StringBuilder(value.Length + 2);
            sb.Append('"');
            foreach (char c in value)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                            sb.Append("\\u").Append(((int)c).ToString("X4"));
                        else
                            sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }
    }
}
