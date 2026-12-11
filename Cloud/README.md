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

- Unity 6000.3.
- Licensed [Odin Inspector](https://odininspector.com).
- Achievement 2.0.0, Auth 3.0.0, Bootstrapper 4.0.2, Utils 6.1.3, Play Games 2.3.0, LitMotion 2.0.2, and Newtonsoft JSON 3.2.2.
- Apple GameKit and Core packages are required only for iOS builds.

## Installation

<!-- riseon:self-install -->
```json
{"dependencies":{"com.riseon.achievement.cloud":"3.0.2"}}
```
<!-- /riseon:self-install -->

Git: `https://github.com/riseongamestudio/Achievement.git?path=/Cloud`  
Local: `"com.riseon.achievement.cloud": "file:D:/path/to/Achievement/Cloud"`.

## Overview

Cloud keeps achievement identity in the local Achievement catalog, tracks owner and high-water acknowledgements, and retries absolute progress after interruption. It does not create a second catalog or wait for network readiness before Bootstrapper completes.

## Quick start

Apply the Achievement catalog and bindings, configure Auth and platform IDs, add `AchievementCloudSdk.Boot` to the boot plan, then call `AchievementSdk.UnlockAsync` or `IncrementAsync`.

## Components

The child READMEs cover generated bindings, catalog contracts, platform adapters, and persisted state.

## Change log

See [CHANGELOG.md](CHANGELOG.md).

## License

MIT. See [LICENSE.md](LICENSE.md).
