using System;
using System.Collections.Generic;
using RiseOn.Bootstrap;
using RiseOn.Core;
using RiseOn.Data;
namespace RiseOn.Achievement {
    public enum AchievementCode { Loaded, CommittedLocal, NoChange, NotInitialized, InvalidCatalog, InvalidKey, InvalidProgress, InvalidState, MigrationRequired, DataFailure, Canceled, Stopped }
    public sealed class AchievementSnapshot {
        private readonly Result<AchievementCode> result;
        public bool IsSuccess => result.IsSuccess;
        public AchievementCode Code => result.Code;
        /// <summary>Null on success and never null on failure.</summary>
        public ResultError Error => result.Error;
        public IReadOnlyList<AchievementEntry> Entries { get; }
        public LocalVersion Version { get; }
        internal AchievementSnapshot(Result<AchievementCode> result, IReadOnlyList<AchievementEntry> entries, LocalVersion version = default) { this.result = result; Entries = entries; Version = version; }
        public override string ToString() => result.ToString();
    }
    public sealed class AchievementChange {
        public AchievementSnapshot Snapshot { get; }
        public string Cause { get; }
        internal AchievementChange(AchievementSnapshot snapshot, string cause) { Snapshot = snapshot; Cause = cause; }
    }
    internal static class AchievementResults {
        internal static Result<AchievementCode> Of(AchievementCode code, string operation, string message = null) {
            if (code is AchievementCode.Loaded or AchievementCode.CommittedLocal or AchievementCode.NoChange) return Result<AchievementCode>.Success(code);
            return Result<AchievementCode>.Failure(code, new ResultError(operation, message ?? code switch {
                AchievementCode.NotInitialized => "Achievement is not open. Add AchievementSdk.Boot to the boot plan and check BootstrapSdk.Report.",
                AchievementCode.InvalidKey => "The key is not in the applied catalog. Use a generated key and Apply again.",
                AchievementCode.Stopped => "Achievement was shut down.",
                _ => "The operation failed with " + code + "."
            }));
        }
        // Data's own code travels as the vendor code.
        internal static Result<AchievementCode> FromData(string operation, DataCode code, ResultError data) =>
            Result<AchievementCode>.Failure(AchievementCode.DataFailure, new ResultError(operation, data.Message, "RiseOn.Data", code.ToString(), data.Exception));
        internal static Result<AchievementCode> NotOpen(string operation, BootResult boot) {
            if (boot?.Outcome is BootOutcome.Canceled) return Of(AchievementCode.Canceled, operation, "Achievement boot was canceled. " + boot.Reason);
            var reason = boot?.Failure?.Message ?? boot?.Reason;
            return Of(AchievementCode.NotInitialized, operation, reason == null ? null : "Achievement did not start: " + reason);
        }
    }
}