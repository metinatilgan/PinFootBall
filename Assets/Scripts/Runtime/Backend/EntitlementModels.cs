using System;
using System.Collections.Generic;

namespace PinFootball.Runtime.Backend
{
    [Serializable]
    public class EntitlementRecord
    {
        public string productId;
        public string transactionId;
        public string originalTransactionId;
        public long purchaseDateMs;
    }

    [Serializable]
    public class EntitlementSnapshot
    {
        // productId -> entitlement record for non-consumables and the subscription product (when
        // we eventually add one). Consumables live under a separate Firestore sub-collection and
        // are not exposed here — the client trusts the local coin grant for those.
        public Dictionary<string, EntitlementRecord> Entitlements { get; set; } = new Dictionary<string, EntitlementRecord>();

        public bool HasEntitlement(string productId)
        {
            return !string.IsNullOrEmpty(productId) && Entitlements.ContainsKey(productId);
        }
    }
}
