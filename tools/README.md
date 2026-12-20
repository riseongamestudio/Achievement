# Optional Debug verification

The `Optional Debug contracts` workflow runs a Python 3.11 stdlib contract suite
on Ubuntu for every push and pull request. It checks the authored Core and Cloud
asmdef guards, version ranges, references and dependency declarations. Mutation
controls reject missing guards, broadened ranges and platform filters. It runs
no Unity process and does not claim a compiler or consumer pass.

Run the same cheap contracts with:

```text
python -m unittest discover -s tools/tests -p test_debug_contracts.py
```

## Standalone bridge compiler preflight

Before running a fresh consumer, compile both `Runtime/Debug` source sets with
Unity 6000.7 DotNetSdk Roslyn. Use the real Unity/BCL references from the
corresponding runtime response files plus the assemblies declared by each Debug
asmdef, including Debug 5.x and Debug.Tools. Preserve the original assembly names
for friend access, write outputs outside the baseline, and retain response files,
input hashes and exit codes. No stub API or compatibility alias is needed.

This preflight checks command API compatibility; it does not prove Unity asmdef
activation, generated registration, stripping, native build or device behavior.
The release profiles below remain required when their inputs change.

## Release coverage

Use the public pinned RiseOn tooling and its official batched Unity harness.
Keep one receipt per representative profile, exact source/dependency identities,
raw assembly inventories, process exit and the compiler/import diagnostics.
An omitted required assembly is not proof that an optional assembly is absent:
check forbidden names explicitly in the raw inventory.

| Profile | Required evidence |
| --- | --- |
| Supported Debug 5.x, Odin, Core + Cloud | Editor inventory contains both Achievement Debug modules; the Final Android inventory contains both product runtimes and neither optional module. Reuse unchanged exact-input batch evidence. |
| `core-debug-absent` | One Editor-only batch with real Core dependencies and no Debug/Auth/Cloud. Require Core runtime and Editor assemblies; forbid Debug, Debug.Tools and Achievement.Debug; confirm the resolved package graph has no Debug. |
| `cloud-debug-unsupported` | One Editor-only batch with Core/Cloud and real unchanged Auth/Debug source. Change only the copied Debug manifest version to 6.0.0. Require Core/Cloud runtime and Editor assemblies plus Auth/Debug; forbid both Achievement Debug modules. This metadata fixture proves the version gate, not a future Debug 6 API. |
| No Odin | The single fresh release consumer validates the exact expected Requirements diagnostics. Do not repeat that consumer for every Debug state. Keep the separately required post-serve consumer pair. |
| Tester/native/platform acceptance | Keep the release's real BuildPlayer/native obligations and their exact candidate attribution. A symbol-injected script compile does not replace them. |

The two missing-dependency/version boundaries need only Editor compilation:
their false version/support guard is an independent AND constraint alongside
`UNITY_EDITOR || DEBUG_TOOLS`. Both asmdefs have identical platform scope and no
platform filters. The static suite checks that premise. Retain supported-profile
Final Android and real Tester evidence; do not multiply these boundaries by
Android, iOS or synthetic Tester symbols.

Changing guard declarations, optional command APIs, dependency closure or
unconditional product references invalidates the affected representative
profile. Rerun only that profile. Documentation/CI changes can reuse unchanged
product evidence after byte/source-identity comparison. Preserve test discovery,
nonzero-test and failed-run checks on every actual test operation; a compile-only
profile is never described as a passing zero-test suite.

## Retired Cartesian workflow

The former self-hosted workflow declared ten cells. Its cancelled queued runs
remain cancelled and are not passing evidence. Its duplicated broad package
suites, isolated Explicit fault case and repeated Editor/Android/iOS launches
are not required by this lean profile correction. Existing valid own-test and
native acceptance still apply.

| Historical cells | Disposition |
| --- | --- |
| Core/Cloud, supported Debug, Odin | One combined supported batch covers both; no repeated Core suite inside Cloud. |
| Core without Debug, Odin | Genuine `core-debug-absent` boundary. |
| Cloud unsupported Debug, Odin | Controlled `cloud-debug-unsupported` metadata boundary. |
| Cloud without Debug, Odin | Synthetic isolation only: current Cloud requires Auth, which requires Debug. The old script removes copied Auth Debug commands and its dependency. This is not a genuine production consumer and is not an automatic release cell. |
| Five no-Odin variants | One Requirements-only failure class, covered by the release consumer policy. |

`test-debug-module.py` and `DebugMatrixChecks.cs` remain historical diagnostic
tools. Do not run their default full matrix for a release. Their explicit Auth
isolation option and injected Tester symbols must retain their fixture labels.
`DebugMatrixChecks.Run` exits the Editor and must not be inserted into an official
shared batch. Use the existing official compile operations instead. Do not set
reserved Debug symbols or weaken a validator to make a profile pass.
