# Setup

## Requirements

- Unity 2022.3 LTS or newer with iOS Build Support.
- Xcode installed from the Mac App Store.
- Apple Developer Program membership for device signing and TestFlight.
- CocoaPods if your ad/IAP provider SDK requires it.
- Firebase project access for production sign-in.

## First Open

1. Open this folder in Unity Hub as a Unity project.
2. Use Unity 2022.3 LTS or newer.
3. Let Unity import packages from `Packages/manifest.json`.
4. Open `Assets/Scenes/Main.unity`.
5. Press Play. `GameBootstrap` creates the camera, board, coin, nails, UI, services, and gameplay systems at runtime.

## Required Unity Packages

The manifest already declares:

- `com.unity.inputsystem`
- `com.unity.netcode.gameobjects`
- `com.unity.services.core`
- `com.unity.services.authentication`
- `com.unity.services.lobby`
- `com.unity.services.relay`
- `com.unity.addressables`
- `com.unity.ads`
- `com.unity.purchasing`
- `com.unity.ugui`

If Unity cannot resolve a package, open Package Manager and install the same package manually, then let Unity update `Packages/packages-lock.json`.

## Firebase Sign-In Setup

The runtime contains `AuthManager`, which auto-detects the Firebase Unity SDK. If Firebase is not installed yet, it uses a local guest fallback so editor tests and iOS export keep working.

Production Firebase setup:

1. Create or open a Firebase project.
2. Add an iOS app in Firebase using the same bundle ID used by this project. The default local ID is `com.metinatilgan.pinfootball`, but production builds should pass your real ID with `-bundleId`.
3. Download `GoogleService-Info.plist` from Firebase and place it at `Assets/GoogleService-Info.plist`.
4. Import the Firebase Unity SDK package that includes `FirebaseAuth.unitypackage`.
5. In Firebase Console > Authentication > Sign-in method, enable Anonymous sign-in.
6. Reopen Unity so Firebase dependency resolution can run.
7. Press Play. The main menu auth label should show `Signed in with Firebase` instead of `Guest profile ready`.

Anonymous Firebase sign-in is suitable for a low-friction game profile. Before public launch, add account linking, such as Apple or Game Center, if users need account recovery across reinstalls or devices.

Validate the local Firebase setup from the command line:

```bash
/Applications/Unity/Unity.app/Contents/MacOS/Unity \
  -batchmode \
  -quit \
  -projectPath /Users/metinmacos/Documents/projeler/PinFootBall \
  -executeMethod PinFootball.Editor.FirebaseSetupValidator.Validate \
  -logFile /private/tmp/pinfootball-firebase-validate.log
```

This check fails until `Assets/GoogleService-Info.plist` exists, the Firebase Auth SDK is imported, the Firebase plist `BUNDLE_ID` matches Unity's iOS Bundle Identifier, and the iOS target is `15.0` or newer.

## Account Linking

`AuthManager` exposes two linking entry points so anonymous Firebase profiles survive reinstalls and device changes:

- `Task<LinkResult> LinkWithGameCenterAsync()` — fully implemented in C#. Triggers Unity's `Social.localUser.Authenticate` if Game Center is not yet authenticated, then calls `Firebase.Auth.GameCenterAuthProvider.GetCredentialAsync()` and links the resulting credential to the current Firebase user. Works on iOS device builds where Game Center is configured for the app; returns a failed `LinkResult` in the editor and on non-Apple platforms.
- `Task<LinkResult> LinkWithAppleAsync(string idToken, string rawNonce)` — wraps `OAuthProvider.GetCredential("apple.com", ...)`. Pair with the bundled iOS plugin in `Assets/Plugins/iOS/AppleSignIn/AppleSignIn.mm` plus `AppleSignInBridge.cs`; the convenience helper `AuthManager.LinkWithAppleNativeAsync()` runs the full flow (request a nonce, drive the Apple sheet, link the returned credential). The plugin generates a 32-byte raw nonce, hashes it with SHA-256, sends the hashed value to `ASAuthorizationAppleIDProvider`, and surfaces the raw nonce back to Firebase. The post-process in `IOSBuild.cs` adds `AuthenticationServices.framework` and writes a `PinFootball.entitlements` file with `com.apple.developer.applesignin = ["Default"]` so signing succeeds in TestFlight builds.

In Firebase Console > Authentication > Sign-in method, enable **Apple** and **Game Center** before shipping. Both providers must also be configured in the Apple developer account for the app's bundle ID (Sign In with Apple capability, Game Center capability).

## CI Smoke Test (Custom Token)

Firebase Unity SDK 13.10 does not expose `UseEmulator` on the C# side, so the Auth emulator is not directly reachable from Unity scripts. For automated regression coverage, use a server-issued **custom token** instead:

1. Install the Firebase Admin SDK once on the CI host (`npm install --no-save firebase-admin`).
2. Export `GOOGLE_APPLICATION_CREDENTIALS` to point at a Firebase service-account JSON file with permission to mint tokens for the Auth tenant.
3. Mint the token with the bundled helper:

   ```bash
   node Tools/mint-custom-token.js [optional-uid]
   ```

   The script writes the token to stdout with no trailing newline; pipe it directly into the env var the Unity smoke method reads.

4. Pass the token to Unity in batch mode and execute the dedicated smoke entry point:

   ```bash
   FIREBASE_AUTH_CUSTOM_TOKEN=$(node Tools/mint-custom-token.js) \
   /Applications/Unity/Unity.app/Contents/MacOS/Unity \
     -batchmode \
     -quit \
     -projectPath /Users/metinmacos/Documents/projeler/PinFootBall \
     -executeMethod PinFootball.Editor.FirebaseAuthSmokeTest.SignInWithCustomTokenFromMenu \
     -logFile /private/tmp/pinfootball-firebase-customtoken.log
   ```

   The smoke method also accepts a `-firebaseCustomToken <value>` CLI argument as an alternative to the environment variable. The smoke test signs in, asserts the returned user is **not** anonymous, then signs out. CI should also rotate the smoke user from the server side periodically.

## Auth Verification Checklist (Run Once In Editor)

Whenever the auth surface changes, do all of the following from a single open Editor session before closing Unity:

1. **Console** — confirm there are no red entries after the project finishes loading. The deprecation warnings for `UnityEngine.Social` are silenced via `#pragma`; if they reappear, the suppression was removed.
2. **PlayMode tests** — `Window > General > Test Runner`, switch to the PlayMode tab, click `Run All`. `AuthManagerSignsInWithAvailableProvider` must pass.
3. **Anonymous smoke test** — `PinFootball > Firebase > Smoke Test Anonymous Sign-In`. Sign-in succeeds, the account is deleted, the console reports the masked UID.
4. **Custom-token smoke test** — mint a token with `Tools/mint-custom-token.js`, set `FIREBASE_AUTH_CUSTOM_TOKEN`, run `PinFootball > Firebase > Smoke Test Custom Token Sign-In`. Sign-in succeeds and `IsAnonymous` is false.
5. **UI play test** — press Play in `Scenes/Main.unity`. On the main menu, verify the new `Sign Out` and `Delete Account` buttons enable only after auto sign-in completes. Sign Out flips the status label, Delete Account requires a second confirmation tap and clears the user.

If any step fails, fix the regression before closing Unity — re-running these in a separate session is significantly slower because Unity has to re-import the Library cache.

## Backend (Firebase Functions + Firestore)

Step 5 introduced a small TypeScript backend that lives at `firebase/` next to the Unity project. It exposes two callable Cloud Functions that the client invokes via `EntitlementSync`:

- `validateAppleReceipt` — receives a Unity IAP receipt, calls Apple's `verifyReceipt` (production then sandbox), writes the verified entitlement to Firestore.
- `getEntitlements` — returns the authenticated user's entitlement document so a fresh install on a new device can re-apply Remove Ads automatically.

### One-time setup

1. Install the Firebase CLI: `npm install -g firebase-tools`.
2. `cd firebase` and bind the directory to your Firebase project: `firebase use --add` — pick the project that owns Auth/Firestore/Functions. This writes the project id into `.firebaserc`.
3. Replace `REPLACE_WITH_YOUR_FIREBASE_PROJECT_ID` in `Assets/Scripts/Runtime/Backend/BackendConfig.cs` with the same project id; the client uses it to build callable function URLs.
4. In the Firebase Console enable **Firestore (Native mode)** and **Cloud Functions** if they are not already on. Functions require the Blaze (pay-as-you-go) plan; usage stays well under the free tier for this workload.
5. From `firebase/functions/`: `npm install`.

### Deploy

```bash
cd firebase
firebase deploy --only functions,firestore:rules
```

Functions deploy in the default `us-central1` region — match `BackendConfig.FunctionsRegion` if you change this. Firestore rules are kept in `firebase/firestore.rules` and lock the `entitlements/{uid}` collection so only the validated server flow can write to it.

### Local emulation (optional but recommended for iterating)

```bash
cd firebase
firebase emulators:start --only functions,firestore
```

Point the client at the emulator by temporarily changing `BackendConfig.BuildCallableUrl` to return the emulator host (`http://127.0.0.1:5001/<projectId>/us-central1/<function>`). Revert before committing.

### Security model

- Clients never write to Firestore directly — `firestore.rules` denies all client writes to `entitlements/{uid}`.
- The Cloud Function runs as an admin-privileged service account and is the only writer.
- Consumable purchases (coin packs) are stored under `entitlements/{uid}/consumables/{transactionId}` so the server can reject replay attempts before crediting them again.
- Reads are gated by the user's Firebase ID token; the rules cross-check `request.auth.uid == uid`.

## iOS Build Settings

1. Open File > Build Settings.
2. Select iOS and click Switch Platform.
3. Add `Assets/Scenes/Main.unity` to Scenes In Build if Unity has not already picked it up.
4. Open Player Settings:
   - Bundle Identifier: set your production identifier, for example `com.yourstudio.pinfootball`.
   - Target SDK: Device SDK.
   - Architecture: ARM64.
   - Scripting Backend: IL2CPP.
   - Active Input Handling: Input System Package or Both.
   - Orientation: Landscape Left/Right is recommended for the left/right goal board layout.
   - Minimum iOS Version: `15.0` or newer for current Firebase Unity SDK requirements.
5. Build to an Xcode folder.

## Command Line iOS Export

This project includes `PinFootball.Editor.IOSBuild.Build` for repeatable local Xcode export.

```bash
/Applications/Unity/Unity.app/Contents/MacOS/Unity \
  -batchmode \
  -quit \
  -projectPath /Users/metinmacos/Documents/projeler/PinFootBall \
  -buildTarget iOS \
  -executeMethod PinFootball.Editor.IOSBuild.Build \
  -bundleId com.yourstudio.pinfootball \
  -appVersion 0.1.0 \
  -buildNumber 1 \
  -outputPath Builds/iOS \
  -logFile /private/tmp/pinfootball-ios-build.log
```

Adjust absolute paths if the project is on another machine. The default export path is `Builds/iOS`. The generated project should contain `Unity-iPhone.xcodeproj` and can be checked with:

```bash
xcodebuild -list -project Builds/iOS/Unity-iPhone.xcodeproj
```

Unity Ads and Firebase Auth use CocoaPods on iOS. After export, install pods and use the workspace:

```bash
cd /Users/metinmacos/Documents/projeler/PinFootBall/Builds/iOS
pod install
```

The export script preserves existing pods, reads Firebase dependency XML files, ensures `UnityAds`, `Firebase/Core`, and `Firebase/Auth` are present when the SDK is imported, and removes Firebase Swift Package references from the generated Xcode project. This keeps Firebase on one integration path and avoids duplicate SPM/CocoaPods linkage.

For a local unsigned native compile check:

```bash
xcodebuild \
  -workspace /Users/metinmacos/Documents/projeler/PinFootBall/Builds/iOS/Unity-iPhone.xcworkspace \
  -scheme Unity-iPhone \
  -configuration Release \
  -sdk iphoneos \
  -destination generic/platform=iOS \
  -derivedDataPath /private/tmp/pinfootball-xcode-derived-workspace \
  CODE_SIGNING_ALLOWED=NO \
  build
```

Current local validation was run with Unity `2023.2.20f1`, iOS Build Support, Firebase Unity SDK `13.10.0`, CocoaPods `1.16.2`, and Xcode `26.4.1` build `17E202`. Unity export succeeded with `Errors: 0`; `pod install` installed `UnityAds`, `Firebase/Core`, and `Firebase/Auth`; the unsigned Release iPhoneOS workspace build succeeded. The remaining expected Unity warning is that Unity Services is not linked to a dashboard project ID yet.

## Automated Tests

Run the current PlayMode suite from the command line:

```bash
/Applications/Unity/Unity.app/Contents/MacOS/Unity \
  -batchmode \
  -projectPath /Users/metinmacos/Documents/projeler/PinFootBall \
  -runTests \
  -testPlatform PlayMode \
  -testResults /private/tmp/pinfootball-playmode-results.xml \
  -logFile /private/tmp/pinfootball-playmode-tests.log
```

The suite validates runtime bootstrap, main menu setup, mirrored formations, Single Player turn advance, Same Device handoff, and match-end interstitial gating.

## Multiplayer Setup

The current project contains a host-authoritative turn-based skeleton in `TurnBasedManager`.

For two-iPhone multiplayer production flow:

1. Create a Unity Gaming Services project.
2. Link the Unity project to that UGS project.
3. Enable Authentication, Lobby, and Relay.
4. Implement host room creation as Lobby + Relay allocation.
5. Implement join-by-room-code through Lobby query/join.
6. Send only turn commands and shot vectors over the network; the host validates score, turns, cosmetics, and match state.

## Ads Setup

The runtime uses `IAdProvider` and `AdManager`.

1. Keep `MockAdProvider` for editor testing.
2. Add or update a provider implementing `IAdProvider`.
3. Configure placement IDs in `AdsConfig` for:
   - match-end interstitial
   - rewarded cosmetic bonus
   - rewarded retry/bonus flow
4. Keep interstitial frequency outside active gameplay. The current runtime hook is `AdManager.ShowMatchEndInterstitial()`, called only from `GameManager` after `ScoreManager.OnGameOver`.

## IAP Setup

Use Unity IAP or a RevenueCat wrapper around the same product IDs.

Recommended products:

- remove ads
- premium coin pack
- premium nail pack
- board theme pack
- stadium/audio pack

All purchases must remain cosmetic or convenience only. No pay-to-win items and no randomized real-money lootboxes.

## TestFlight

1. Build the Xcode project from Unity or with the command line export above.
2. For command-line signing, pass your Apple team ID:

```bash
/Applications/Unity/Unity.app/Contents/MacOS/Unity \
  -batchmode \
  -quit \
  -projectPath /Users/metinmacos/Documents/projeler/PinFootBall \
  -buildTarget iOS \
  -executeMethod PinFootball.Editor.IOSBuild.Build \
  -bundleId com.yourstudio.pinfootball \
  -appVersion 0.1.0 \
  -buildNumber 1 \
  -appleTeamId YOURTEAMID \
  -outputPath Builds/iOS \
  -logFile /private/tmp/pinfootball-ios-build.log
```

3. Run `pod install` in `Builds/iOS`.
4. Open `Builds/iOS/Unity-iPhone.xcworkspace`, not the `.xcodeproj`.
5. Confirm Signing & Capabilities uses your Apple team and the same bundle ID registered in Firebase and App Store Connect.
6. Archive with Product > Archive.
7. Upload to App Store Connect.
8. Add internal testers in the TestFlight tab.

TestFlight upload requires an `Apple Distribution` signing identity and an App Store provisioning profile for the bundle ID. A local unsigned `xcodebuild` compile can pass without those, but App Store Connect upload cannot.
