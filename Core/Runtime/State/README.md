# Mutation and observation

The maintainer maintains the principle of reading detached state, checking the schema, and writing over Data with the expected version. Mutation is queued before running; StaleLocal do import causes the mutation to re-read the selected snapshot. The total step only increases within a local snapshot; import can choose a lower snapshot.

The game canceling the waiter still leaves the received mutation running in the queue. `AchievementSdk.Changed` reports commits and imports on the main thread, without a replay; shutdown stops delivering notifications. Callback errors are clearly logged, without losing other subscribers' commit results.

The maintainer collates the following error points when fixing the stream:

| Write side → read side | Error | Behaviors to keep |
|---|---|---|
| Settings → Apply/build | Same name/GUID, wrong target/schema, stale artifacts | Issue top page and block build; Apply only runs when the developer clicks |
| Apply → source/game usages | File changed after preview, read-only, write/refactor error | Report specific errors, restore source/settings; Report aggregate if rollback fails |
| Data → boot/view | Missing | Status not yet reached in memory, not automatically recorded |
| Data → boot/view | Corruption, I/O, future schema | Keep DataFailure with Data result; no reset or fake success |
| Model → boot/mutation | Progress is wrong, target/schema is different from catalog | InvalidState or MigrationRequired; do not replace snapshots |
| Game → mutations | Strange key, total sound/over target | InvalidKey/InvalidProgress before sending write |
| Import → pending mutation | Expected old version | Re-read the selected snapshot Data and then apply the absolute |
| Data commit → game | WriteFailed/ExternalChange | DataFailure; view continues to read the committed snapshot, keeping the original error |
| Game cancel → waiter | Stop waiting after receiving mutation | Canceled; Received mutations are still processed |
| Callback → other subscribers | Subscriber throws | Log the exception clearly and continue to deliver the snapshot to another subscriber |
| Reload/shutdown → observer | Old callback | Dispose subscription; do not replay reward/claim |

[Main README](../../README.md)
