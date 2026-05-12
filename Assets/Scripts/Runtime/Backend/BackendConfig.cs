namespace PinFootball.Runtime.Backend
{
    public static class BackendConfig
    {
        // Firebase project id from the GoogleService-Info.plist (PROJECT_ID field). Hard-coded here
        // so the client can build callable-function URLs without parsing the plist at runtime.
        public const string FirebaseProjectId = "pinfootball-f53f6";

        // Region where the callable functions are deployed. v2 callable functions default to
        // us-central1; if you deploy to a different region change this string accordingly.
        public const string FunctionsRegion = "us-central1";

        public const string ValidateAppleReceiptFunction = "validateAppleReceipt";
        public const string GetEntitlementsFunction = "getEntitlements";

        public static string BuildCallableUrl(string functionName)
        {
            return $"https://{FunctionsRegion}-{FirebaseProjectId}.cloudfunctions.net/{functionName}";
        }

        public static bool IsConfigured => !string.IsNullOrEmpty(FirebaseProjectId) && FirebaseProjectId != "REPLACE_WITH_YOUR_FIREBASE_PROJECT_ID";
    }
}
