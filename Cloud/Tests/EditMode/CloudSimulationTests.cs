using System;
using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Achievement;
using RiseOn.Achievement.Cloud.Editor;
using RiseOn.Auth;
using RiseOn.Data;
using RiseOn.Data.TestSupport;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using UnityEditor;
using System.Reflection;
using RiseOn.Bootstrap;
namespace RiseOn.Achievement.Cloud.Tests {
    public sealed class CloudSimulationTests {
        [TestCase(BuildTarget.StandaloneWindows64)] [TestCase(BuildTarget.WebGL)]
        public void UnsupportedTargetDoesNotRequireNativeMappingsOrBlockPrebuild(BuildTarget target) {
            Assert.That(CloudArtifacts.Issues(target).Any(value => value.Blocking), Is.False);
        }
        [InitializeOnLoadMethod] private static void ConfigureTestBoot() {
            if (SessionState.GetBool("AchievementCloud.IsolatedSimulation", false)) typeof(BootstrapSdk).GetField("testMarker", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, (Func<bool>)(() => true));
        }
        [UnityTest] public IEnumerator AuthAndLocalFixtureDriveSimulation() {
            SessionState.SetBool("AchievementCloud.IsolatedSimulation", true);
            ConfigureTestBoot(); // Play mode may start without a domain reload.
            yield return new EnterPlayMode();
            var task = Check(); while (!task.IsCompleted) yield return null;
            var error = task.Exception?.GetBaseException();
            AchievementCloudSdk.Shutdown();
            typeof(AuthSdk).GetMethod("Shutdown", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
            // Complete owned local writes before unloading the PlayMode domain.
            var flush = DataSdk.FlushAsync(); while (!flush.IsCompleted) yield return null;
            if (flush.IsFaulted) error ??= flush.Exception?.GetBaseException();
            else if (flush.IsCanceled) error ??= new OperationCanceledException("Simulation data flush was canceled.");
            else if (!flush.Result.IsSuccess) error ??= new InvalidOperationException(flush.Result.ToString());
            SessionState.SetBool("AchievementCloud.IsolatedSimulation", false);
            typeof(BootstrapSdk).GetField("testMarker", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null);
            yield return new ExitPlayMode();
            var editor = AppDomain.CurrentDomain.GetAssemblies().Single(value => value.GetName().Name is "RiseOn.Auth.Editor");
            editor.GetType("RiseOn.Auth.Editor.AuthSimulation").GetMethod("Install", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
            if (error != null) throw error;
            static async Task Check() {
                // Auth's overlay is a separate package view; this fixture exercises its real session without that view.
                typeof(AuthSdk).GetField("editorStarted", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, null);
                var progress = new ProgressAchievementKey(new Guid("d951d72386dc4cf1a50ac5e94991c84d"), "CloudSimulationProgress", 2, false);
                var stateKey = new DataKey<AchievementState>(new Guid("7c9f6aaf0d4a4c8b8c5f0a3c9f1b2e77"), "CloudSimulationState", 1);
                await using var save = await TestSave.OpenAsync(stateKey);
                AchievementCatalog.RegisterGenerated(stateKey, new AchievementKey[] { progress });
                CloudBinding.RegisterGenerated(stateKey, Array.Empty<CloudMapping>(), null, false);
                Assert.IsTrue((await AchievementSdk.Boot.ExecuteAsync(null, default)).AllowsDependents);
                Assert.IsTrue((await AuthSdk.Boot.ExecuteAsync(null, default)).AllowsDependents);
                Assert.AreEqual(AuthStatus.SignedIn, AuthSdk.State.Status);
                var key = (ProgressAchievementKey)AchievementSdk.Load().Entries.First(value => value.Key is ProgressAchievementKey).Key;
                var incremented = await AchievementSdk.IncrementAsync(key, Math.Min(2, key.Target));
                Assert.IsTrue(incremented.IsSuccess, incremented.ToString());
                var fixture = CloudSimulationSettings.instance; var previous = fixture.outcome; fixture.outcome = CloudScenario.Success;
                var mappings = CloudBinding.Mappings; var fingerprint = CloudBinding.Fingerprint; var banner = CloudBinding.Banner;
                using var simulation = new CloudSimulation();
                try {
                    var mapping = new CloudMapping(key.Id, key.Target, key.Schema, "simulation.fixture", "simulation.fixture");
                    CloudBinding.RegisterGenerated(stateKey, new[] { mapping }, fingerprint, banner);
                    Assert.IsTrue((await simulation.Report(mapping, 2, false)).IsSuccess);
                    var loaded = await simulation.Load(true); Assert.AreEqual("EditorSimulation", loaded.values.First().source);
                    var showing = simulation.Show(); Assert.AreEqual(CloudCode.Busy, (await simulation.Show()).Code);
                    var host = GameObject.Find("Achievement.Cloud simulation (Editor only)"); Assert.IsNotNull(host);
                    var document = host.GetComponent<UIDocument>(); Assert.IsNotNull(document); Assert.AreEqual(31000, document.panelSettings.sortingOrder);
                    Assert.IsNotNull(document.rootVisualElement.Q<Button>());
                    // Dispose ends the pending native-like waiter and releases owned UI resources.
                    simulation.Dispose(); Assert.AreEqual(CloudCode.Stopped, (await showing).Code);
                } finally { CloudBinding.RegisterGenerated(stateKey, Array.Empty<CloudMapping>(), null, false); fixture.outcome = previous; }
            }
        }
    }
}