# Pin Football

Unity 2022 LTS iOS-ready 2D mobile football board game inspired by traditional nail-and-coin tabletop football.

This is a physics arcade game. It contains no betting, no real-money prizes, no lootboxes, no crypto, and no gambling loop.

## Current MVP

- Runtime-generated top-down wooden board, walls, left/right goals, center line, center circle, and penalty boxes.
- Single shared metallic coin with `Rigidbody2D`, `CircleCollider2D`, friction, bounce, spin, and configurable size.
- Pull-back drag shooting with trajectory line, power indicator, and haptic hooks.
- Goal detection, score limit, turn switching, same-device handoff screen, and goal celebration UI.
- Main menu with formation cycling and Single Player / Same Device match start flow.
- Formation system that generates mirrored nail/player layouts for `4-4-2`, `4-3-3`, `3-5-2`, `4-2-3-1`, `5-3-2`, and `3-4-3`.
- Easy/medium/hard AI shot controller foundation.
- Firebase-ready sign-in layer with local guest fallback for editor/test builds.
- Cosmetic catalog for coin skins, nail themes, and board themes with visual-only unlock metadata.
- Local save/progression, replay recorder hooks, dynamic crowd audio hooks, ad abstraction, and turn-based multiplayer skeleton.
- PlayMode tests covering runtime bootstrap, main menu readiness, formation mirroring, Single Player turn advance, and Same Device handoff.

## Project Layout

- `Assets/Scenes/Main.unity`: empty bootstrap scene; runtime systems are created by `GameBootstrap`.
- `Assets/Scripts/Runtime/Core`: board, bootstrap, game state, score, and turn flow.
- `Assets/Scripts/Runtime/Auth`: Firebase-ready anonymous sign-in facade and editor-safe local guest fallback.
- `Assets/Scripts/Runtime/Gameplay`: coin physics, shooting, AI, goals, trajectories, and formations.
- `Assets/Scripts/Runtime/UI`: HUD, power meter, handoff screen, and goal screen.
- `Assets/Scripts/Runtime/Systems`: cosmetics and theme models.
- `Assets/Scripts/Runtime/Progression`: save data and progression.
- `Assets/Scripts/Runtime/Monetization`: ad provider abstraction and mock provider.
- `Assets/Scripts/Runtime/Multiplayer`: host-authoritative turn-based skeleton.
- `Assets/Scripts/Runtime/Audio`: dynamic crowd audio entry point.
- `Assets/Scripts/Runtime/Replay`: highlight/replay recording foundation.
- `Assets/Scripts/Editor/IOSBuild.cs`: repeatable command line Xcode export for iOS.
- `Assets/Tests/PlayMode`: Unity PlayMode runtime flow tests.

## Packages

`Packages/manifest.json` includes Input System, Netcode for GameObjects, Unity Services Core/Auth/Lobby/Relay, Addressables, Unity Ads, Unity IAP, Cinemachine, Timeline, and uGUI.

Firebase Auth is SDK-detected at runtime. The Firebase Unity SDK is imported for iOS Auth builds; editor/test fallback remains in place so the project still runs if Firebase is unavailable.

## Local Build Status

- Unity `2023.2.20f1` with iOS Build Support imported and compiled the project.
- Unity PlayMode test suite passes: 5/5.
- Firebase Auth SDK and `Assets/GoogleService-Info.plist` are present for bundle ID `com.metinatilgan.pinfootball`.
- Command line iOS export generated `Builds/iOS/Unity-iPhone.xcodeproj`.
- CocoaPods installs `UnityAds`, `Firebase/Core`, and `Firebase/Auth`, then generates `Builds/iOS/Unity-iPhone.xcworkspace`.
- Unsigned Release `xcodebuild` workspace compilation succeeds for the `Unity-iPhone` scheme.
- Export post-processing patches Unity's generated IL2CPP symlink script, adds the Firebase plist to Xcode resources, removes Firebase Swift Package references so Firebase stays CocoaPods-based, and adds a generated 1024x1024 App Store icon.
- Unity Services still needs to be linked to a dashboard project ID before production Ads/Lobby/Relay use.
- Firebase Console must have Anonymous sign-in enabled before production sign-in.
- TestFlight upload still requires an Apple Distribution signing identity and App Store provisioning profile.

## Next Production Steps

- Replace generated placeholder sprites/audio with production assets.
- Connect `IAdProvider` to Unity Ads or AdMob.
- Enable Firebase Authentication anonymous sign-in in Firebase Console if it is not already enabled.
- Connect purchase catalog to Unity IAP or RevenueCat.
- Replace multiplayer skeleton with Lobby/Relay room-code flow and host-authoritative turn submissions.
- Configure Apple Distribution signing for TestFlight.
- Run device profiling on target iPhones before TestFlight.
