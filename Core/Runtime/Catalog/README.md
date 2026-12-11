# Catalog and Data slots

The integrator clicks Apply at Achievement to generate `AchievementKeys.g.cs` and assembly `RiseOn.Achievement.Generated` . Data source generator processes `DataSlotAttribute` , generates typed DataKey and registers Data catalog; The integrator clicks Apply in Data after compiling to update preservation.

Maintainers keep `stateGuid` when renaming rows, adding/removing definitions, or reordering. The integrator uses the generated DataKey in the Data catalog to access the snapshot; Do not add a second saved registry.

[Main README](../../README.md)
