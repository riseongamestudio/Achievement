using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RiseOn.Auth;
using LitMotion;
using LitMotion.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
namespace RiseOn.Achievement.Cloud.Editor {
    internal enum CloudScenario { Success, Offline, Quota, LostAcknowledgment }
    [FilePath("Library/RiseOn/AchievementCloudSimulation.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class CloudSimulationSettings : ScriptableSingleton<CloudSimulationSettings> {
        [SerializeField] internal CloudScenario outcome;
        [SerializeField] internal int sortingOrder = 31000;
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
        private GameObject host;
        private PanelSettings panel;
        private TaskCompletionSource<CloudResult> showing;
        private MotionHandle fade;
        private bool closing;
        static CloudSimulation() {
            Install(); AssemblyReloadEvents.beforeAssemblyReload += Stop;
            EditorApplication.playModeStateChanged += value => { if (value is PlayModeStateChange.ExitingPlayMode) Stop(); if (value is PlayModeStateChange.EnteredPlayMode) Install(); };
            Undo.undoRedoPerformed += () => { if (EditorUtility.IsDirty(CloudSimulationSettings.instance)) CloudSimulationSettings.instance.Store(); };
        }
        private static void Install() { AchievementCloudSdk.editorPlatform = () => new CloudSimulation(); }
        private static void Stop() { AchievementCloudSdk.Shutdown(); foreach (var instance in instances.ToArray()) instance.Dispose(); }
        internal CloudSimulation() { instances.Add(this); }
        public Task<CloudResult> Report(CloudMapping mapping, long steps, bool banner) {
            var fixture = CloudSimulationSettings.instance; var platform = AuthSdk.State.Platform; var owner = CloudIdentity.Read().owner;
            if (fixture.outcome is CloudScenario.Offline or CloudScenario.Quota) return Task.FromResult(new CloudResult(CloudCode.NativeFailure, "Report", platform, "Editor-only simulated service failure.", "EditorSimulation", fixture.outcome.ToString()));
            var id = mapping.Id(platform); var row = fixture.rows.FirstOrDefault(value => value.owner == owner && value.id == id);
            if (row == null) { row = new SimulationRow { owner = owner, id = id }; fixture.rows.Add(row); }
            row.steps = Math.Max(row.steps, steps); fixture.Store();
            return Task.FromResult(fixture.outcome is CloudScenario.LostAcknowledgment ? new CloudResult(CloudCode.NativeFailure, "Report", platform, "Remote fixture accepted the total; its acknowledgment was lost.", "EditorSimulation", "LostAcknowledgment") : new CloudResult(CloudCode.Success, "Report", platform));
        }
        public Task<NativeLoad> Load(bool force) {
            var fixture = CloudSimulationSettings.instance; var platform = AuthSdk.State.Platform;
            if (fixture.outcome is CloudScenario.Offline or CloudScenario.Quota) return Task.FromResult(new NativeLoad(new(CloudCode.NativeFailure, "Load", platform, "Editor-only simulated service failure.", "EditorSimulation", fixture.outcome.ToString())));
            var owner = CloudIdentity.Read().owner;
            var rows = (CloudBinding.Mappings ?? Array.Empty<CloudMapping>()).Select(mapping => {
                var row = fixture.rows.FirstOrDefault(value => value.owner == owner && value.id == mapping.Id(platform));
                return new NativeAchievement { id = mapping.Id(platform), name = "Simulated achievement", source = "EditorSimulation", fresh = true, steps = platform switch { AuthPlatform.Android => row?.steps, AuthPlatform.IOS => null, _ => throw new ArgumentOutOfRangeException(nameof(platform), platform, "Unsupported achievement platform.") }, percent = row == null ? null : CloudReceipt.Percent(Math.Min(row.steps, mapping.target), mapping.target), completed = row == null ? null : row.steps >= mapping.target };
            }).ToArray();
            return Task.FromResult(new NativeLoad(new(CloudCode.Success, "Load", platform), rows));
        }
        public Task<CloudResult> Show() {
            if (!Application.isPlaying) return Task.FromResult(new CloudResult(CloudCode.NotReady, "Show", detail: "Enter Play Mode to open the UIDocument simulation."));
            if (showing != null || instances.Any(value => value != this && value.showing != null)) return Task.FromResult(new CloudResult(CloudCode.Busy, "Show"));
            showing = new(); closing = false;
            host = new GameObject("Achievement.Cloud simulation (Editor only)"); host.SetActive(false); UnityEngine.Object.DontDestroyOnLoad(host);
            panel = ScriptableObject.CreateInstance<PanelSettings>(); panel.sortingOrder = CloudSimulationSettings.instance.sortingOrder;
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Packages/com.riseon.achievement.cloud/Editor/Simulation/CloudSimulation.tss");
            var document = host.AddComponent<UIDocument>(); document.panelSettings = panel; host.SetActive(true);
            var root = document.rootVisualElement; root.style.position = Position.Absolute; root.style.left = root.style.right = 24; root.style.top = 80;
            root.style.paddingLeft = root.style.paddingRight = root.style.paddingTop = root.style.paddingBottom = 12;
            root.style.backgroundColor = EditorGUIUtility.isProSkin ? new Color(.16f,.16f,.16f,.98f) : new Color(.92f,.92f,.92f,.98f); root.style.color = EditorGUIUtility.isProSkin ? Color.white : Color.black;
            RiseOn.Utils.UIToolkitTheme.Apply(root, EditorGUIUtility.isProSkin);
            root.Add(new Label("ACHIEVEMENTS · Editor simulation"));
            foreach (var row in AchievementSdk.Load().Entries) root.Add(new Label($"{row.Key.Name}: local {row.Steps}/{row.Key.Target}"));
            root.Add(new Button(() => {
                if (closing) return;
                closing = true; root.SetEnabled(false); if (fade.IsActive()) fade.Cancel();
                fade = LMotion.Create(root.resolvedStyle.opacity, 0f, .2f).WithScheduler(EditorMotionScheduler.Update).WithOnComplete(() => Finish(new(CloudCode.Closed, "Show", AuthSdk.State.Platform))).Bind(value => root.style.opacity = value);
            }) { text = "Close" });
            root.style.opacity = 0;
            fade = LMotion.Create(0f, 1f, .2f).WithScheduler(EditorMotionScheduler.Update).Bind(value => root.style.opacity = value);
            return showing.Task;
        }
        private void Finish(CloudResult result) {
            if (fade.IsActive()) fade.Cancel(); if (host != null) Destroy(host); if (panel != null) Destroy(panel); host = null; panel = null;
            var completion = showing; showing = null; completion?.TrySetResult(result);
            static void Destroy(UnityEngine.Object value) { if (Application.isPlaying) UnityEngine.Object.Destroy(value); else UnityEngine.Object.DestroyImmediate(value); }
        }
        public void Dispose() { Finish(new(CloudCode.Stopped, "Show")); instances.Remove(this); }
    }
}