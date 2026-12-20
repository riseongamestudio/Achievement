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

- Unity 6000.7.0f1.
- Licensed [Odin Inspector](https://odininspector.com).
- Achievement 3.0.5, Auth 5.0.5, Bootstrap 6.0.11, Core 8.0.21, Play Games 2.3.0, LitMotion 2.0.2, and Newtonsoft JSON 3.2.2.
- Apple GameKit and Core packages are required only for iOS builds.

## Installation

<!-- riseon:self-install -->
```json
{"dependencies":{"com.riseon.achievement.cloud":"4.0.6"}}
```
<!-- /riseon:self-install -->

Git: `https://github.com/riseongamestudio/Achievement.git?path=/Cloud`  
Local: `"com.riseon.achievement.cloud": "file:D:/path/to/Achievement/Cloud"`.

## Overview

Cloud keeps achievement identity in the local Achievement catalog, tracks owner and high-water acknowledgements, and retries absolute progress after interruption. It does not create a second catalog or wait for network readiness before Bootstrap completes.

## Quick start

Apply the Achievement catalog and bindings, configure Auth and platform IDs, add `AchievementCloudSdk.Boot` to the boot plan, then call `AchievementSdk.UnlockAsync` or `IncrementAsync`.

## Components

The child READMEs cover generated bindings, catalog contracts, platform adapters, and persisted state.

## Change log

See [CHANGELOG.md](CHANGELOG.md).

## License

MIT. See [LICENSE.md](LICENSE.md).

## Before Google Play Games is set up

See [Auth setup states](https://github.com/riseongamestudio/Auth/blob/v3.1.0/README.md#before-google-play-games-is-set-up). Keep the default manifest the Google plugin creates. With no platform IDs or constant links, Tester and Marketing builds warn once and keep achievements local. Final and ordinary Unity builds remain strict. Started, partial, stale, or invalid mappings block every request. iOS uses the same identifier states while Apple SDK and entitlement checks remain mandatory. Local achievement progress is retained for later synchronization; cloud Boot completes as Degraded when platform sync is absent.

## Optional Debug commands

Install `com.riseon.debug` in `[5.0.0,6.0.0)` to enable the Achievement.Cloud panel in Editor or `DEBUG_TOOLS` builds. Debug 3.x/4.x and 6.x are unsupported. Final builds exclude the optional bridge.

## Headless authoring

Core 8.0.21 exposes typed project-local authoring actions with empty `{}` input:

- `achievement.cloud.settings.create` creates official settings when absent; existing settings are retained.
- `achievement.cloud.catalog.validate` validates the current authored draft and output ownership without writing.
- `achievement.cloud.catalog.preview` reviews settings, generated source/assembly and Unity metadata writes.
- `achievement.cloud.catalog.apply` invokes the official writer for the reviewed draft; current output returns `noOp`.

Writes require an unmodified preview, current revision and Core mutation scope outside Play mode. Settings must be unique persistent project-owned Resources assets. Modified generated source/assemblies, unknown or duplicate snapshot fields, foreign source/assembly files in the generated directory, and occupied `.staged` paths fail closed. Readback verifies every reviewed output. Temporary `.staged` files are confined beside the reviewed generated files and removed by the writer. Creating settings saves that asset only; unrelated dirty assets are retained. No action reads player saves, signs in, starts runtime SDKs, contacts native/cloud services, sends progress or edits caller scripts, Bootstrap, Data preservation, simulation or console configuration.

Cloud requires the canonical Core catalog to be applied first. Explicit IDs, constants and banner policy use the existing binding generator. If a prior key/constant or its assembly can no longer be resolved to reconstruct the old binding, reconcile it through the editor first. Core progress and receipt state are retained; this action publishes no remote configuration.
