using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Achievement.Cloud.Editor {
    internal sealed class AchievementCloudSetupBackend : IAchievementCloudSetupBackend {
        internal const string SourcePath = CloudArtifacts.SourcePath, AssemblyPath = CloudArtifacts.AssemblyPath;
        internal const string CoreSource = "Assets/RiseOn/Achievement/Generated/AchievementKeys.g.cs", CoreAssembly = "Assets/RiseOn/Achievement/Generated/RiseOn.Achievement.Generated.asmdef";
        public string Revision => RiseOn.Core.Editor.Revision.Current();
        public string State => AuthoringState();
        public bool Playing => EditorApplication.isPlayingOrWillChangePlaymode;
        [Serializable] internal sealed class AppliedBindings {
            [JsonProperty(Required = Required.Always)] public List<MappingSettings> mappings;
            [JsonProperty(Required = Required.Always)] public bool gameCenterBanner;
        }
        internal static AchievementCloudSettings Find() {
            var paths = AssetFindUtility.Paths("t:AchievementCloudSettings").Distinct().ToArray(); var settings = AchievementCloudSettings.Current;
            if (paths.Length == 0 && !settings) return null;
            if (paths.Length != 1 || !settings || AssetDatabase.GetAssetPath(settings) != paths[0] || !paths[0].StartsWith("Assets/", StringComparison.Ordinal)
                || !paths[0].Contains("/Resources/") || Path.GetFileName(paths[0]) != "RiseOnAchievementCloudSettings.asset" || !File.Exists(paths[0]) || !File.Exists(paths[0] + ".meta"))
                throw new InvalidOperationException("Keep one persistent project-owned Resources Achievement.Cloud settings asset.");
            return settings;
        }
        internal static string AuthoringState() {
            var settings = Find(); var path = settings ? AssetDatabase.GetAssetPath(settings) : AchievementCloudSettings.AssetPath;
            var core = AssetDatabase.LoadAssetAtPath<ScriptableObject>(CloudArtifacts.CorePath);
            var paths = new[] { path, AchievementCloudSettings.AssetPath, SourcePath, AssemblyPath, SourcePath + ".staged", AssemblyPath + ".staged", CloudArtifacts.CorePath, CoreSource, CoreAssembly }
                .Concat(Directory.Exists(AchievementCloudSettings.GeneratedDirectory) ? Directory.EnumerateFiles(AchievementCloudSettings.GeneratedDirectory, "*", SearchOption.AllDirectories).Select(file => file.Replace('\\', '/')) : Enumerable.Empty<string>());
            return LocalAuthoringFiles.State(paths, EditorApplication.isPlayingOrWillChangePlaymode + "\n" + (settings ? EditorJsonUtility.ToJson(settings) + ":" + EditorUtility.IsDirty(settings) : "absent")
                + "\n" + (core ? EditorJsonUtility.ToJson(core) + ":" + EditorUtility.IsDirty(core) : "absent"));
        }
        public List<FileChange> Preview(string id) {
            if (id is not (AchievementCloudSetupAction.Create or AchievementCloudSetupAction.Validate or AchievementCloudSetupAction.PreviewCatalog or AchievementCloudSetupAction.ApplyCatalog)) throw new InvalidOperationException("Unknown Achievement.Cloud authoring action.");
            var settings = Find();
            if (id == AchievementCloudSetupAction.Create) {
                if (settings) return new List<FileChange>();
                LocalAuthoringFiles.RequirePath(AchievementCloudSettings.AssetPath, true);
                return LocalAuthoringFiles.WithMetadata(new List<FileChange> { LocalAuthoringFiles.Change(AchievementCloudSettings.AssetPath) });
            }
            if (!settings) throw new InvalidOperationException("Create Achievement.Cloud settings before validating or applying bindings.");
            var generated = Prepare(settings);
            if (id == AchievementCloudSetupAction.Validate || Current(settings, generated)) return new List<FileChange>();
            return LocalAuthoringFiles.WithMetadata(new List<FileChange> {
                LocalAuthoringFiles.Change(AssetDatabase.GetAssetPath(settings)), LocalAuthoringFiles.Change(SourcePath, LocalAuthoringFiles.Digest(generated.source)),
                LocalAuthoringFiles.Change(AssemblyPath, LocalAuthoringFiles.Digest(generated.assembly))
            });
        }
        public void Apply(string id) {
            IssueService.RequireMutation();
            if (Playing || id is not (AchievementCloudSetupAction.Create or AchievementCloudSetupAction.ApplyCatalog)) throw new InvalidOperationException("Only explicit Achievement.Cloud mutation actions outside Play mode can write.");
            var settings = Find();
            if (id == AchievementCloudSetupAction.Create) {
                if (settings) return;
                LocalAuthoringFiles.RequirePath(AchievementCloudSettings.AssetPath, true); CloudSettingsProvider.CreateAsset();
                var created = Find() ?? throw new IOException("Achievement.Cloud settings were not created."); AssetDatabase.SaveAssetIfDirty(created); return;
            }
            if (!settings) throw new InvalidOperationException("Create Achievement.Cloud settings first.");
            var generated = Prepare(settings); if (!Current(settings, generated)) CloudArtifacts.Apply(settings);
        }
        internal static (byte[] source, byte[] assembly, string fingerprint) Prepare(AchievementCloudSettings settings) {
            LocalAuthoringFiles.RequirePath(AssetDatabase.GetAssetPath(settings)); LocalAuthoringFiles.RequireGenerated(SourcePath, AssemblyPath); RequireAppliedCore();
            (byte[] source, byte[] assembly, string fingerprint) generated;
            try { generated = CloudArtifacts.Generate(settings); }
            catch (Exception error) when (error is ArgumentException or NullReferenceException) { throw new InvalidOperationException("Achievement.Cloud mappings are malformed. Review them in the editor."); }
            var previous = Previous(settings.appliedAuthoring);
            if (previous == null || string.IsNullOrEmpty(settings.fingerprint)) {
                if (new[] { SourcePath, AssemblyPath }.Any(path => File.Exists(path) || File.Exists(path + ".meta"))) throw new InvalidOperationException("Achievement.Cloud artifacts have no applied ownership snapshot. Restore them through the editor.");
            } else {
                if (!ValidFingerprint(settings.fingerprint)) throw new InvalidOperationException("The applied Achievement.Cloud fingerprint is invalid.");
                // Rebuild the old template with its stored fingerprint. Literal constant values can
                // change without transferring ownership of arbitrary source or assembly references.
                var owned = CloudArtifacts.Generate(previous.gameCenterBanner, previous.mappings, CloudArtifacts.Keys(), settings.fingerprint);
                RequireOwnedFile(SourcePath, owned.source); RequireOwnedFile(AssemblyPath, owned.assembly);
            }
            return generated;
        }
        internal static AppliedBindings Previous(string json) {
            if (string.IsNullOrEmpty(json)) return null;
            try {
                var previous = ActionInput.Parse<AppliedBindings>(json);
                if (previous.mappings == null || previous.mappings.Any(row => row == null || !Guid.TryParseExact(row.key, "N", out _)) || previous.mappings.Select(row => row.key).Distinct(StringComparer.Ordinal).Count() != previous.mappings.Count) throw new ArgumentException();
                return previous;
            } catch (Exception error) when (error is ArgumentException or InvalidOperationException) { throw new InvalidOperationException("The applied Achievement.Cloud snapshot is malformed. Restore it through the editor."); }
        }
        internal static bool ValidFingerprint(string value) { try { return value != null && Convert.FromBase64String(value).Length == 32 && Convert.ToBase64String(Convert.FromBase64String(value)) == value; } catch (FormatException) { return false; } }
        internal static void RequireOwnedFile(string path, byte[] expected) {
            if (File.Exists(path) && !File.ReadAllBytes(path).SequenceEqual(expected)) throw new InvalidOperationException("Generated Achievement.Cloud source or assembly has unowned edits. Restore it through the editor.");
        }
        static void RequireAppliedCore() {
            var paths = AssetFindUtility.Paths("t:AchievementSettings").Distinct().ToArray();
            var core = AssetDatabase.LoadAssetAtPath<ScriptableObject>(CloudArtifacts.CorePath);
            if (paths.Length != 1 || paths[0] != CloudArtifacts.CorePath || !core || !File.Exists(CloudArtifacts.CorePath + ".meta") || !File.Exists(CoreSource) || !File.Exists(CoreAssembly)) throw new InvalidOperationException("Apply one canonical Core Achievement catalog before applying Cloud bindings.");
            var serialized = JObject.Parse(JsonUtility.ToJson(core)); var authoring = new JObject();
            foreach (var field in new[] { "definitions", "stateGuid" }) authoring[field] = serialized[field]?.DeepClone();
            if (authoring.ToString(Formatting.None) != (string)serialized["appliedAuthoring"]) throw new InvalidOperationException("Apply the pending Core Achievement draft before applying Cloud bindings.");
        }
        static bool Current(AchievementCloudSettings settings, (byte[] source, byte[] assembly, string fingerprint) generated) => !EditorUtility.IsDirty(settings) && !CloudArtifacts.HasPending(settings)
            && settings.fingerprint == generated.fingerprint && File.Exists(SourcePath) && File.ReadAllBytes(SourcePath).SequenceEqual(generated.source)
            && File.Exists(AssemblyPath) && File.ReadAllBytes(AssemblyPath).SequenceEqual(generated.assembly);
        public List<FileChange> Readback(List<FileChange> changes) => LocalAuthoringFiles.Readback(changes);
    }
}