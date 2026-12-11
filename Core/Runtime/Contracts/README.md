# Achievement Contract

The game uses `AchievementKey` for unlocking; key target greater than 1 has type `ProgressAchievementKey` to transmit total progress. The game receives an immutable snapshot including definition and number of steps; The game checks the result before reading the entries.

Migration person edits detached version `AchievementState` via Data; Each entry has a GUID of the form N, Steps, Target and Schema. The definition eraser keeps the saved entry so it can be restored with the GUID; Orphaned entries must still be valid. The person who changes the target/schema must change the state explicitly, without any step from the platform.

The game distinguishes between `CommittedLocal`, `NoChange`, data errors and `MigrationRequired`; The game reads `Result.Data` to preserve Data's code/phase/exception. The game does not use observers as a reward command.

[Main README](../../README.md)
