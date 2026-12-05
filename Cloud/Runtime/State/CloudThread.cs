using System;
using System.Threading;
using System.Threading.Tasks;
namespace RiseOn.Achievement.Cloud {
    internal static class CloudThread {
        private static SynchronizationContext context;
        private static int thread;
        internal static void Capture() { context = SynchronizationContext.Current ?? throw new InvalidOperationException("Achievement.Cloud requires Unity's main thread."); thread = Environment.CurrentManagedThreadId; }
        internal static void Post(Action action) { if (Environment.CurrentManagedThreadId == thread) action(); else (context ?? throw new InvalidOperationException("Achievement.Cloud has not captured Unity's main thread.")).Post(_ => action(), null); }
        internal static T Call<T>(Func<T> action) {
            if (Environment.CurrentManagedThreadId == thread) return action();
            if (context == null) throw new InvalidOperationException("Run Achievement.Cloud after Unity initializes its main thread.");
            T result = default; Exception failure = null;
            context.Send(_ => { try { result = action(); } catch (Exception error) { failure = error; } }, null);
            if (failure != null) throw failure; return result;
        }
        internal static async Task<T> Wait<T>(Task<T> pending, CancellationToken token, Func<T> canceled) {
            if (!token.CanBeCanceled) return await pending;
            var signal = new TaskCompletionSource<bool>();
            using (token.Register(() => Post(() => signal.TrySetResult(true)))) {
                if (await Task.WhenAny(pending, signal.Task) == pending) return await pending;
                _ = Observe(pending); return canceled();
            }
            static async Task Observe(Task<T> task) { try { await task; } catch (Exception error) { UnityEngine.Debug.LogException(error); } }
        }
    }
}