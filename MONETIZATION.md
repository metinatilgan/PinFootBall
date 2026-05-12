# Monetization

## Policy

Pin Football is not a gambling product.

- No betting.
- No real-money prize flow.
- No lootbox gambling.
- No crypto or NFT system.
- No paid gameplay advantage.

The coin is only a physics gameplay object. Paid content is visual-only or removes ad friction.

## Free Version

- Match-end interstitial ads after completed matches only.
- Rewarded ads are opt-in.
- Rewarded ads can grant temporary cosmetics, soft currency, retry/bonus flows, or preview access to board themes.
- Ads must never interrupt an active shot or turn.

## Premium Purchases

Supported architecture:

- Remove ads.
- Premium cosmetic bundles.
- Board packs.
- Nail packs.
- Stadium/audio packs.
- Special coin packs.

The cosmetic catalog is defined in `CosmeticCatalog` and includes:

- Coin skins: classic, gold, silver, retro Turkish, neon, cyber, fire, ice, chrome.
- Nail themes: classic metal, brass, golden, neon, icy, cyber, wooden pegs, glowing arena pins.
- Board themes: classic wood, dark wood, retro coffeehouse, neon arena, stadium turf, marble, futuristic, Ottoman-inspired, street football.

## Runtime Architecture

- `IAdProvider`: provider interface for interstitial and rewarded ads.
- `AdManager`: runtime ad facade. Selects `LevelPlayAdProvider` on iOS/Android, `MockAdProvider` everywhere else.
- `GameManager`: calls `AdManager.ShowMatchEndInterstitial()` only after `ScoreManager.OnGameOver`, so interstitials stay outside active turns and use the `MatchEndInterstitial` placement.
- `IPurchaseProvider`: provider interface for In-App Purchases.
- `PurchaseManager`: runtime purchase facade. Selects `UnityIapProvider` on iOS/Android, `MockPurchaseProvider` everywhere else. Applies entitlements (Remove Ads, coin grants) when a purchase succeeds.
- `PurchaseCatalog`: typed product list shared between the runtime and the store dashboards.
- `CosmeticCatalog`: visual-only product metadata.
- `CosmeticManager`: applies selected visual cosmetics and coin size.
- `ProgressionManager` and `SaveSystem`: local unlock and profile persistence.

## In-App Purchases

`PurchaseManager` ships with these enabled products:

| Product ID | Type | Description | Suggested USD |
| --- | --- | --- | --- |
| `com.metinatilgan.pinfootball.remove_ads` | Non-consumable | Permanently disables interstitial ads (rewarded ads stay opt-in). | $2.99 |
| `com.metinatilgan.pinfootball.coins.small` | Consumable | 500 coins. | $0.99 |
| `com.metinatilgan.pinfootball.coins.medium` | Consumable | 1500 coins. | $2.99 |
| `com.metinatilgan.pinfootball.coins.large` | Consumable | 5000 coins. | $9.99 |

Subscriptions were considered and intentionally dropped from v1.0 — for a single-player + same-device casual flick game the one-time Remove Ads + consumable coin packs cover the use case without the operational overhead of receipt validation, App Store Server Notifications, grace periods, and Family Sharing rules. If usage data later justifies a Premium Pass, the architecture is ready: add a new `PurchaseKind.Subscription` enum value, list the product in `PurchaseCatalog`, and wire receipt validation through the Firebase Functions backend (step 5).

### App Store Connect setup (iOS)

1. Sign in to [App Store Connect](https://appstoreconnect.apple.com) → My Apps → PinFootball → Monetization → In-App Purchases.
2. For each row in the table above, click `+ Create`, choose the matching purchase type, and enter the exact product ID.
3. Localize the display name + description per region (App Store rejects unlocalized products).
4. Set the price tier — the suggested USD figures map roughly to Tier 1/3/3/10 in Apple's pricing matrix.
5. Add a screenshot (Apple requires one for each IAP, usually a still of the cosmetic/UI it unlocks).
6. Status should read `Ready to Submit` before a TestFlight build can sandbox-purchase it.

### Google Play setup (Android, deferred)

Android launch is deferred. When it lands, create matching managed products + a subscription in Play Console → Monetization → Products with the same IDs.

### Store UI

`StoreScreen` is a procedural overlay built by `GameBootstrap.CreateStore`, launched from the `Store` button on `MainMenuScreen`. Top of the panel shows the current coin balance, a Close button, and a status line that reports purchase / restore outcomes. The middle stack lists the four IAP products with live localized prices (sourced from `PurchaseManager.GetDisplay`) and a Buy button per row — Remove Ads switches its row label to "Owned" once acquired so the player can't repurchase. Below the IAPs sit three tabs (Coin Skins / Nail Skins / Boards) that swap the bottom items list. Each cosmetic row reports its state (Active, Tap to Equip, Unlock — Nc) and routes through `ProgressionManager.UnlockTheme` + `SelectCosmetic` on tap. `OnDataChanged` and `OnPurchaseProcessed` events refresh the panel automatically, so a successful coin pack purchase or unlock immediately re-renders coin balance and row states.

### Editor testing

`MockPurchaseProvider` runs in the Editor: every purchase succeeds instantly, non-consumables are remembered in PlayerPrefs (`MockIap.Owned.*`). This lets us exercise `AdManager.DisableAds` and coin grants without a sandbox device. Delete the PlayerPrefs keys (or call `PlayerPrefs.DeleteAll`) to reset.

### Receipt validation

Step 5 wires Firebase Functions to validate every Apple receipt server-side and persist the resulting entitlement to Firestore. The client orchestrates the loop through three pieces:

- `Assets/Scripts/Runtime/Backend/BackendConfig.cs` — Firebase project id + Cloud Functions region. **Fill `FirebaseProjectId` once** before the first device build; while it stays at `REPLACE_WITH_YOUR_FIREBASE_PROJECT_ID` the client silently skips backend calls and falls back to local-only entitlements (handy in the Editor with the Mock provider).
- `Assets/Scripts/Runtime/Backend/CallableFunctionsClient.cs` — UnityWebRequest-based caller for v2 callable functions. Pulls the Firebase ID token via reflection from `FirebaseAuth.DefaultInstance.CurrentUser.TokenAsync(false)` so this file does not need a hard reference to Firebase.Auth.
- `Assets/Scripts/Runtime/Backend/EntitlementSync.cs` — high-level facade: `UploadReceiptAsync(productId, unityReceipt)` after a real purchase and `FetchEntitlementsAsync()` after sign-in. The response feeds `ApplyEntitlements`, which currently re-runs `AdManager.DisableAds()` when the user owns `remove_ads` on the server.
- `Assets/Scripts/Runtime/Backend/EntitlementSyncManager.cs` — MonoBehaviour added by `GameBootstrap` that subscribes to `AuthManager.OnAuthChanged`; the first SignedIn event triggers `FetchEntitlementsAsync` so a fresh install on a new device immediately re-enables Remove Ads when the user is still anonymous-Firebase-linked (or Apple-linked once step 3's bridge is wired into a UI).

`PurchaseManager.HandlePurchaseProcessed` now calls `EntitlementSync.UploadReceiptAsync` on every successful purchase whose receipt is not a mock receipt. Mock receipts (Editor/MockPurchaseProvider) are detected by the `mock-receipt` prefix and skipped — they have no Apple payload to validate.

See `SETUP.md` → "Backend (Firebase Functions + Firestore)" for deployment instructions and the security model that prevents clients from forging entitlements directly into Firestore.

## Provider Integration

### LevelPlay (current default)

The project uses Unity's LevelPlay SDK (the former ironSource SDK). The old `com.unity.ads` package was removed when the ironSource direct demand network was sunset on 30 April 2026; LevelPlay is the supported successor and shares the same dashboard.

`LevelPlayAdProvider` wraps the `IronSource.Agent` API and is wired up via `AdManager`. `AdManager.CreateProvider` selects:

- `MockAdProvider` in the editor (no real impressions).
- `LevelPlayAdProvider` on iOS/Android when `AdsConfig.IosAppKey` / `AdsConfig.AndroidAppKey` are non-empty.
- `MockAdProvider` as a fallback if the app key is blank, so unconfigured device builds still run.

**Activation steps:**

1. Sign in to the LevelPlay dashboard (`platform.ironsrc.com` redirects to it). Make sure the ironSource Ads account status reads **Approved**; pending accounts can integrate but won't serve revenue-producing impressions.
2. Add one app per platform under **Apps > Add new app**. Each app entry produces its own **App key** (8–10 hex character string such as `26552a59d`).
3. Paste the App keys into `Assets/Scripts/Runtime/Monetization/AdsConfig.cs` (`IosAppKey`, `AndroidAppKey`).
4. Under **Setup > Instances** in the dashboard, ensure the default `DefaultInterstitial` and `DefaultRewardedVideo` placements exist. If you rename them, update the constants in `AdsConfig`.
5. Open Unity once after editing `Packages/manifest.json` so the package manager fetches `com.unity.services.levelplay`; the package's `IronSourceDependencies.xml` will register the iOS pod with EDM4U during the iOS build.

### App Tracking Transparency (iOS 14.5+)

`AdManager.Awake` calls `AppTrackingTransparency.RequestAsync()` before initializing the LevelPlay SDK. This brings up the system ATT prompt on first launch so the SDK can decide between IDFA-based tracking (granted) and IDFV-only fallback (denied). The native bridge lives in `Assets/Plugins/iOS/AppTracking/AppTracking.mm`; the C# wrapper is `Assets/Scripts/Runtime/Privacy/AppTrackingTransparency.cs`. On the editor and non-iOS platforms the request short-circuits to `Authorized` so nothing has to special-case it.

Apple requires the `NSUserTrackingUsageDescription` Info.plist key — without it the prompt won't show and the App Store will reject the binary. `IOSBuild.PatchInfoPlistPrivacyKeys` writes the description automatically during command-line export. Edit `TrackingUsageDescription` in `IOSBuild.cs` if marketing wants different wording.

Per Apple HIG the prompt should appear at a meaningful moment with context. The current placement (`AdManager.Awake`) shows it right after the splash, which Apple accepts for ad-supported games. If you want to delay the prompt, move the `RequestAsync` call to your tutorial completion handler and gate the LevelPlay `Initialize` call behind it.

### Test devices

LevelPlay only serves real ads in production after the account is approved. While waiting, register your physical iPhone as a test device under **Apps > [app] > Test devices** so the SDK serves filler ads end-to-end. The LevelPlay SDK also exposes a built-in test suite that can be triggered from C# via `IronSource.Agent.launchTestSuite()` once the SDK is initialised — useful for verifying placement plumbing without traveling through real demand sources.

### AdMob (alternative)

If LevelPlay coverage in your region is poor, the project can host an AdMob fallback:

1. Add the Google Mobile Ads Unity plugin.
2. Implement `AdMobProvider : IAdProvider` mirroring the listener pattern in `LevelPlayAdProvider`.
3. Update `AdManager.CreateProvider` to construct it on the appropriate platform.
4. Use test ad unit IDs until App Store review builds are ready.
5. Respect frequency caps and privacy consent requirements (ATT on iOS 14.5+, GDPR/CCPA via UMP SDK).

## Future Expansion

- Time-limited cosmetic events.
- Season progression with deterministic reward tracks.
- Direct-purchase bundles.
- Daily rewarded ad bonus.

Do not add chance-based real-money purchases unless the product policy changes and the app is reviewed under the correct legal category.
