using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RiseOn.Core;
using RiseOn.Data;
namespace RiseOn.Achievement {
    internal sealed class AchievementSession : IDisposable {
        private readonly DataKey<AchievementState> stateKey;
        private readonly AchievementKey[] definitions;
        private readonly int thread = Thread.CurrentThread.ManagedThreadId;
        private readonly List<Observer> observers = new();
        private readonly Queue<AchievementChange> notifications = new();
        private IDisposable subscription;
        private Task tail = Task.CompletedTask;
        private bool disposed;
        private bool delivering;
        internal AchievementSession(DataKey<AchievementState> key, AchievementKey[] definitions) { stateKey = key; this.definitions = (AchievementKey[])definitions.Clone(); }
        internal Result<AchievementCode> Open() {
            Check(); var snapshot = Load();
            var result = snapshot.IsSuccess ? Result<AchievementCode>.Success(snapshot.Code) : Result<AchievementCode>.Failure(snapshot.Code, snapshot.Error);
            if (!result.IsSuccess) return result;
            subscription = DataSdk.ObserveChanges(new[] { stateKey }, change => Publish(this, new AchievementChange(Load(), change.Cause)));
            return result;

            static void Publish(AchievementSession context, AchievementChange change) {
                context.notifications.Enqueue(change); if (context.delivering) return;
                context.delivering = true;
                try {
                    while (!context.disposed && context.notifications.Count > 0) {
                        var next = context.notifications.Dequeue();
                        foreach (var observer in context.observers.ToArray()) Deliver(observer, next);
                        context.observers.RemoveAll(x => x.Disposed);
                    }
                } finally { context.delivering = false; }
            }
        }
        internal AchievementSnapshot Load() {
            Check();
            if (disposed) return new(AchievementResults.Of(AchievementCode.Stopped, "Load"), Array.Empty<AchievementEntry>());
            var read = DataSdk.Load(stateKey);
            if (!read.IsSuccess) return new(AchievementResults.FromData("Load", read.Code, read.Error), Array.Empty<AchievementEntry>(), read.Version);
            var state = read.Code is DataCode.Missing ? new AchievementState() : read.Value;
            var failure = Validate(state);
            if (failure != null) return new(failure, Array.Empty<AchievementEntry>(), read.Version);
            return new(AchievementResults.Of(AchievementCode.Loaded, "Load"), Array.AsReadOnly(definitions.Select(key => new AchievementEntry(key, state.Entries.TryGetValue(key.Id.ToString("N"), out var progress) ? progress.Steps : 0)).ToArray()), read.Version);
        }
        internal Task<Result<AchievementCode>> Mutate(AchievementKey key, long total, string operation, CancellationToken token) {
            Check();
            if (disposed) return Task.FromResult(AchievementResults.Of(AchievementCode.Stopped, operation));
            token.ThrowIfCancellationRequested();
            var definition = key == null ? null : definitions.FirstOrDefault(x => x.Id == key.Id && x.Target == key.Target && x.Schema == key.Schema);
            if (definition == null) return Task.FromResult(AchievementResults.Of(AchievementCode.InvalidKey, operation));
            if (total < 0 || total > definition.Target) return Task.FromResult(AchievementResults.Of(AchievementCode.InvalidProgress, operation, "Total steps must be between zero and target."));
            var completion = new TaskCompletionSource<Result<AchievementCode>>();
            var previous = tail; var start = new TaskCompletionSource<bool>();
            tail = Execute(this, start.Task, previous, completion, definition, total, operation);
            start.SetResult(true);
            return Wait(completion.Task, token);

            static async Task Execute(AchievementSession context, Task start, Task previous, TaskCompletionSource<Result<AchievementCode>> completion, AchievementKey key, long total, string operation) {
                try {
                    await start; await previous;
                    while (!context.disposed) {
                        var read = DataSdk.Load(context.stateKey);
                        if (!read.IsSuccess) { completion.SetResult(AchievementResults.FromData(operation, read.Code, read.Error)); return; }
                        var state = read.Code is DataCode.Missing ? new AchievementState() : read.Value;
                        var failure = context.Validate(state);
                        if (failure != null) { completion.SetResult(failure); return; }
                        var id = key.Id.ToString("N"); var current = state.Entries.TryGetValue(id, out var value) ? value.Steps : 0;
                        if (total <= current) { completion.SetResult(AchievementResults.Of(AchievementCode.NoChange, operation)); return; }
                        state.Entries[id] = new AchievementProgress { Steps = total, Target = key.Target, Schema = key.Schema };
                        // Data captures this detached snapshot before yielding. CAS protects against imports.
                        var result = await DataSdk.SaveAsync(context.stateKey, state, read.Version);
                        if (result.Code is DataCode.StaleLocal) continue;
                        completion.SetResult(result.IsSuccess ? AchievementResults.Of(AchievementCode.CommittedLocal, operation) : AchievementResults.FromData(operation, result.Code, result.Error)); return;
                    }
                    completion.SetResult(AchievementResults.Of(AchievementCode.Stopped, operation));
                } catch (Exception error) { completion.TrySetException(error); }
            }
            static async Task<Result<AchievementCode>> Wait(Task<Result<AchievementCode>> pending, CancellationToken token) {
                if (!token.CanBeCanceled) return await pending;
                var canceled = new TaskCompletionSource<bool>();
                using (token.Register(() => canceled.TrySetResult(true))) {
                    if (await Task.WhenAny(pending, canceled.Task) != pending) {
                        // The accepted write remains queued. Observe its failure even when the caller stopped waiting.
                        _ = Observe(pending); throw new OperationCanceledException(token);
                    }
                    return await pending;
                }
                static async Task Observe(Task<Result<AchievementCode>> task) { try { await task; } catch (Exception error) { UnityEngine.Debug.LogException(error); } }
            }
        }
        private Result<AchievementCode> Validate(AchievementState state) {
            if (state?.Entries == null) return AchievementResults.Of(AchievementCode.InvalidState, "Load", "Achievement entries cannot be null.");
            foreach (var item in state.Entries) {
                var value = item.Value;
                if (!Guid.TryParseExact(item.Key, "N", out var id) || id == Guid.Empty || value == null || value.Target < 1 || value.Schema < 1 || value.Steps < 0 || value.Steps > value.Target) return AchievementResults.Of(AchievementCode.InvalidState, "Load", "Stored achievement progress is invalid: " + item.Key);
                var definition = definitions.FirstOrDefault(x => x.Id == id);
                if (definition != null && (definition.Target != value.Target || definition.Schema != value.Schema)) return AchievementResults.Of(AchievementCode.MigrationRequired, "Load", "Explicitly migrate stored target/schema before boot: " + definition.Name);
            }
            return null;
        }
        internal IDisposable Observe(Action<AchievementChange> callback) {
            Check(); if (disposed) throw new ObjectDisposedException(nameof(AchievementSession));
            var observer = new Observer(callback ?? throw new ArgumentNullException(nameof(callback)), thread, observers); observers.Add(observer);
            // Add before replay, so a reentrant mutation cannot be missed by this observer.
            Deliver(observer, new AchievementChange(Load(), "Replay")); return observer;
        }
        private static void Deliver(Observer observer, AchievementChange change) {
            if (observer.Disposed) return;
            try { observer.callback(change); } catch (Exception error) { UnityEngine.Debug.LogException(error); }
        }
        public void Dispose() { Check(); disposed = true; subscription?.Dispose(); subscription = null; foreach (var observer in observers.ToArray()) observer.Dispose(); observers.Clear(); notifications.Clear(); }
        private void Check() { if (Thread.CurrentThread.ManagedThreadId != thread) throw new InvalidOperationException("Call Achievement APIs on the Unity main thread."); }
        private sealed class Observer : IDisposable {
            internal readonly Action<AchievementChange> callback;
            private readonly int thread;
            private readonly List<Observer> owner;
            internal bool Disposed { get; private set; }
            internal Observer(Action<AchievementChange> callback, int thread, List<Observer> owner) { this.callback = callback; this.thread = thread; this.owner = owner; }
            public void Dispose() { if (Thread.CurrentThread.ManagedThreadId != thread) throw new InvalidOperationException("Dispose Achievement subscriptions on the Unity main thread."); Disposed = true; owner.Remove(this); }
        }
    }
}