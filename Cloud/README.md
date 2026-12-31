# RiseOn Achievement.Cloud

Synchronize committed achievements from `com.riseon.achievement` with Play Games or Game Center. Gameplay calls `AchievementSdk`; Cloud observes commit/import and Auth sessions. Package `com.riseon.achievement.cloud`.

## Contents

- [Requirements](#requirements)
- [Installation](#installation)
- [Overview](#overview)
- [Quick start](#quick-start)
- [Components](#components)
- [Change log](#change-log)
- [License](#license)

## Requirements

| Dependency | Installation | Purpose |
|---|---|---|
| Unity 6000.7.0f1 or newer | Unity Hub | Editor and builds |
| [Odin Inspector](https://odininspector.com) 4.1 | By hand from the Asset Store, before this package | Editor controls; every RiseOn package requires it |
| `com.cysharp.unitask` | Automatic, OpenUPM registry | Async API |
| `com.riseon.achievement` | Automatic, RiseOn registry | Achievement catalog and progress |
| `com.riseon.auth` | Automatic, RiseOn registry | Signed-in player. Brings Google Play Games on Android |
| `com.riseon.bootstrap` | Automatic, RiseOn registry | Boot steps and startup order |
| `com.riseon.core` | Automatic, RiseOn registry | Settings pages |
| `com.riseon.platform` | Automatic, RiseOn registry | Editor system-screen host |
| `com.unity.nuget.newtonsoft-json` | Automatic, Unity registry | JSON |

Apple GameKit and Apple Core packages are needed only for iOS builds.

## Installation

Install Odin Inspector first. Then add this to `Packages/manifest.json`. Keep the registries and packages the project already has.

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon"] },
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.google", "com.cysharp", "com.annulusgames"] }
  ],
  "dependencies": {
    "com.riseon.achievement.cloud": "6.1.0"
  }
}
```
<!-- /riseon:self-install -->

Git: in Package Manager, choose **Add package from git URL** and enter `https://github.com/riseongamestudio/Achievement.git?path=/Cloud`. Keep the registries above: the dependencies come from them.

Local: set the dependency to a `file:` path, `"com.riseon.achievement.cloud": "file:D:/path/to/Achievement/Cloud"`. Keep the registries above: the dependencies come from them.

## Overview

Cloud keeps achievement identity in the local Achievement catalog, tracks owner and high-water acknowledgements, and retries absolute progress after interruption. It does not create a second catalog or wait for network readiness before Bootstrap completes.

## Quick start

Apply the Achievement catalog and bindings, configure Auth and platform IDs, add `AchievementCloudSdk.Boot` to the boot plan, then call `AchievementSdk.UnlockAsync` or `IncrementAsync`.

```csharp
using RiseOn.Achievement.Cloud;
using UnityEngine;

public sealed class AchievementButton : MonoBehaviour {
    public async void Open() {
        var shown = await AchievementCloudSdk.ShowAsync(destroyCancellationToken);   // the platform achievement screen
        if (!shown.IsSuccess) Debug.LogWarning(shown);
    }
}
```

## Components

The child READMEs cover generated bindings, catalog contracts, platform adapters, and persisted state.

## Change log

See [CHANGELOG.md](CHANGELOG.md).

## License

MIT. See [LICENSE.md](LICENSE.md).

## Before Google Play Games is set up

See [Auth setup states](https://github.com/riseongamestudio/Auth/blob/main/README.md#before-google-play-games-is-set-up). Keep the default manifest the Google plugin creates. With no platform IDs or constant links, Tester and Marketing builds warn once and keep achievements local. Final and ordinary Unity builds remain strict. Started, partial, stale, or invalid mappings block every request. iOS uses the same identifier states while Apple SDK and entitlement checks remain mandatory. Local achievement progress is retained for later synchronization; cloud Boot completes as Degraded when platform sync is absent.

## Optional Debug commands

Install `com.riseon.debug` to enable the Achievement.Cloud panel in Editor or `DEBUG_TOOLS` builds. Final builds exclude the optional bridge.

## Headless authoring

Core exposes typed project-local authoring actions with empty `{}` input:

- `achievement.cloud.settings.create` creates official settings when absent; existing settings are retained.
- `achievement.cloud.catalog.validate` validates the current authored draft and output ownership without writing.
- `achievement.cloud.catalog.preview` reviews settings, generated source/assembly and Unity metadata writes.
- `achievement.cloud.catalog.apply` invokes the official writer for the reviewed draft; current output returns `noOp`.

Writes require an unmodified preview, current revision and Core mutation scope outside Play mode. Settings must be unique persistent project-owned Resources assets. Modified generated source/assemblies, unknown or duplicate snapshot fields, foreign source/assembly files in the generated directory, and occupied `.staged` paths fail closed. Readback verifies every reviewed output. Temporary `.staged` files are confined beside the reviewed generated files and removed by the writer. Creating settings saves that asset only; unrelated dirty assets are retained. No action reads player saves, signs in, starts runtime SDKs, contacts native/cloud services, sends progress or edits caller scripts, Bootstrap, Data preservation, simulation or console configuration.

Cloud requires the canonical Core catalog to be applied first. Explicit IDs, constants and banner policy use the existing binding generator. If a prior key/constant or its assembly can no longer be resolved to reconstruct the old binding, reconcile it through the editor first. Core progress and receipt state are retained; this action publishes no remote configuration.

In Play mode, Show opens a platform achievement stand-in with the local entries. Android follows the captured white Play Games screen; iOS follows [Apple's current Game Center overlay](https://developer.apple.com/design/human-interface-guidelines/game-center). The shared Platform host owns its presentation.
