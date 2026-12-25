# RiseOnAchievement

For Unity programmers: `com.riseon.achievement` manages local achievements, saves their state through RiseOn Data and gives your game typed keys, so you can draw your own UI.

## Contents
- [Requirements](#requirements)
- [Installation](#installation)
- [Overview](#overview)
- [Quick start](#quick-start)
- [Rename and migration](#rename-and-migration)
- [Tools](#tools)
- [Components](#components)
- [Test](#test)
- [Change log](#change-log)
- [License](#license)

## Requirements

| Dependency | Installation | Purpose |
|---|---|---|
| Unity 6000.7.0f1 or newer | Unity Hub | Editor and builds |
| [Odin Inspector](https://odininspector.com) 4.1 | By hand from the Asset Store, before this package | Editor controls; every RiseOn package requires it |
| `com.cysharp.unitask` | Automatic, OpenUPM registry | Async API |
| `com.riseon.data` | Automatic, RiseOn registry | Saves progress and backups |
| `com.riseon.bootstrap` | Automatic, RiseOn registry | Boot steps and startup order |
| `com.riseon.core` | Automatic, RiseOn registry | Settings controls and deferred save |
| `com.riseon.serialization` | Automatic, RiseOn registry | Condition and type settings |
| `com.unity.nuget.newtonsoft-json` | Automatic, Unity registry | JSON |
| `com.riseon.debug` | Optional, add it yourself | Debug commands and panel in the Editor or with `DEBUG_TOOLS` |

## Installation

Install Odin Inspector first. Then add this to `Packages/manifest.json`. Keep the registries and packages the project already has.

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon"] },
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.cysharp", "com.annulusgames"] }
  ],
  "dependencies": {
    "com.riseon.achievement": "5.0.1"
  }
}
```
<!-- /riseon:self-install -->

Git: in Package Manager, choose **Add package from git URL** and enter `https://github.com/riseongamestudio/Achievement.git?path=/Core`. Keep the registries above: the dependencies come from them.

Local: set the dependency to a `file:` path, `"com.riseon.achievement": "file:D:/path/to/Achievement/Core"`. Keep the registries above: the dependencies come from them.

## Overview

Your game calls `AchievementSdk.UnlockAsync(key)` or `IncrementAsync(progressKey, totalSteps)`. `totalSteps` is the **total reached** so far, within 0..target; calling again with the same or a lower total does nothing. A `CommittedLocal` result means Data saved the change on this device. Both methods return `UniTask<Result<AchievementCode>>` (`RiseOn.Core`), and a call made before the boot step has finished waits for it. Canceling the token throws `OperationCanceledException`; it stops only your wait and does not withdraw a change that is already queued.

Call the API on Unity's main thread. `Load()` reads the definitions and their state, and the `Changed` event reports each later change, including Data imports. `Load()` does not start anything by itself. Check `snapshot.IsSuccess` before you draw; corruption, I/O and schema errors are in `snapshot.Error` (Data's code is `Error.VendorCode`, with domain `RiseOn.Data`).

Use `entry.Visible`: a hidden achievement without progress is not visible, and it appears after its first step. The list UI, placeholders, gameplay rules, rewards and claiming are your game's job. The event reports state; it is not a request to grant a reward. A snapshot chosen by a Data import can be lower than the previous one, and it is not merged automatically.

## Quick start
1. Open **Project Settings > RiseOn > Achievement**, click **Create settings**, add the rows `FirstWin` (target 1) and `WinTen` (target 10), then click **Apply catalog**. An empty catalog is also valid.
2. After Unity compiles, open the **Data** settings and click **Apply catalog and preservation**, so Data generates the preservation for the saved model. Data gets an `AchievementState` slot automatically; you do not declare another save key.
3. Add `AchievementSdk.Boot` to the boot plan. Bootstrap runs `DataSdk.Boot` before this step.
4. Use the typed keys that Apply generated:

```csharp
using RiseOn.Achievement;
using RiseOn.Achievement.Generated;
using UnityEngine;

public sealed class AchievementView : MonoBehaviour {
    private async void Start() {
        var unlocked = await AchievementSdk.UnlockAsync(AchievementKeys.FirstWin);      // row "FirstWin" of your catalog
        var progressed = await AchievementSdk.IncrementAsync(AchievementKeys.WinTen, 4); // row "WinTen", target 10
        if (!progressed.IsSuccess) Debug.LogError(progressed);

        // Read the state first, then subscribe. Subscribing does not replay it.
        Draw(AchievementSdk.Load());
        AchievementSdk.Changed += OnAchievements;
    }

    private void OnDestroy() => AchievementSdk.Changed -= OnAchievements;

    private void OnAchievements(AchievementChange change) => Draw(change.Snapshot);

    private void Draw(AchievementSnapshot snapshot) {
        if (!snapshot.IsSuccess) return;
        foreach (var entry in snapshot.Entries) {
            // Draw the committed state. Rewards belong to gameplay.
        }
    }
}
``` 

## Rename and migration

Rename a row in the catalog editor, then click **Preview renames > Refactor usages and apply catalog**. The tool uses the pack's Roslyn runner to check symbols in the Editor, Player and conditional branches. The definition GUID and the Data slot GUID stay the same. To undo the last applied rename in the catalog and source, click **Undo applied rename and usages** and confirm. First Apply or Discard all other catalog drafts (a rename you are still editing needs Preview and Refactor). Undoing only the settings leaves the generated files out of date, and you must apply them with the correct names.

When you delete a row, you see its usages and state before you confirm. The tool asks you to remove the usages first, and it keeps the saved data. To change a target or schema, migrate explicitly: take the `AchievementState` snapshot, keep the GUID, update `AchievementProgress.Target/Schema`, choose how to convert `Steps`, import with `DataSdk.ImportAsync`, check the result and restart. The pack returns `MigrationRequired` when the saved state does not match; it never scales or resets progress automatically.

## Tools

Open **Project Settings > RiseOn > Achievement** and expand **Simulation** at the bottom of the page. Click **Open local fixture**, then expand an achievement to **Unlock** it or **Set total** using the same local API. The fixture uses Data's Editor store at `Library/RiseOn/DataSimulation`; **Reset Achievement fixture** resets only the Achievement slot after confirmation. Simulation starts collapsed and opening the settings page does not open the fixture. While playing, use Debug's **Achievement / Inspect local achievements** panel.

If you edit the generated source or files, Issues appear at the top of the page. A build fails while the catalog is not applied or the generated files were modified. Importing, opening the page and building never generate code or edit settings by themselves. The settings page works down to a width of 300–360 px and supports Ctrl+Z and Alt+click on foldouts.

**Discard unapplied catalog edits** restores your edits to the last Apply, or to the moment the settings were created; it keeps the source and the Boot settings. To update the usages of a renamed row, run Preview and Refactor on the page before you leave it: the Apply/Discard box shown when you leave applies only the catalog and the pack's generated files. An asset created before this snapshot existed needs one Apply before Discard is available.

## Components
| Reader | Component | Purpose |
|---|---|---|
| Games | [AchievementSdk](Runtime/AchievementSdk.cs) | Boot, read, change and subscribe |
| Games and migration authors | [Contracts](Runtime/Contracts/README.md) | Typed keys, results and the JSON model |
| Maintainer | [Catalog](Runtime/Catalog/README.md) | Generated keys and Data slots |
| Maintainer | [State](Runtime/State/README.md) | Queue, versions and observers |
| Maintainer | [Generator](Generator~/README.md) | Integration with the existing source generators |
| Developer | [Editor](Editor/Settings/AchievementSettingsProvider.cs) | Settings, Apply, rename and simulation |

## Test

To run the tests, add `com.riseon.achievement` to the `testables` of a test project that has Odin, then run the EditMode and PlayMode tests in Unity Test Runner. The fault injection tests replace only the test fixture slot in the test project. Run them on a PackageSandbox copy, not on a game in development. Compile the Android and iOS players separately; a successful compile does not prove that IL2CPP and stripping work on a device.

To test a write failure, run the explicit test `RiseOn.Achievement.FaultTests.AchievementFaultTests.WriteFailureRetainsCommittedProgress` with `-testFilter` in a new Unity process. Data keeps the write error for Flush diagnostics, so this fixture ends the process after it checks that the snapshot and the file are intact.

## Change log
Before you upgrade, read the [CHANGELOG](CHANGELOG.md).

## Startup profile

For each boot profile, **Project Settings > RiseOn > Bootstrap** sets whether the step is enabled, whether it blocks or runs in the background, what runs before it, its weight, status text, failure action and slow warning time. The pack only declares `CreateDefaults()` and its required dependencies; its own settings stay in this pack.

By default, Auto starts boot once from the first scene (a scene without a profile uses Default). To start boot yourself, turn Auto off and call `BootstrapSdk.Start(BootProfiles.Gameplay)` after you apply the profile keys. Calling it again with the same profile returns the same `BootRun`, and a different profile is rejected. `await BootstrapSdk.WhenReady()` waits for the blocking steps, and `WhenReady()` on the pack's BootStep returns that step's result. You can call both before boot starts. A failed or disabled step returns its outcome; a step that is not part of the running boot throws. Read Snapshot and Report to see the background steps.

## License

For distributors: [MIT](LICENSE.md).

Renames use the shared `Core.CodeRename`, which merges symbol-bound edits from the Editor, Player and conditional branches into one preview. Check the listed paths before you refactor, and make a new preview if the set of source files or their content has changed.

The pack's settings page has a **Debug commands** section. Without Debug it offers **Install**; with an unsupported version it shows a warning and **Install supported Debug** at the top of the page. The separate module has no assets or settings page of its own, and its commands run only when you call them.

Maintainers run `tools/test-debug-module.py` at the repo root with Unity, Odin and HiddenDesk, with `--package Core --debug with` and with `--package Core --debug without`, to check the pack with and without Debug. Add `--no-odin` on a new project to check the Requirements. The script checks the Editor, Android and iOS compiles and the EditMode and PlayMode tests.

## Headless authoring

Core exposes typed project-local authoring actions with empty `{}` input:

- `achievement.settings.create` creates official settings when absent; existing settings are retained.
- `achievement.catalog.validate` validates the current authored draft and output ownership without writing.
- `achievement.catalog.preview` reviews settings, generated source/assembly and Unity metadata writes.
- `achievement.catalog.apply` invokes the official writer for the reviewed draft; current output returns `noOp`.

Writes require an unmodified preview, current revision and Core mutation scope outside Play mode. Settings must be unique persistent project-owned Resources assets. Modified generated source/assemblies, unknown or duplicate snapshot fields, foreign source/assembly files in the generated directory, and occupied `.staged` paths fail closed. Readback verifies every reviewed output. Temporary `.staged` files are confined beside the reviewed generated files and removed by the writer. Creating settings saves that asset only; unrelated dirty assets are retained. No action reads player saves, signs in, starts runtime SDKs, contacts native/cloud services, sends progress or edits caller scripts, Bootstrap, Data preservation, simulation or console configuration.

Core headless apply permits additions and visibility changes. Applied GUID/key removal or rename requires the editor refactor workflow; Data slot, target and schema changes require an explicit Data migration and are refused here. Apply Data preservation separately after generated code compiles.
