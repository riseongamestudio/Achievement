#Contribute

Authors and reviewers read [RiseOn rules at the pinned revision tool](https://github.com/riseongamestudio/upm/blob/a7d0a0a8dcaee38136a068e6699a4168cc6dea4c/CONTRIBUTING.md), check the sandbox, and log changes in Core/CHANGELOG.md before release.

Author keeps `.cs` UTF-8 BOM + CRLF, no last newline; comment in American English. The author limits the public API to game/generated code, uses Data as the only save location and keeps the GUID via rename. The Editor uses Utils Section, Undo, DeferredSave; import/open/build only checks for artifacts, does not regenerate code or modify the game.

The tester uses the PackageSandbox copy, adds Core through `file:` and into `testables`; Run EditMode/PlayMode, compile Android/iOS and profile without Odin. The photographer's settings use batchmode on his own Win32 desktop, without opening windows on the user's desktop. Maintainer Apply catalog Achievement first, Apply Data preservation after generated assembly compile.

The publisher checks the dependency registry, correct documentationUrl tag and artifact/preservation and then performs the licensed release process. Deployers do not push/tag/release in tasks that only allow local commits.
