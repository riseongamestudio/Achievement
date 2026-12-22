using System;
using RiseOn.Core;
using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace RiseOn.Achievement.Cloud.PlayTests {
    public sealed class CloudPlayTests {
        [UnityTest] public IEnumerator CancellationCompletesOnUnityThread() {
            CloudThread.Capture(); var thread = Environment.CurrentManagedThreadId;
            var pending = new TaskCompletionSource<Result<CloudCode>>(); var cancellation = new CancellationTokenSource();
            var task = Check(thread, pending, cancellation); while (!task.IsCompleted) yield return null;
            cancellation.Dispose(); if (task.IsFaulted) throw task.Exception.GetBaseException();
            static async Task Check(int thread, TaskCompletionSource<Result<CloudCode>> pending, CancellationTokenSource cancellation) {
                var waiter = CloudThread.Wait(pending.Task, cancellation.Token);
                await Task.Run(() => cancellation.Cancel()); try { await waiter; Assert.Fail("The wait must be canceled."); } catch (OperationCanceledException) { }
                Assert.AreEqual(thread, Environment.CurrentManagedThreadId); Assert.IsFalse(pending.Task.IsCompleted);
                pending.SetResult(CloudResults.Of(CloudCode.Success, "Native"));
            }
        }
    }
}