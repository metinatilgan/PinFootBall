namespace PinFootball.Runtime.Monetization
{
    // App keys come from the LevelPlay (ironSource) dashboard:
    //   Apps > [your app] > Settings > App key.
    // Each platform-specific app entry has its own App key. Leaving the value blank disables the
    // real provider and falls back to MockAdProvider, which is what we want during editor runs and
    // unconfigured device builds.
    public static class AdsConfig
    {
        public const string IosAppKey = "26552a59d";

        // Android launch is deferred. Leaving this blank keeps Android builds on MockAdProvider —
        // when the Play Store release is queued, register a new LevelPlay app entry for Android,
        // paste the App key here, and the existing provider path lights up automatically.
        public const string AndroidAppKey = "";

        // Default LevelPlay placement names. LevelPlay always has a placement called "DefaultInterstitial"
        // and "DefaultRewardedVideo" — extra placements can be created in the dashboard and routed
        // here per-feature (match-end interstitial, store rewarded, etc.). The strings must match the
        // placement names exactly as listed under Apps > [app] > Placements.
        public const string DefaultInterstitialPlacement = "DefaultInterstitial";
        public const string DefaultRewardedPlacement = "DefaultRewardedVideo";
        public const string MatchEndInterstitialPlacement = DefaultInterstitialPlacement;
        public const string StoreBonusRewardedPlacement = DefaultRewardedPlacement;

        // Optional user identifier passed to the LevelPlay SDK. We will eventually feed this from
        // AuthManager.CurrentUser.UserId so revenue reports can be sliced by Firebase user id.
        public const string DefaultUserId = "pinfootball-anonymous";
    }
}
