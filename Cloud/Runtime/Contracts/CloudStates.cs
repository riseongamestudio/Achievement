using System;
using System.Collections.Generic;
using RiseOn.Core;
namespace RiseOn.Achievement.Cloud {
    public enum CloudCode { Success, NoChange, Closed, NotInitialized, NotAuthenticated, NotReady, InvalidMapping, OwnerMismatch, StaleSession, DataFailure, NativeFailure, PartialFailure, Busy, Canceled, Unsupported, Stopped }
    /// <summary>An outcome that also carries what was found: the code, and the error when it failed.</summary>
    public abstract class CloudState {
        private readonly Result<CloudCode> result;
        public bool IsSuccess => result.IsSuccess;
        public CloudCode Code => result.Code;
        /// <summary>Null on success and never null on failure.</summary>
        public ResultError Error => result.Error;
        private protected CloudState(Result<CloudCode> result) { this.result = result; }
        public override string ToString() => result.ToString();
    }
    public sealed class CloudKeyState : CloudState {
        public Guid Key { get; }
        public long LocalSteps { get; }
        public long AcknowledgedSteps { get; }
        public bool Pending => LocalSteps > AcknowledgedSteps;
        internal CloudKeyState(Guid key, long local, long acknowledged, Result<CloudCode> result) : base(result) { Key = key; LocalSteps = local; AcknowledgedSteps = acknowledged; }
    }
    public sealed class CloudRetryState : CloudState {
        public IReadOnlyList<CloudKeyState> Keys { get; }
        internal CloudRetryState(Result<CloudCode> result, IReadOnlyList<CloudKeyState> keys = null) : base(result) { Keys = keys ?? Array.Empty<CloudKeyState>(); }
    }
    public sealed class CloudAchievement {
        public Guid Key { get; }
        public string PlatformId { get; }
        public string Name { get; }
        public string IncompleteDescription { get; }
        public string CompletedDescription { get; }
        public string ImageUri { get; }
        private readonly byte[] image;
        public byte[] ImageBytes => image == null ? null : (byte[])image.Clone();
        public long? Points { get; }
        public bool? Hidden { get; }
        public double? PercentComplete { get; }
        public long? TotalSteps { get; }
        public bool? Completed { get; }
        public string Source { get; }
        public DateTimeOffset ObservedAt { get; }
        public bool? IsFresh { get; }
        public Result<CloudCode> DefinitionError { get; }
        public Result<CloudCode> StateError { get; }
        public Result<CloudCode> ImageError { get; }
        internal CloudAchievement(Guid key, NativeAchievement value, Result<CloudCode> missing = null) {
            Key = key; PlatformId = value.id; Name = value.name; IncompleteDescription = value.before; CompletedDescription = value.after;
            ImageUri = value.imageUri; image = value.image == null ? null : (byte[])value.image.Clone(); Points = value.points; Hidden = value.hidden;
            PercentComplete = value.percent; TotalSteps = value.steps; Completed = value.completed; Source = value.source;
            ObservedAt = value.observedAt; IsFresh = value.fresh; DefinitionError = value.definitionError ?? missing; StateError = value.stateError ?? missing; ImageError = value.imageError;
        }
    }
    public sealed class CloudLoadState : CloudState {
        public IReadOnlyList<CloudAchievement> Achievements { get; }
        internal CloudLoadState(Result<CloudCode> result, IReadOnlyList<CloudAchievement> achievements = null) : base(result) { Achievements = achievements ?? Array.Empty<CloudAchievement>(); }
    }
    internal static class CloudResults {
        internal static Result<CloudCode> Of(CloudCode code, string operation, string message = null, string domain = null, string vendorCode = null, Exception exception = null) {
            if (code is CloudCode.Success or CloudCode.NoChange or CloudCode.Closed) return Result<CloudCode>.Success(code);
            if (string.IsNullOrWhiteSpace(message)) message = code switch {
                CloudCode.NotInitialized => "Achievement.Cloud is not open. Add AchievementCloudSdk.Boot to the boot plan and check BootstrapSdk.Report.",
                CloudCode.NotAuthenticated => "No player is signed in. Call AuthSdk.ConnectAsync.",
                CloudCode.NotReady => "Platform achievements are not ready yet.",
                CloudCode.StaleSession => "The player changed. Call again.",
                CloudCode.OwnerMismatch => "The local progress belongs to a different platform player.",
                CloudCode.PartialFailure => "Some achievements failed. Read each row.",
                CloudCode.Busy => "The same screen or request is already open.",
                CloudCode.Canceled => "The player or the platform canceled.",
                CloudCode.Stopped => "Achievement.Cloud was shut down.",
                _ => "The operation failed with " + code + "."
            };
            return Result<CloudCode>.Failure(code, new ResultError(operation, message, domain, vendorCode, exception));
        }
        // Data's own code travels as the vendor code.
        internal static Result<CloudCode> FromData(string operation, RiseOn.Data.DataCode code, ResultError data) =>
            Of(CloudCode.DataFailure, operation, data.Message, "RiseOn.Data", code.ToString(), data.Exception);
    }
}