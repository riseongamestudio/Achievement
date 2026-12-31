# Changelog

Release documentation records the current behavior and migration facts for this version.

## [6.1.1] - 2027-01-01

- Editor: rows and badges of the simulated Game Center screen keep their captured strength in a Linear project with Platform 1.8.1.

## [6.1.0] - 2026-12-31

- Replace the developer achievement panel with Play Games and Game Center stand-ins populated from the current local entries. Platform owns the Editor presentation and order; remove the separate simulation order setting.

## [6.0.6] - 2026-12-28

- Editor only: the simulated achievements moved from `Library` to `UserSettings/RiseOn`, so deleting `Library` no longer loses it. It starts over once.

## [6.0.5] - 2026-12-25

- Android: the native achievements screen opens. The activity it needs was missing from builds.

## [6.0.4] - 2026-12-25

- A checkout that changes line endings, which Git does on Windows, no longer makes the generated binding look edited or out of date.

## [6.0.3] - 2026-12-25

- The popup for a failed start, when chosen in the step's settings, has its own words instead of a general message.
- Google Play Games now comes only through `com.riseon.auth`, so its version is set in one place.
- Requires `com.riseon.auth` 11.0.0, where `AuthSdk.ConnectAsync` is now `AuthSdk.SignInAsync`.

## [6.0.2] - 2026-12-24

- Fixed: a game with RiseOn.Core 9 could get an older Auth pack that does not compile with it. This version needs RiseOn.Auth 8.0.0.

## [6.0.1] - 2026-12-24

- Fixed: the player's way back from the achievements screen could count as a new visit and show an App Open ad. The pack now marks the screen before it opens.

## [6.0.0] - 2026-12-23

- **Breaking:** needs RiseOn.Bootstrap 9. What happens when the step fails is now chosen in the step's own settings on the Bootstrap page. The default is to continue, as before.

## [5.0.0] - 2026-12-23

- **Breaking:** `CloudResult` -> `RiseOn.Core.Result<CloudCode>`; `CloudKeyResult`, `CloudRetryResult`, `CloudLoadResult` -> `CloudKeyState`, `CloudRetryState`, `CloudLoadState` with `Code`, `IsSuccess` and `ResultError Error` instead of `Result`. The platform is no longer part of an outcome. `CloudAchievement.DefinitionError`, `StateError` and `ImageError` are `Result<CloudCode>`.
- **Breaking:** `RetryPendingAsync`, `LoadAsync` and `ShowAsync` return `UniTask`, wait for the boot step, and canceling the token throws `OperationCanceledException`.
- `AchievementCloudSdk.IsReady` is new.
- **Breaking:** needs the RiseOn.Auth release with `UniTask`, `Result` and the `AuthSdk.StateChanged` event.
- **Breaking:** needs RiseOn.Bootstrap 7, whose boot steps return `UniTask`.
- No App Open ad follows the achievement screen.
- The Cloud menu item is no longer separated from other packs by a line.
- The link to Bootstrap is the shared one, in the same place on every settings page.

## [4.0.6] - 2026-12-20

### Added

- Add typed headless settings/create/catalog validate/preview/apply actions with Core mutation guards, stale-plan checks, owned output and staging protection, no-op detection and verified readback. Pin Core 8.0.21.

### Fixed

- Scope settings creation to SaveAssetIfDirty instead of saving unrelated dirty project assets.
- Restore the entire Cloud authoring snapshot when the official binding writer rolls back a failed Apply.

## [4.0.5] - 2026-12-20

- Enabled the optional runtime Debug bridge for Debug 5.x (`[5.0.0,6.0.0)`) and aligned Settings, tests and verification profiles. Debug 3.x/4.x are unsupported.
- Require Achievement 3.0.4 so Core and Cloud use the same Debug compatibility contract.


## [4.0.4] - 2026-12-20

- Fixed the simulation outcome picker to use Core's ChoiceFieldUtility in Unity 6.7.

## [4.0.3] - 2026-12-19

- Reissued for Unity 6000.7.0f1 with the reviewed UPM tooling pin.

## [4.0.2] - 2026-12-19

- Reissued the Odin 4.1 migration with the corrected release tooling pin.


## [4.0.1] - 2026-12-19

- Corrected the Odin 4.1 release tooling pin and retained the Bootstrap 6/Core 8 dependency migration.


## [4.0.0] - 2026-12-19

- Migrated to Achievement 3, Auth 5, Bootstrap 6, and Core 8. Legacy Bootstrapper, Serializables, and Utils dependencies were removed.
- Odin requirements and assembly constraints use only `ODIN_INSPECTOR_4_1`.

## [3.1.1] - 2026-12-12

- Version 3.1.0 was not published to the registry; this release includes its planned Tester/Marketing and local-only behavior.

- Creating empty Cloud settings keeps Tester/Marketing builds available. Previously applied authoring, partial mappings, and stale generated bindings remain blocking.

## [3.1.0] - 2026-12-12

- Tester/Marketing can build before platform achievement mappings exist; Final stays strict. Partial/stale bindings still block. Unconfigured runtime Boot keeps local achievements available and retains their progress for later sync, without constructing a native cloud adapter.

## [3.0.2] - 2026-12-11

- Achievement.Cloud generated bindings no longer insert a linker assembly attribute, avoiding duplicates with other generators in the binding assembly.
- Consumers do not need to declare `AlwaysLinkAssembly`; remove any temporary consumer declaration after upgrading to this version.
- The EditMode fixture registers its own Data/Achievement state in a clean project instead of depending on a consumer-generated catalog.
- The linked-pack review now validates generated registration as a consumer-owned contract, with pinned cross-pack generator coverage and metadata/byte checks.

## [3.0.1] - 2026-12-09

- Release documentation records the current behavior and migration facts for this version.

## [3.0.0] - 2026-12-08

- Release documentation records the current behavior and migration facts for this version.


### Changes

- Release documentation records the current behavior and migration facts for this version.
- Release documentation records the current behavior and migration facts for this version.

## [2.0.2] - 2026-12-08

### Changes

- Release documentation records the current behavior and migration facts for this version.

- Release documentation records the current behavior and migration facts for this version.

## [2.0.1] - 2026-12-07

### Changes

- Release documentation records the current behavior and migration facts for this version.

- Release documentation records the current behavior and migration facts for this version.

- Release documentation records the current behavior and migration facts for this version.

- Release documentation records the current behavior and migration facts for this version.

- Release documentation records the current behavior and migration facts for this version.
- Release documentation records the current behavior and migration facts for this version.

## [2.0.0] - 2026-12-06

### Changes

- Release documentation records the current behavior and migration facts for this version.

- Release documentation records the current behavior and migration facts for this version.
- Release documentation records the current behavior and migration facts for this version.
- Release documentation records the current behavior and migration facts for this version.
- Release documentation records the current behavior and migration facts for this version.
- Release documentation records the current behavior and migration facts for this version.

## [1.0.0] - 2026-12-05

### Added

- Release documentation records the current behavior and migration facts for this version.
- Release documentation records the current behavior and migration facts for this version.
- Release documentation records the current behavior and migration facts for this version.
- Release documentation records the current behavior and migration facts for this version.

### Changes

- Release documentation records the current behavior and migration facts for this version.
- Release documentation records the current behavior and migration facts for this version.
- Release documentation records the current behavior and migration facts for this version.

### Changes

- Release documentation records the current behavior and migration facts for this version.
- Release documentation records the current behavior and migration facts for this version.

<!-- Registry closure rechecked after Core 3.0.3 served. -->
