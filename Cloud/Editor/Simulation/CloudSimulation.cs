using System;
using RiseOn.Core;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using RiseOn.Auth;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
namespace RiseOn.Achievement.Cloud.Editor {
    internal enum CloudScenario { Success, Offline, Quota, LostAcknowledgment }
    [FilePath("UserSettings/RiseOn/AchievementCloudSimulation.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class CloudSimulationSettings : ScriptableSingleton<CloudSimulationSettings> {
        [SerializeField] internal CloudScenario outcome;
        [SerializeField] internal List<SimulationRow> rows = new();
        internal void Store() { Save(true); }
    }
    [Serializable] internal sealed class SimulationRow {
        public string owner, id;
        public long steps;
    }
    [InitializeOnLoad]
    internal sealed class CloudSimulation : ICloudPlatform {
        private static readonly List<CloudSimulation> instances = new();
        private AchievementStandIn screen;
        private UniTaskCompletionSource<Result<CloudCode>> showing;
        static CloudSimulation() {
            Install(); AssemblyReloadEvents.beforeAssemblyReload += Stop;
            EditorApplication.playModeStateChanged += value => { if (value is PlayModeStateChange.ExitingPlayMode) Stop(); if (value is PlayModeStateChange.EnteredPlayMode) Install(); };
            Undo.undoRedoPerformed += () => { if (EditorUtility.IsDirty(CloudSimulationSettings.instance)) CloudSimulationSettings.instance.Store(); };

            static void Install() { AchievementCloudSdk.editorPlatform = () => new CloudSimulation(); }

            static void Stop() { AchievementCloudSdk.Shutdown(); foreach (var instance in instances.ToArray()) instance.Dispose(); }
        }

        internal CloudSimulation() { instances.Add(this); }
        public UniTask<Result<CloudCode>> Report(CloudMapping mapping, long steps, bool banner) {
            var fixture = CloudSimulationSettings.instance; var platform = AuthSdk.State.Platform; var owner = CloudIdentity.Read().owner;
            if (fixture.outcome is CloudScenario.Offline or CloudScenario.Quota) return UniTask.FromResult(CloudResults.Of(CloudCode.NativeFailure, "Report", "Editor-only simulated service failure.", "EditorSimulation", fixture.outcome.ToString()));
            var id = mapping.Id(platform); var row = fixture.rows.FirstOrDefault(value => value.owner == owner && value.id == id);
            if (row == null) { row = new SimulationRow { owner = owner, id = id }; fixture.rows.Add(row); }
            row.steps = Math.Max(row.steps, steps); fixture.Store();
            return UniTask.FromResult(fixture.outcome is CloudScenario.LostAcknowledgment ? CloudResults.Of(CloudCode.NativeFailure, "Report", "Remote fixture accepted the total; its acknowledgment was lost.", "EditorSimulation", "LostAcknowledgment") : CloudResults.Of(CloudCode.Success, "Report"));
        }
        public UniTask<NativeLoad> Load(bool force) {
            var fixture = CloudSimulationSettings.instance; var platform = AuthSdk.State.Platform;
            if (fixture.outcome is CloudScenario.Offline or CloudScenario.Quota) return UniTask.FromResult(new NativeLoad(CloudResults.Of(CloudCode.NativeFailure, "Load", "Editor-only simulated service failure.", "EditorSimulation", fixture.outcome.ToString())));
            var owner = CloudIdentity.Read().owner;
            var rows = (CloudBinding.Mappings ?? Array.Empty<CloudMapping>()).Select(mapping => {
                var row = fixture.rows.FirstOrDefault(value => value.owner == owner && value.id == mapping.Id(platform));
                return new NativeAchievement { id = mapping.Id(platform), name = "Simulated achievement", source = "EditorSimulation", fresh = true, steps = platform switch { AuthPlatform.Android => row?.steps, AuthPlatform.IOS => null, _ => throw new ArgumentOutOfRangeException(nameof(platform), platform, "Unsupported achievement platform.") }, percent = row == null ? null : CloudReceipt.Percent(Math.Min(row.steps, mapping.target), mapping.target), completed = row == null ? null : row.steps >= mapping.target };
            }).ToArray();
            return UniTask.FromResult(new NativeLoad(CloudResults.Of(CloudCode.Success, "Load"), rows));
        }
        public UniTask<Result<CloudCode>> Show() {
            if (!Application.isPlaying) return UniTask.FromResult(CloudResults.Of(CloudCode.NotReady, "Show", message: "Enter Play Mode to open achievements."));
            if (showing != null || instances.Any(value => value != this && value.showing != null)) return UniTask.FromResult(CloudResults.Of(CloudCode.Busy, "Show"));
            showing = new();
            screen = new AchievementStandIn(AchievementSdk.Load().Entries);
            Wait(screen).Forget();
            return showing.Task;

            async UniTaskVoid Wait(AchievementStandIn opened) {
                await opened.ShowAsync();
                if (ReferenceEquals(opened, screen)) Finish(CloudResults.Of(CloudCode.Closed, "Show"));
            }
        }
        private void Finish(Result<CloudCode> result) {
            screen?.Dismiss(); screen = null;
            var completion = showing; showing = null; completion?.TrySetResult(result);
        }
        public void Dispose() { Finish(CloudResults.Of(CloudCode.Stopped, "Show")); instances.Remove(this); }
    }
}