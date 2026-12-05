using System;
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
            var pending = new TaskCompletionSource<CloudResult>(); var cancellation = new CancellationTokenSource();
            var task = Check(thread, pending, cancellation); while (!task.IsCompleted) yield return null;
            cancellation.Dispose(); if (task.IsFaulted) throw task.Exception.GetBaseException();
            static async Task Check(int thread, TaskCompletionSource<CloudResult> pending, CancellationTokenSource cancellation) {
                var waiter = CloudThread.Wait(pending.Task, cancellation.Token, () => new CloudResult(CloudCode.Canceled, "Wait"));
                await Task.Run(() => cancellation.Cancel()); Assert.AreEqual(CloudCode.Canceled, (await waiter).Code);
                Assert.AreEqual(thread, Environment.CurrentManagedThreadId); Assert.IsFalse(pending.Task.IsCompleted);
                pending.SetResult(new(CloudCode.Success, "Native"));
            }
        }
    }
}