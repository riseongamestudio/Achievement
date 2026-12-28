using System;
using RiseOn.Core;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using RiseOn.Auth;
using LitMotion;
using LitMotion.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
namespace RiseOn.Achievement.Cloud.Editor {
    internal enum CloudScenario { Success, Offline, Quota, LostAcknowledgment }
    [FilePath("UserSettings/RiseOn/AchievementCloudSimulation.asset", FilePathAttribute.Location.ProjectFolder)]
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
        private UniTaskCompletionSource<Result<CloudCode>> showing;
        private MotionHandle fade;
        private bool closing;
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
            if (!Application.isPlaying) return UniTask.FromResult(CloudResults.Of(CloudCode.NotReady, "Show", message: "Enter Play Mode to open the UIDocument simulation."));
            if (showing != null || instances.Any(value => value != this && value.showing != null)) return UniTask.FromResult(CloudResults.Of(CloudCode.Busy, "Show"));
            showing = new(); closing = false;
            host = new GameObject("Achievement.Cloud simulation (Editor only)"); host.SetActive(false); UnityEngine.Object.DontDestroyOnLoad(host);
            panel = ScriptableObject.CreateInstance<PanelSettings>(); panel.sortingOrder = CloudSimulationSettings.instance.sortingOrder;
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Packages/com.riseon.achievement.cloud/Editor/Simulation/CloudSimulation.tss");
            var document = host.AddComponent<UIDocument>(); document.panelSettings = panel; host.SetActive(true);
            var root = document.rootVisualElement; root.style.position = Position.Absolute; root.style.left = root.style.right = 24; root.style.top = 80;
            root.style.paddingLeft = root.style.paddingRight = root.style.paddingTop = root.style.paddingBottom = 12;
            root.style.backgroundColor = EditorGUIUtility.isProSkin ? new Color(.16f,.16f,.16f,.98f) : new Color(.92f,.92f,.92f,.98f); root.style.color = EditorGUIUtility.isProSkin ? Color.white : Color.black;
            RiseOn.Core.UIToolkitTheme.Apply(root, EditorGUIUtility.isProSkin);
            root.Add(new Label("ACHIEVEMENTS · Editor simulation"));
            foreach (var row in AchievementSdk.Load().Entries) root.Add(new Label($"{row.Key.Name}: local {row.Steps}/{row.Key.Target}"));
            root.Add(new Button(() => {
                if (closing) return;
                closing = true; root.SetEnabled(false); if (fade.IsActive()) fade.Cancel();
                fade = LMotion.Create(root.resolvedStyle.opacity, 0f, .2f).WithScheduler(EditorMotionScheduler.Update).WithOnComplete(() => Finish(CloudResults.Of(CloudCode.Closed, "Show"))).Bind(value => root.style.opacity = value);
            }) { text = "Close" });
            root.style.opacity = 0;
            fade = LMotion.Create(0f, 1f, .2f).WithScheduler(EditorMotionScheduler.Update).Bind(value => root.style.opacity = value);
            return showing.Task;
        }
        private void Finish(Result<CloudCode> result) {
            if (fade.IsActive()) fade.Cancel(); if (host != null) Destroy(host); if (panel != null) Destroy(panel); host = null; panel = null;
            var completion = showing; showing = null; completion?.TrySetResult(result);
            static void Destroy(UnityEngine.Object value) { if (Application.isPlaying) UnityEngine.Object.Destroy(value); else UnityEngine.Object.DestroyImmediate(value); }
        }
        public void Dispose() { Finish(CloudResults.Of(CloudCode.Stopped, "Show")); instances.Remove(this); }
    }
}