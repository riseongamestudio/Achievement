using System;
using RiseOn.Core;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using RiseOn.Auth;
using RiseOn.Data;
namespace RiseOn.Achievement.Cloud {
    internal sealed class CloudSession : IDisposable {
        private readonly ICloudPlatform platform;
        private readonly DataKey<AchievementState> stateKey;
        private readonly CloudMapping[] mappings;
        private readonly bool banner;
        private readonly Func<CloudIdentity> identity;
        private readonly Func<long, Task<Result<CloudCode>>> validate;
        private readonly Func<AchievementSnapshot> local;
        private bool ready, disposed, requested;
        private Task<CloudRetryState> pumping;
        internal CloudRetryState Last { get; private set; } = new(CloudResults.Of(CloudCode.NotReady, "Retry"));
        internal CloudSession(ICloudPlatform platform, DataKey<AchievementState> stateKey, CloudMapping[] mappings, bool banner, Func<CloudIdentity> identity, Func<long, Task<Result<CloudCode>>> validate, Func<AchievementSnapshot> local = null) {
            this.platform = platform; this.stateKey = stateKey; this.mappings = mappings; this.banner = banner; this.identity = identity; this.validate = validate; this.local = local ?? AchievementSdk.Load;
        }
        internal void Ready() { if (disposed) return; ready = true; Trigger(); }
        internal void Trigger() {
            if (disposed || !ready) return; requested = true; _ = RetryObserved(this);
            static async Task RetryObserved(CloudSession context) { try { context.Last = await context.Retry(); } catch (Exception error) { context.Last = new(CloudResults.Of(CloudCode.NativeFailure, "Retry", exception: error, message: error.Message)); UnityEngine.Debug.LogException(error); } }
        }
        internal Result<CloudCode> Gate(string operation) {
            if (disposed) return CloudResults.Of(CloudCode.Stopped, operation);
            if (!identity().signedIn) return CloudResults.Of(CloudCode.NotAuthenticated, operation);
            if (!ready) return CloudResults.Of(CloudCode.NotReady, operation);
            return null;
        }
        internal Task<CloudRetryState> Retry() {
            var error = Gate("Retry"); if (error != null) return Task.FromResult(new CloudRetryState(error));
            if (pumping != null) return pumping;
            var completion = new TaskCompletionSource<CloudRetryState>(); pumping = completion.Task;
            _ = Run(this, completion); return completion.Task;
            static async Task Run(CloudSession context, TaskCompletionSource<CloudRetryState> completion) {
                CloudRetryState result;
                try {
                    do { context.requested = false; result = await Pass(context); } while (context.requested && context.Gate("Retry") == null);
                } catch (Exception error) { result = new(CloudResults.Of(CloudCode.NativeFailure, "Retry", error.Message, exception: error)); }
                context.Last = result; context.pumping = null;
                completion.SetResult(result);
                static async Task<CloudRetryState> Pass(CloudSession context) {
                    var captured = context.identity(); var rows = new List<CloudKeyState>();
                    foreach (var mapping in context.mappings) {
                        // Re-read after every await: an import may have replaced the entire local snapshot.
                        var gate = context.Gate("Retry"); if (gate != null || !context.Current(captured)) return new(gate ?? CloudResults.Of(CloudCode.StaleSession, "Retry"), rows.AsReadOnly());
                        var snapshot = context.local();
                        if (!snapshot.IsSuccess) return new(CloudResults.Of(CloudCode.DataFailure, "Retry", snapshot.ToString()), rows.AsReadOnly());
                        var entry = snapshot.Entries.FirstOrDefault(x => x.Key.Id == mapping.key);
                        if (entry == null || entry.Key.Target != mapping.target || entry.Key.Schema != mapping.schema || string.IsNullOrWhiteSpace(mapping.Id(captured.platform)) || (captured.platform is AuthPlatform.Android && mapping.target > int.MaxValue)) {
                            rows.Add(new(mapping.key, entry?.Steps ?? 0, 0, CloudResults.Of(CloudCode.InvalidMapping, "Retry", "Relink and Apply this core key's platform mapping."))); continue;
                        }
                        var read = DataSdk.ReadCommittedBytes(context.stateKey, snapshot.Version);
                        if (!read.IsSuccess) return new(CloudResults.FromData("ReadReceipt", read.Code, read.Error), rows.AsReadOnly());
                        var metadata = read.GetMetadata(CloudReceipt.Namespace); CloudReceipt receipt;
                        try { receipt = CloudReceipt.Decode(metadata.Bytes); }
                        catch (Exception error) { return new(CloudResults.Of(CloudCode.DataFailure, "ReadReceipt", error.Message, exception: error), rows.AsReadOnly()); }
                        var id = mapping.ReceiptId(captured.platform); var ack = receipt.acknowledged.TryGetValue(id, out var previous) ? previous : 0;
                        if (receipt.owner.Length > 0 && receipt.owner != captured.owner) { rows.Add(new(mapping.key, entry.Steps, 0, CloudResults.Of(CloudCode.OwnerMismatch, "Retry", "Local progress belongs to a different platform owner."))); continue; }
                        if (entry.Steps <= ack || entry.Steps is 0) { rows.Add(new(mapping.key, entry.Steps, ack, CloudResults.Of(CloudCode.NoChange, "Retry"))); continue; }
                        var checkedSession = await context.validate(captured.generation);
                        if (!context.Current(captured)) return new(CloudResults.Of(CloudCode.StaleSession, "Retry"), rows.AsReadOnly());
                        if (!checkedSession.IsSuccess) { rows.Add(new(mapping.key, entry.Steps, ack, checkedSession)); continue; }
                        if (receipt.owner.Length is 0) {
                            receipt.owner = captured.owner;
                            var claimed = await DataSdk.UpdateMetadataAsync(context.stateKey, CloudReceipt.Namespace, receipt.Encode(), metadata.Version);
                            if (!claimed.IsSuccess) { rows.Add(new(mapping.key, entry.Steps, ack, CloudResults.FromData("ClaimOwner", claimed.Code, claimed.Error))); continue; }
                            if (!context.Current(captured)) return new(CloudResults.Of(CloudCode.StaleSession, "Retry"), rows.AsReadOnly());
                            metadata = DataSdk.ReadCommittedBytes(context.stateKey, context.local().Version).GetMetadata(CloudReceipt.Namespace);
                        }
                        // A local import during identity validation/owner persistence invalidates this dispatch snapshot.
                        if (context.local().Version != snapshot.Version) { context.requested = true; continue; }
                        var result = await context.platform.Report(mapping, entry.Steps, context.banner);
                        if (!context.Current(captured)) return new(CloudResults.Of(CloudCode.StaleSession, "Retry"), rows.AsReadOnly());
                        var stillValid = await context.validate(captured.generation);
                        if (!context.Current(captured)) return new(CloudResults.Of(CloudCode.StaleSession, "Retry"), rows.AsReadOnly());
                        if (result.IsSuccess && !stillValid.IsSuccess) result = stillValid;
                        if (result.IsSuccess) {
                            // Preserve current metadata and CAS it; never acknowledge a later local total.
                            var latest = DataSdk.ReadCommittedBytes(context.stateKey, context.local().Version);
                            if (!latest.IsSuccess) result = CloudResults.FromData("Acknowledge", latest.Code, latest.Error);
                            else {
                                var currentMetadata = latest.GetMetadata(CloudReceipt.Namespace); var current = CloudReceipt.Decode(currentMetadata.Bytes);
                                if (current.owner != captured.owner) result = CloudResults.Of(CloudCode.OwnerMismatch, "Acknowledge");
                                else {
                                    var prefix = $"{captured.platform}/{mapping.key:N}/";
                                    foreach (var old in current.acknowledged.Keys.Where(value => value != id && value.StartsWith(prefix, StringComparison.Ordinal)).ToArray()) current.acknowledged.Remove(old);
                                    current.acknowledged[id] = Math.Max(current.acknowledged.TryGetValue(id, out var high) ? high : 0, entry.Steps);
                                    var saved = await DataSdk.UpdateMetadataAsync(context.stateKey, CloudReceipt.Namespace, current.Encode(), currentMetadata.Version);
                                    if (!saved.IsSuccess) result = CloudResults.FromData("Acknowledge", saved.Code, saved.Error);
                                    else ack = entry.Steps;
                                }
                            }
                        }
                        var nowEntry = context.local().Entries.FirstOrDefault(x => x.Key.Id == mapping.key);
                        rows.Add(new(mapping.key, nowEntry?.Steps ?? entry.Steps, ack, result));
                    }
                    return new(CloudResults.Of(rows.Any(x => !x.IsSuccess) ? CloudCode.PartialFailure : CloudCode.Success, "Retry"), rows.AsReadOnly());
                }
            }
        }
        private bool Current(CloudIdentity captured) { var now = identity(); return !disposed && now.signedIn && captured.generation == now.generation && captured.owner == now.owner; }
        internal async Task<CloudLoadState> Load(bool force) {
            var gate = Gate("Load"); if (gate != null) return new(gate);
            var captured = identity(); var checkedSession = await validate(captured.generation);
            if (!Current(captured)) return new(CloudResults.Of(CloudCode.StaleSession, "Load"));
            if (!checkedSession.IsSuccess) return new(checkedSession);
            var loaded = await platform.Load(force);
            if (!Current(captured)) return new(CloudResults.Of(CloudCode.StaleSession, "Load"));
            var rows = new List<CloudAchievement>();
            foreach (var mapping in mappings) {
                var id = mapping.Id(captured.platform); var value = loaded.values.FirstOrDefault(x => x.id == id);
                var missing = value == null ? (!loaded.result.IsSuccess ? loaded.result : CloudResults.Of(CloudCode.InvalidMapping, "Load", "The platform did not return this achievement.")) : null;
                rows.Add(new(mapping.key, value ?? new NativeAchievement { id = id, source = captured.platform.ToString() }, missing ?? (!loaded.result.IsSuccess ? loaded.result : null)));
            }
            var result = loaded.result;
            if (result.IsSuccess && rows.Any(row => row.DefinitionError != null || row.StateError != null || row.ImageError != null)) result = CloudResults.Of(CloudCode.PartialFailure, "Load", "Some platform achievement fields could not be loaded.");
            return new(result, rows.AsReadOnly());
        }
        internal async Task<Result<CloudCode>> Show() {
            var gate = Gate("Show"); if (gate != null) return gate;
            var captured = identity(); var checkedSession = await validate(captured.generation);
            if (!Current(captured)) return CloudResults.Of(CloudCode.StaleSession, "Show");
            if (!checkedSession.IsSuccess) return checkedSession;
            var result = await platform.Show();
            return Current(captured) ? result : CloudResults.Of(CloudCode.StaleSession, "Show");
        }
        public void Dispose() { disposed = true; platform.Dispose(); }
    }
    internal readonly struct CloudIdentity {
        internal readonly bool signedIn;
        internal readonly AuthPlatform platform;
        internal readonly long generation;
        internal readonly string owner;
        internal CloudIdentity(bool signedIn, AuthPlatform platform, long generation, string id) { this.signedIn = signedIn; this.platform = platform; this.generation = generation; owner = signedIn ? CloudReceipt.Owner(platform, id) : null; }
        internal static CloudIdentity Read() { var state = AuthSdk.State; return new(state.Status is AuthStatus.SignedIn && state.Self != null, state.Platform, state.Generation, state.Self?.Id); }
    }
}