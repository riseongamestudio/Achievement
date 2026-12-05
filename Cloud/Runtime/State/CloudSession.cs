using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RiseOn.Auth;
using RiseOn.Data;
namespace RiseOn.Achievement.Cloud {
    internal sealed class CloudSession : IDisposable {
        private readonly ICloudPlatform platform;
        private readonly DataKey<AchievementState> stateKey;
        private readonly CloudMapping[] mappings;
        private readonly bool banner;
        private readonly Func<CloudIdentity> identity;
        private readonly Func<long, Task<CloudResult>> validate;
        private readonly Func<AchievementSnapshot> local;
        private bool ready, disposed, requested;
        private Task<CloudRetryResult> pumping;
        internal CloudRetryResult Last { get; private set; } = new(new(CloudCode.NotReady, "Retry"));
        internal CloudSession(ICloudPlatform platform, DataKey<AchievementState> stateKey, CloudMapping[] mappings, bool banner, Func<CloudIdentity> identity, Func<long, Task<CloudResult>> validate, Func<AchievementSnapshot> local = null) {
            this.platform = platform; this.stateKey = stateKey; this.mappings = mappings; this.banner = banner; this.identity = identity; this.validate = validate; this.local = local ?? AchievementSdk.Load;
        }
        internal void Ready() { if (disposed) return; ready = true; Trigger(); }
        internal void Trigger() {
            if (disposed || !ready) return; requested = true; _ = RetryObserved(this);
            static async Task RetryObserved(CloudSession context) { try { context.Last = await context.Retry(); } catch (Exception error) { context.Last = new(new(CloudCode.NativeFailure, "Retry", error: error, detail: error.Message)); UnityEngine.Debug.LogException(error); } }
        }
        internal CloudResult Gate(string operation) {
            if (disposed) return new(CloudCode.Stopped, operation);
            if (!identity().SignedIn) return new(CloudCode.NotAuthenticated, operation, identity().Platform);
            if (!ready) return new(CloudCode.NotReady, operation, identity().Platform);
            return null;
        }
        internal Task<CloudRetryResult> Retry() {
            var error = Gate("Retry"); if (error != null) return Task.FromResult(new CloudRetryResult(error));
            if (pumping != null) return pumping;
            var completion = new TaskCompletionSource<CloudRetryResult>(); pumping = completion.Task;
            _ = Run(this, completion); return completion.Task;
            static async Task Run(CloudSession context, TaskCompletionSource<CloudRetryResult> completion) {
                CloudRetryResult result;
                try {
                    do { context.requested = false; result = await Pass(context); } while (context.requested && context.Gate("Retry") == null);
                } catch (Exception error) { result = new(new(CloudCode.NativeFailure, "Retry", context.identity().Platform, error.Message, error: error)); }
                context.Last = result; context.pumping = null;
                completion.SetResult(result);
                static async Task<CloudRetryResult> Pass(CloudSession context) {
                    var captured = context.identity(); var rows = new List<CloudKeyResult>();
                    foreach (var mapping in context.mappings) {
                        // Re-read after every await: an import may have replaced the entire local snapshot.
                        var gate = context.Gate("Retry"); if (gate != null || !context.Current(captured)) return new(gate ?? new(CloudCode.StaleSession, "Retry", captured.Platform), rows.AsReadOnly());
                        var snapshot = context.local();
                        if (!snapshot.Result.IsSuccess) return new(new(CloudCode.DataFailure, "Retry", captured.Platform, snapshot.Result.ToString()), rows.AsReadOnly());
                        var entry = snapshot.Entries.FirstOrDefault(x => x.Key.Id == mapping.key);
                        if (entry == null || entry.Key.Target != mapping.target || entry.Key.Schema != mapping.schema || string.IsNullOrWhiteSpace(mapping.Id(captured.Platform)) || (captured.Platform is AuthPlatform.Android && mapping.target > int.MaxValue)) {
                            rows.Add(new(mapping.key, entry?.Steps ?? 0, 0, new(CloudCode.InvalidMapping, "Retry", captured.Platform, "Relink and Apply this core key's platform mapping."))); continue;
                        }
                        var read = DataSdk.ReadCommittedBytes(context.stateKey, snapshot.Version);
                        if (!read.IsSuccess) return new(new(CloudCode.DataFailure, "ReadReceipt", captured.Platform, read.ToString(), error: read.Error), rows.AsReadOnly());
                        var metadata = read.GetMetadata(CloudReceipt.Namespace); CloudReceipt receipt;
                        try { receipt = CloudReceipt.Decode(metadata.Bytes); }
                        catch (Exception error) { return new(new(CloudCode.DataFailure, "ReadReceipt", captured.Platform, error.Message, error: error), rows.AsReadOnly()); }
                        var id = mapping.ReceiptId(captured.Platform); var ack = receipt.acknowledged.TryGetValue(id, out var previous) ? previous : 0;
                        if (receipt.owner.Length > 0 && receipt.owner != captured.Owner) { rows.Add(new(mapping.key, entry.Steps, 0, new(CloudCode.OwnerMismatch, "Retry", captured.Platform, "Local progress belongs to a different platform owner."))); continue; }
                        if (entry.Steps <= ack || entry.Steps is 0) { rows.Add(new(mapping.key, entry.Steps, ack, new(CloudCode.NoChange, "Retry", captured.Platform))); continue; }
                        var checkedSession = await context.validate(captured.Generation);
                        if (!context.Current(captured)) return new(new(CloudCode.StaleSession, "Retry", captured.Platform), rows.AsReadOnly());
                        if (!checkedSession.IsSuccess) { rows.Add(new(mapping.key, entry.Steps, ack, checkedSession)); continue; }
                        if (receipt.owner.Length is 0) {
                            receipt.owner = captured.Owner;
                            var claimed = await DataSdk.UpdateMetadataAsync(context.stateKey, CloudReceipt.Namespace, receipt.Encode(), metadata.Version);
                            if (!claimed.IsSuccess) { rows.Add(new(mapping.key, entry.Steps, ack, new(CloudCode.DataFailure, "ClaimOwner", captured.Platform, claimed.ToString(), error: claimed.Error))); continue; }
                            if (!context.Current(captured)) return new(new(CloudCode.StaleSession, "Retry", captured.Platform), rows.AsReadOnly());
                            metadata = DataSdk.ReadCommittedBytes(context.stateKey, context.local().Version).GetMetadata(CloudReceipt.Namespace);
                        }
                        // A local import during identity validation/owner persistence invalidates this dispatch snapshot.
                        if (context.local().Version != snapshot.Version) { context.requested = true; continue; }
                        var result = await context.platform.Report(mapping, entry.Steps, context.banner);
                        if (!context.Current(captured)) return new(new(CloudCode.StaleSession, "Retry", captured.Platform), rows.AsReadOnly());
                        var stillValid = await context.validate(captured.Generation);
                        if (!context.Current(captured)) return new(new(CloudCode.StaleSession, "Retry", captured.Platform), rows.AsReadOnly());
                        if (result.IsSuccess && !stillValid.IsSuccess) result = stillValid;
                        if (result.IsSuccess) {
                            // Preserve current metadata and CAS it; never acknowledge a later local total.
                            var latest = DataSdk.ReadCommittedBytes(context.stateKey, context.local().Version);
                            if (!latest.IsSuccess) result = new(CloudCode.DataFailure, "Acknowledge", captured.Platform, latest.ToString(), error: latest.Error);
                            else {
                                var currentMetadata = latest.GetMetadata(CloudReceipt.Namespace); var current = CloudReceipt.Decode(currentMetadata.Bytes);
                                if (current.owner != captured.Owner) result = new(CloudCode.OwnerMismatch, "Acknowledge", captured.Platform);
                                else {
                                    var prefix = $"{captured.Platform}/{mapping.key:N}/";
                                    foreach (var old in current.acknowledged.Keys.Where(value => value != id && value.StartsWith(prefix, StringComparison.Ordinal)).ToArray()) current.acknowledged.Remove(old);
                                    current.acknowledged[id] = Math.Max(current.acknowledged.TryGetValue(id, out var high) ? high : 0, entry.Steps);
                                    var saved = await DataSdk.UpdateMetadataAsync(context.stateKey, CloudReceipt.Namespace, current.Encode(), currentMetadata.Version);
                                    if (!saved.IsSuccess) result = new(CloudCode.DataFailure, "Acknowledge", captured.Platform, saved.ToString(), error: saved.Error);
                                    else ack = entry.Steps;
                                }
                            }
                        }
                        var nowEntry = context.local().Entries.FirstOrDefault(x => x.Key.Id == mapping.key);
                        rows.Add(new(mapping.key, nowEntry?.Steps ?? entry.Steps, ack, result));
                    }
                    return new(new(rows.Any(x => !x.Result.IsSuccess) ? CloudCode.PartialFailure : CloudCode.Success, "Retry", captured.Platform), rows.AsReadOnly());
                }
            }
        }
        private bool Current(CloudIdentity captured) { var now = identity(); return !disposed && now.SignedIn && captured.Generation == now.Generation && captured.Owner == now.Owner; }
        internal async Task<CloudLoadResult> Load(bool force) {
            var gate = Gate("Load"); if (gate != null) return new(gate);
            var captured = identity(); var checkedSession = await validate(captured.Generation);
            if (!Current(captured)) return new(new(CloudCode.StaleSession, "Load", captured.Platform));
            if (!checkedSession.IsSuccess) return new(checkedSession);
            var loaded = await platform.Load(force);
            if (!Current(captured)) return new(new(CloudCode.StaleSession, "Load", captured.Platform));
            var rows = new List<CloudAchievement>();
            foreach (var mapping in mappings) {
                var id = mapping.Id(captured.Platform); var value = loaded.values.FirstOrDefault(x => x.Id == id);
                var missing = value == null ? (!loaded.result.IsSuccess ? loaded.result : new CloudResult(CloudCode.InvalidMapping, "Load", captured.Platform, "The platform did not return this achievement.")) : null;
                rows.Add(new(mapping.key, value ?? new NativeAchievement { Id = id, Source = captured.Platform.ToString() }, missing ?? (!loaded.result.IsSuccess ? loaded.result : null)));
            }
            var result = loaded.result;
            if (result.IsSuccess && rows.Any(row => row.DefinitionError != null || row.StateError != null || row.ImageError != null)) result = new(CloudCode.PartialFailure, "Load", captured.Platform, "Some platform achievement fields could not be loaded.");
            return new(result, rows.AsReadOnly());
        }
        internal async Task<CloudResult> Show() {
            var gate = Gate("Show"); if (gate != null) return gate;
            var captured = identity(); var checkedSession = await validate(captured.Generation);
            if (!Current(captured)) return new(CloudCode.StaleSession, "Show", captured.Platform);
            if (!checkedSession.IsSuccess) return checkedSession;
            var result = await platform.Show();
            return Current(captured) ? result : new(CloudCode.StaleSession, "Show", captured.Platform);
        }
        public void Dispose() { disposed = true; platform.Dispose(); }
    }
    internal readonly struct CloudIdentity {
        internal readonly bool SignedIn;
        internal readonly AuthPlatform Platform;
        internal readonly long Generation;
        internal readonly string Owner;
        internal CloudIdentity(bool signedIn, AuthPlatform platform, long generation, string id) { SignedIn = signedIn; Platform = platform; Generation = generation; Owner = signedIn ? CloudReceipt.Owner(platform, id) : null; }
        internal static CloudIdentity Read() { var state = AuthSdk.State; return new(state.Status is AuthStatus.SignedIn && state.Self != null, state.Platform, state.Generation, state.Self?.Id); }
    }
}