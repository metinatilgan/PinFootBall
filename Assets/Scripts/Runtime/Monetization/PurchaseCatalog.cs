namespace PinFootball.Runtime.Monetization
{
    public enum PurchaseKind
    {
        // Non-consumable: bought once, permanent (e.g. Remove Ads).
        NonConsumable,
        // Consumable: can be purchased repeatedly (coin packs).
        Consumable,
    }

    public readonly struct PurchaseProduct
    {
        public PurchaseProduct(string id, PurchaseKind kind, string displayName, string description, int coinsAwarded, decimal suggestedPriceUsd)
        {
            Id = id;
            Kind = kind;
            DisplayName = displayName;
            Description = description;
            CoinsAwarded = coinsAwarded;
            SuggestedPriceUsd = suggestedPriceUsd;
        }

        public string Id { get; }
        public PurchaseKind Kind { get; }
        public string DisplayName { get; }
        public string Description { get; }
        // Soft-currency credit applied on successful purchase (consumables only).
        public int CoinsAwarded { get; }
        // Reference price for UI placeholders; the real price string comes from the store.
        public decimal SuggestedPriceUsd { get; }
    }

    public static class PurchaseCatalog
    {
        // Product IDs use a reverse-domain convention shared with the Bundle ID so they match the
        // App Store Connect / Google Play Console catalog entries directly. Keep these in sync with
        // the store dashboards — if you rename a product on the store, change it here too.
        public const string RemoveAdsProductId = "com.metinatilgan.pinfootball.remove_ads";
        public const string CoinsSmallProductId = "com.metinatilgan.pinfootball.coins.small";
        public const string CoinsMediumProductId = "com.metinatilgan.pinfootball.coins.medium";
        public const string CoinsLargeProductId = "com.metinatilgan.pinfootball.coins.large";

        public static readonly PurchaseProduct[] Products =
        {
            new PurchaseProduct(
                RemoveAdsProductId,
                PurchaseKind.NonConsumable,
                "Remove Ads",
                "Permanently disables interstitial ads. Rewarded ads remain opt-in.",
                coinsAwarded: 0,
                suggestedPriceUsd: 2.99m),
            new PurchaseProduct(
                CoinsSmallProductId,
                PurchaseKind.Consumable,
                "Small Coin Pack",
                "500 coins to unlock skins and themes from the cosmetic catalog.",
                coinsAwarded: 500,
                suggestedPriceUsd: 0.99m),
            new PurchaseProduct(
                CoinsMediumProductId,
                PurchaseKind.Consumable,
                "Medium Coin Pack",
                "1500 coins. Best value for unlocking a complete board theme.",
                coinsAwarded: 1500,
                suggestedPriceUsd: 2.99m),
            new PurchaseProduct(
                CoinsLargeProductId,
                PurchaseKind.Consumable,
                "Large Coin Pack",
                "5000 coins. Stock up on premium skins.",
                coinsAwarded: 5000,
                suggestedPriceUsd: 9.99m),
        };

        public static bool TryGet(string productId, out PurchaseProduct product)
        {
            foreach (PurchaseProduct candidate in Products)
            {
                if (candidate.Id == productId)
                {
                    product = candidate;
                    return true;
                }
            }
            product = default;
            return false;
        }
    }
}
