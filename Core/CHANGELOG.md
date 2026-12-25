# Changelog

Release documentation records the current behavior and migration facts for this version.

## [5.0.2] - 2026-12-25

- A checkout that changes line endings, which Git does on Windows, no longer makes the generated keys look edited or out of date.

## [5.0.1] - 2026-12-25

- The popup for a failed start, when chosen in the step's settings, has its own words instead of a general message.

## [5.0.0] - 2026-12-23

- **Breaking:** needs RiseOn.Bootstrap 9. What happens when the step fails is now chosen in the step's own settings on the Bootstrap page. The default is to continue, as before.

## [4.0.0] - 2026-12-23

- Settings: achievements are reordered by dragging, the key is edited in the row's title, and the rename, apply, discard and undo buttons are below the Definitions section.
- **Breaking:** `AchievementSdk.ObserveChanges(observer)` -> the `AchievementSdk.Changed` event. It works before boot and does not replay the current state: read `AchievementSdk.Load()` first.
- **Breaking:** `AchievementResult` -> `RiseOn.Core.Result<AchievementCode>`; `AchievementSnapshot.Result` -> `Code`, `IsSuccess` and `ResultError Error`; Data failures carry the Data code in `Error.VendorCode`.
- **Breaking:** `UnlockAsync` and `IncrementAsync` return `UniTask`, wait for the boot step, and canceling the token throws `OperationCanceledException`.
- `AchievementSdk.IsReady` is new.
- **Breaking:** needs RiseOn.Bootstrap 7, whose boot steps return `UniTask`.
- Move the Achievement simulation controls into a collapsed foldout at the bottom of Project Settings and remove the separate simulation menu and window.
- The menu opens Achievement directly, or as "Local" beside "Cloud".
- The link to Bootstrap is the shared one, in the same place on every settings page.

## [3.0.5] - 2026-12-20

### Added

- Add typed headless settings/create/catalog validate/preview/apply actions with Core mutation guards, stale-plan checks, owned output and staging protection, no-op detection and verified readback. Pin Core 8.0.21.

### Fixed

- Scope settings creation to SaveAssetIfDirty instead of saving unrelated dirty project assets.

## [3.0.4] - 2026-12-20

- Enabled the optional runtime Debug bridge for Debug 5.x (`[5.0.0,6.0.0)`) and aligned Settings, tests and verification profiles. Debug 3.x/4.x are unsupported.


## [3.0.3] - 2026-12-19

- Reissued for Unity 6000.7.0f1 with the reviewed UPM tooling pin.

## [3.0.2] - 2026-12-19

- Reissued the Odin 4.1 migration with the corrected release tooling pin.


## [3.0.1] - 2026-12-19

- Corrected the Odin 4.1 release tooling pin and retained the Bootstrap 6/Core 8 dependency migration.


## [3.0.0] - 2026-12-19

- Migrated the package to RiseOn Data 5, Bootstrap 6, Core 8, and Serialization 5. This is a major release with no legacy dependency aliases.
- Odin requirements and assembly constraints use only `ODIN_INSPECTOR_4_1`.

## [2.0.1] - 2026-12-12

- Translate the remaining released-section heading to English. Runtime and public APIs are unchanged.

## [2.0.0] - 2026-12-08

- Release documentation records the current behavior and migration facts for this version.

- Release documentation records the current behavior and migration facts for this version.


### Changes

- Release documentation records the current behavior and migration facts for this version.
- Release documentation records the current behavior and migration facts for this version.

## [1.0.4] - 2026-12-08

### Changes

- Release documentation records the current behavior and migration facts for this version.
- Release documentation records the current behavior and migration facts for this version.

## [1.0.3] - 2026-12-08

### Changes

- Release documentation records the current behavior and migration facts for this version.


### Changes

- Release documentation records the current behavior and migration facts for this version.
- Release documentation records the current behavior and migration facts for this version.

## [1.0.2] - 2026-12-07

### Changes

- Release documentation records the current behavior and migration facts for this version.

- Release documentation records the current behavior and migration facts for this version.

- Release documentation records the current behavior and migration facts for this version.

- Release documentation records the current behavior and migration facts for this version.
- Release documentation records the current behavior and migration facts for this version.

## [1.0.1] - 2026-12-06

### Changes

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

### Changes

- Release documentation records the current behavior and migration facts for this version.
- Release documentation records the current behavior and migration facts for this version.
- Release documentation records the current behavior and migration facts for this version.
