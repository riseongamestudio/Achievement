using System;
using System.Collections.Generic;
using System.Linq;
using RiseOn.Data;
namespace RiseOn.Achievement {
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public static class AchievementCatalog {
        internal static AchievementKey[] Definitions { get; private set; }
        internal static DataKey<AchievementState> StateKey { get; private set; }
        // Called only by the catalog emitted when the developer presses Apply.
        public static void RegisterGenerated(DataKey<AchievementState> stateKey, AchievementKey[] definitions) {
            if (stateKey == null || definitions == null) throw new ArgumentNullException();
            if (StateKey != null && !ReferenceEquals(StateKey, stateKey)) throw new InvalidOperationException("Only one Achievement catalog may be registered.");
            if (definitions.Any(x => x == null || (x.Target > 1 && x is not ProgressAchievementKey)) || definitions.Select(x => x.Id).Distinct().Count() != definitions.Length || definitions.Select(x => x.Name).Distinct(StringComparer.Ordinal).Count() != definitions.Length) throw new InvalidOperationException("Achievement definitions must have unique GUIDs and names.");
            StateKey = stateKey; Definitions = (AchievementKey[])definitions.Clone();
        }
        internal static void Clear() { StateKey = null; Definitions = null; }
    }
}