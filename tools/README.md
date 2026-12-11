# Check the Debug module

The maintainer passes `--hiddendesk <UPM>/tools/hiddendesk/hiddendesk.ps1` from checkout/bundle tooling which has `riseon.unity_process` and `UnityLifetime.cs` . All phases, including createProject and headless, use the same lifetime management helper, separate invocation logs and hidden desktops, keeping the Licensing Client shared. Full receipt at `<output>-reports/unity-invocations/<id>/process.json`, search version at `<log>.process.json`; UPM/IPC error returns 126, timeout returns 124 and causes phase failure. The publisher updates the public pin after the tooling is released; No local commit pin, not pushed yet.

Maintainer running Python 3.11+, Unity 6000.3.19f1 with valid Android/iOS and Odin on Windows:

 ```powershell
This document records the current behavior and integration contract.
``` 

`--debug with` Modifier for Debug 3.0.1; Add `--package Cloud` to test both Core and Cloud. Cloud uses `--debug with` or `--debug unsupported`: fixture only changes Debug 3.0.1 metadata to 4.0.0 in LocalPackages to check the gate, does not declare support for Debug 4 API. Auth outside of this repo still depends on Debug and does not gate the Debug module according to the package; Cloud profile really cannot be without Debug. The person who tests the Cloud module without Debug uses `--package Cloud --debug without --auth-without-debug-fixture`: only Auth copy of Debug command directory and dependency manifest; Core Auth source remains the same. Report `auth-fixture.json` clearly states the type section. This is an out-of-scope dependency isolation fixture, not a native Auth consumer; Auth repo is not edited. Core `without` rejects dependency closure and pulls Debug.

The tester adds `--no-odin` in the new output to check that only the expected Requirements errors remain; Add `--extra-source <path>` to check packages at the same time. Script copies source to LocalPackages, keeps logs/XML/compile JSON at `<output>-reports`, each process timeout 600 seconds. Tests using HiddenDesk `-batchmode -force-d3d11` ; compile using batchmode without graphics. Script to check Editor and Android/iOS player: Debug modules are only available in Editor when major is correct; The default player does not have DEBUG_TOOLS so it does not contain modules.

The CI operator provides runner `self-hosted, Windows, riseon-unity` , `RISEON_UNITY` , `RISEON_ODIN_SOURCE` , `RISEON_HIDDENDESK` , `RISEON_SOURCE_ROOT` (close the RiseOn repo to the correct revision to be checked). Workflow checks Core presence/absence, Cloud with real Debug, Cloud without Debug with fixture Auth and Cloud major gate, and two Odin profiles. The workflow configuration does not prove that the GitHub job has run. The consumer registry needs to be checked separately after the new version is served. Tests managed does not replace native or listen/sync evidence on the device.

Please check `--phase compile --debug-tools` to confirm Debug modules are present in Android/iOS player when DEBUG_TOOLS is enabled and Debug major is correct; Missing/wrong major will still be disqualified.

The tester keeps a separate skip for Achievement fault explicit (runs a separate process) and nine cases of Data.Cloud native Apple wire need separate device evidence. The parser only accepts listed skips with 0 failed/inconclusive and at least one test passed, even if Unity/NUnit attaches the total state `Skipped:Ignored` ; Another skip causes the job to fail. The details are in XML and `.summary.json` , excluding native skip as checked.

Profile `--debug-tools` is a CompilePlayerScripts fixture with the correct set of Tester symbols inserted into the compiler by DebugBuild.BuildPlayer(Tester): DEBUG_BUILD_TESTER, DEBUG_TOOLS, DEBUG_REQUEST_ADAPTER. Do not set DEBUG_TOOLS alone because that is an invalid combination with Debug. Fixture does not call native build or bypass the build adapter's validator; Don't consider it a native BuildPlayer/IL2CPP check.

Tester adds `--graphics` if Unity headless crashes on exit: test phases run D3D11 on HiddenDesk, do not bring the window to the user's desktop. CI with Odin uses this mode; No, Odin will still check the Requirements using non-graphical batchmode. An exit crash still causes the job to fail, but does not change to a pass because there is a report.
