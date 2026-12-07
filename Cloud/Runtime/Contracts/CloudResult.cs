using System;
using System.Collections.Generic;
using RiseOn.Auth;
namespace RiseOn.Achievement.Cloud {
    public enum CloudCode { Success, NoChange, Closed, NotInitialized, NotAuthenticated, NotReady, InvalidMapping, OwnerMismatch, StaleSession, DataFailure, NativeFailure, PartialFailure, Busy, Canceled, Unsupported, Stopped }
    public sealed class CloudResult {
        public CloudCode Code { get; }
        public string Operation { get; }
        public AuthPlatform Platform { get; }
        public string Detail { get; }
        public string VendorDomain { get; }
        public string VendorCode { get; }
        public Exception Error { get; }
        public bool IsSuccess => Code is CloudCode.Success or CloudCode.NoChange or CloudCode.Closed;
        internal CloudResult(CloudCode code, string operation, AuthPlatform platform = AuthPlatform.Unsupported, string detail = null, string domain = null, string vendorCode = null, Exception error = null) { Code = code; Operation = operation; Platform = platform; Detail = detail; VendorDomain = domain; VendorCode = vendorCode; Error = error; }
        public override string ToString() => $"{Code} / {Operation} / {Platform}: {Detail} {VendorDomain} {VendorCode}";
    }
    public sealed class CloudKeyResult {
        public Guid Key { get; }
        public long LocalSteps { get; }
        public long AcknowledgedSteps { get; }
        public bool Pending => LocalSteps > AcknowledgedSteps;
        public CloudResult Result { get; }
        internal CloudKeyResult(Guid key, long local, long acknowledged, CloudResult result) { Key = key; LocalSteps = local; AcknowledgedSteps = acknowledged; Result = result; }
    }
    public sealed class CloudRetryResult {
        public CloudResult Result { get; }
        public IReadOnlyList<CloudKeyResult> Keys { get; }
        internal CloudRetryResult(CloudResult result, IReadOnlyList<CloudKeyResult> keys = null) { Result = result; Keys = keys ?? Array.Empty<CloudKeyResult>(); }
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
        public CloudResult DefinitionError { get; }
        public CloudResult StateError { get; }
        public CloudResult ImageError { get; }
        internal CloudAchievement(Guid key, NativeAchievement value, CloudResult missing = null) {
            Key = key; PlatformId = value.id; Name = value.name; IncompleteDescription = value.before; CompletedDescription = value.after;
            ImageUri = value.imageUri; image = value.image == null ? null : (byte[])value.image.Clone(); Points = value.points; Hidden = value.hidden;
            PercentComplete = value.percent; TotalSteps = value.steps; Completed = value.completed; Source = value.source;
            ObservedAt = value.observedAt; IsFresh = value.fresh; DefinitionError = value.definitionError ?? missing; StateError = value.stateError ?? missing; ImageError = value.imageError;
        }
    }
    public sealed class CloudLoadResult {
        public CloudResult Result { get; }
        public IReadOnlyList<CloudAchievement> Achievements { get; }
        internal CloudLoadResult(CloudResult result, IReadOnlyList<CloudAchievement> achievements = null) { Result = result; Achievements = achievements ?? Array.Empty<CloudAchievement>(); }
    }
}