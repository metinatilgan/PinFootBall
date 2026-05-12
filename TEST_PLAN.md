# Test Plan

## Physics

- Coin starts at center with zero gravity and stable `Rigidbody2D`.
- Coin bounces off walls, nails, and goal posts without tunneling.
- Coin gradually loses momentum and triggers turn end after stopping.
- Small, medium, large, and custom coin radius update collider, mass, visual size, and feel.

## Shooting

- Touch/click on the coin starts selection only during `PlayerTurn`.
- Drag backward shows trajectory and power meter.
- Release applies force opposite the drag direction.
- Zero-distance drag does not create unstable movement.
- Haptics fire on charge/release on device builds.

## Goals, Score, Turns

- Entering the right goal scores Team 0 correctly.
- Entering the left goal scores Team 1 correctly.
- Score HUD updates after each goal.
- Goal celebration appears and resets the coin.
- Single Player advances directly to the next playable turn without handoff.
- Same-device handoff appears between turns.
- Match ends at the configured score limit and triggers match-end ad flow.

## Formation System

- Required formations generate without overlap: `4-4-2`, `4-3-3`, `3-5-2`, `4-2-3-1`, `5-3-2`, `3-4-3`.
- Team formations are mirrored correctly.
- Nails use colliders and visual colors.
- Future custom `FormationData` assets can be mapped to runtime generation.

## AI

- Easy AI introduces angle/power mistakes.
- Medium AI aims toward goal with moderate spread.
- Hard AI uses tighter aim and bank-shot fallback.
- AI fires only on its own turn and ends turn after the coin stops.

## Multiplayer

- Host/client roles initialize in `TurnBasedManager`.
- Only the active turn owner can submit a shot command.
- Host validates turn, score, cosmetics, and match state.
- Disconnect handling returns to mode selection or pause state.
- Rematch starts with reset score, coin position, and turn owner.

## Cosmetics

- Coin skin changes only visual color/sprite/trail.
- Nail theme changes only visual color/sprite/audio/particles.
- Board theme changes only board visuals, ambience, goal effects, and UI accent.
- No cosmetic changes physics advantage except explicit user-selected coin size mode.
- Locked cosmetics persist between launches.

## Monetization

- Interstitial appears only after match end and respects remove-ads.
- Rewarded callback grants reward only on successful completion.
- Store flow never exposes random real-money lootboxes.
- IAP restore keeps remove-ads and purchased packs.

## Replay

- Replay recorder starts when a shot is released.
- Replay frames capture timestamp, position, and rotation.
- Goal replay stops after scoring and can be replayed in slow motion in later UI.

## Save System

- Selected cosmetics, coin size, stats, XP, level, unlocks, and settings persist.
- Missing save creates default profile.
- Corrupted save falls back to default profile without crash.

## Authentication

- `AuthManager` is created at runtime before the main menu is displayed.
- Without Firebase SDK installed, auth signs into a stable local guest profile for editor/test builds.
- With Firebase SDK and `GoogleService-Info.plist` installed, auth signs in through Firebase anonymous authentication.
- Main menu auth status updates for signing in, signed in, retry, and fallback states.
- Firebase bundle ID matches the iOS bundle ID used for TestFlight export.

## Performance And iOS

- Stable 60 FPS target on recent iPhones.
- Fixed timestep remains `0.016666668`.
- No allocations during repeated physics updates beyond replay capture buffer targets.
- Touch response remains below one frame of perceived latency.
- Xcode archive builds with IL2CPP ARM64.

## Automated PlayMode Suite

- `BootstrapCreatesMainMenuAndRuntimeObjects` verifies `GameBootstrap` creates the board, managers, HUD/menu, and shared coin after scene load.
- `AuthManagerSignsInWithAvailableProvider` verifies auth can produce a usable user ID through Firebase or local fallback.
- `StartMatchGeneratesMirroredElevenPlayerFormations` verifies a selected formation creates 11 nails per team and mirrors them across the board.
- `SinglePlayerAdvancesTurnsWithoutHandoff` verifies AI-side turn flow skips same-device handoff.
- `SameDeviceModeAdvancesTurnsThroughHandoff` verifies local multiplayer enters the handoff screen after a shot stops.
- `InterstitialDoesNotRequestBeforeMatchEnd` verifies ordinary goals do not request interstitials.
- `MatchEndRequestsInterstitialWithMatchEndPlacement` verifies the completed-match hook uses the match-end placement.
- `MatchEndInterstitialRespectsRemoveAds` verifies the hook is skipped when remove-ads is active.
