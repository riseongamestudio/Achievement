using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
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
        internal AchievementResult Open() {
            Check(); var result = Load().Result;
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
            if (disposed) return new(new(AchievementCode.Stopped, "Load"), Array.Empty<AchievementEntry>());
            var read = DataSdk.Load(stateKey);
            if (!read.IsSuccess) return new(new(AchievementCode.DataFailure, "Load", data: read), Array.Empty<AchievementEntry>(), read.Version);
            var state = read.Code is DataCode.Missing ? new AchievementState() : read.Value;
            var failure = Validate(state);
            if (failure != null) return new(failure, Array.Empty<AchievementEntry>(), read.Version);
            return new(new(AchievementCode.Loaded, "Load", data: read), Array.AsReadOnly(definitions.Select(key => new AchievementEntry(key, state.Entries.TryGetValue(key.Id.ToString("N"), out var progress) ? progress.Steps : 0)).ToArray()), read.Version);
        }
        internal Task<AchievementResult> Mutate(AchievementKey key, long total, string operation, CancellationToken token) {
            Check();
            if (disposed) return Task.FromResult(new AchievementResult(AchievementCode.Stopped, operation));
            if (token.IsCancellationRequested) return Task.FromResult(new AchievementResult(AchievementCode.Canceled, operation));
            var definition = key == null ? null : definitions.FirstOrDefault(x => x.Id == key.Id && x.Target == key.Target && x.Schema == key.Schema);
            if (definition == null) return Task.FromResult(new AchievementResult(AchievementCode.InvalidKey, operation));
            if (total < 0 || total > definition.Target) return Task.FromResult(new AchievementResult(AchievementCode.InvalidProgress, operation, "Total steps must be between zero and target."));
            var completion = new TaskCompletionSource<AchievementResult>();
            var previous = tail; var start = new TaskCompletionSource<bool>();
            tail = Execute(this, start.Task, previous, completion, definition, total, operation);
            start.SetResult(true);
            return Wait(completion.Task, token, operation);

            static async Task Execute(AchievementSession context, Task start, Task previous, TaskCompletionSource<AchievementResult> completion, AchievementKey key, long total, string operation) {
                try {
                    await start; await previous;
                    while (!context.disposed) {
                        var read = DataSdk.Load(context.stateKey);
                        if (!read.IsSuccess) { completion.SetResult(new(AchievementCode.DataFailure, operation, data: read)); return; }
                        var state = read.Code is DataCode.Missing ? new AchievementState() : read.Value;
                        var failure = context.Validate(state);
                        if (failure != null) { completion.SetResult(failure); return; }
                        var id = key.Id.ToString("N"); var current = state.Entries.TryGetValue(id, out var value) ? value.Steps : 0;
                        if (total <= current) { completion.SetResult(new(AchievementCode.NoChange, operation, data: read)); return; }
                        state.Entries[id] = new AchievementProgress { Steps = total, Target = key.Target, Schema = key.Schema };
                        // Data captures this detached snapshot before yielding. CAS protects against imports.
                        var result = await DataSdk.SaveAsync(context.stateKey, state, read.Version);
                        if (result.Code is DataCode.StaleLocal) continue;
                        completion.SetResult(new(result.IsSuccess ? AchievementCode.CommittedLocal : AchievementCode.DataFailure, operation, data: result)); return;
                    }
                    completion.SetResult(new(AchievementCode.Stopped, operation));
                } catch (Exception error) { completion.TrySetException(error); }
            }
            static async Task<AchievementResult> Wait(Task<AchievementResult> pending, CancellationToken token, string operation) {
                if (!token.CanBeCanceled) return await pending;
                var canceled = new TaskCompletionSource<bool>();
                using (token.Register(() => canceled.TrySetResult(true))) {
                    if (await Task.WhenAny(pending, canceled.Task) != pending) {
                        // Observe accepted operation failures even when its caller stopped waiting.
                        _ = Observe(pending); return new(AchievementCode.Canceled, operation, "The accepted write remains queued.");
                    }
                    return await pending;
                }
                static async Task Observe(Task<AchievementResult> task) { try { await task; } catch (Exception error) { UnityEngine.Debug.LogException(error); } }
            }
        }
        private AchievementResult Validate(AchievementState state) {
            if (state?.Entries == null) return new(AchievementCode.InvalidState, "Load", "Achievement entries cannot be null.");
            foreach (var item in state.Entries) {
                var value = item.Value;
                if (!Guid.TryParseExact(item.Key, "N", out var id) || id == Guid.Empty || value == null || value.Target < 1 || value.Schema < 1 || value.Steps < 0 || value.Steps > value.Target) return new(AchievementCode.InvalidState, "Load", "Stored achievement progress is invalid: " + item.Key);
                var definition = definitions.FirstOrDefault(x => x.Id == id);
                if (definition != null && (definition.Target != value.Target || definition.Schema != value.Schema)) return new(AchievementCode.MigrationRequired, "Load", "Explicitly migrate stored target/schema before boot: " + definition.Name);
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