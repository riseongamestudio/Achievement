# RiseOn Achievement

Achievement provides a typed local achievement catalog and an optional cloud synchronization package for Unity games.

## Contents

- [Requirements](#requirements)
- [Installation](#installation)
- [Overview](#overview)
- [Quick start](#quick-start)
- [Components](#components)
- [Change log](#change-log)
- [License](#license)

## Requirements

Use Unity 6000.7.0f1 or a later 6000.7 patch. Install Odin Inspector separately for the settings and editor tools.

## Installation

Install Core for local achievement state:

```json
{"com.riseon.achievement":"3.0.3"}
```

Install Cloud when Play Games or Game Center synchronization is needed:

```json
{"com.riseon.achievement.cloud":"4.0.4"}
```

See [Core](Core/README.md) and [Cloud](Cloud/README.md) for dependency and platform setup.

## Overview

Core owns the local catalog, progress, and persistence. Cloud observes committed progress and synchronizes it with the configured platform account.

## Quick start

Create and apply the Core catalog, add `AchievementSdk.Boot` to the boot plan, then call `UnlockAsync` or `IncrementAsync` with generated keys. Add `AchievementCloudSdk.Boot` only when Cloud is installed and platform IDs are configured.

## Components

- [Core package](Core/README.md)
- [Cloud package](Cloud/README.md)

## Change log

See the package [CHANGELOG](Core/CHANGELOG.md) and [Cloud/CHANGELOG](Cloud/CHANGELOG.md).

## License

MIT. See [LICENSE.md](LICENSE.md).
