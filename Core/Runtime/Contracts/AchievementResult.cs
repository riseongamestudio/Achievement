using System;
using System.Collections.Generic;
using RiseOn.Data;
namespace RiseOn.Achievement {
    public enum AchievementCode { Loaded, CommittedLocal, NoChange, NotInitialized, InvalidCatalog, InvalidKey, InvalidProgress, InvalidState, MigrationRequired, DataFailure, Canceled, Stopped }
    public sealed class AchievementResult {
        public AchievementCode Code { get; }
        public string Operation { get; }
        public string Detail { get; }
        public DataResult Data { get; }
        public bool IsSuccess => Code is AchievementCode.Loaded or AchievementCode.CommittedLocal or AchievementCode.NoChange;
        internal AchievementResult(AchievementCode code, string operation, string detail = null, DataResult data = null) { Code = code; Operation = operation; Detail = detail; Data = data; }
        public override string ToString() => $"{Code} / {Operation}: {Detail ?? Data?.ToString()}";
    }
    public sealed class AchievementSnapshot {
        public AchievementResult Result { get; }
        public IReadOnlyList<AchievementEntry> Entries { get; }
        public LocalVersion Version { get; }
        internal AchievementSnapshot(AchievementResult result, IReadOnlyList<AchievementEntry> entries, LocalVersion version = default) { Result = result; Entries = entries; Version = version; }
    }
    public sealed class AchievementChange {
        public AchievementSnapshot Snapshot { get; }
        public string Cause { get; }
        internal AchievementChange(AchievementSnapshot snapshot, string cause) { Snapshot = snapshot; Cause = cause; }
    }
}