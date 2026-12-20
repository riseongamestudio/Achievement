using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Achievement.Editor {
    internal sealed class AchievementSetupBackend : IAchievementSetupBackend {
        internal const string SourcePath = AchievementArtifacts.SourcePath, AssemblyPath = AchievementArtifacts.AssemblyPath;
        public string Revision => RiseOn.Core.Editor.Revision.Current();
        public string State => AuthoringState();
        public bool Playing => EditorApplication.isPlayingOrWillChangePlaymode;
        [Serializable] internal sealed class AppliedCatalog {
            [JsonProperty(Required = Required.Always)] public List<AchievementDefinition> definitions;
            [JsonProperty(Required = Required.Always)] public string stateGuid;
        }
        internal static AchievementSettings Find() {
            var paths = AssetFindUtility.Paths("t:AchievementSettings").Distinct().ToArray(); var settings = AchievementSettings.Current;
            if (paths.Length == 0 && !settings) return null;
            if (paths.Length != 1 || !settings || AssetDatabase.GetAssetPath(settings) != paths[0] || !paths[0].StartsWith("Assets/", StringComparison.Ordinal)
                || !paths[0].Contains("/Resources/") || Path.GetFileName(paths[0]) != "RiseOnAchievementSettings.asset" || !File.Exists(paths[0]) || !File.Exists(paths[0] + ".meta"))
                throw new InvalidOperationException("Keep one persistent project-owned Resources Achievement settings asset.");
            return settings;
        }
        internal static string AuthoringState() {
            var settings = Find(); var path = settings ? AssetDatabase.GetAssetPath(settings) : AchievementSettings.AssetPath;
            return LocalAuthoringFiles.State(Paths(path), EditorApplication.isPlayingOrWillChangePlaymode + "\n" + (settings ? EditorJsonUtility.ToJson(settings) + ":" + EditorUtility.IsDirty(settings) : "absent"));
        }
        static IEnumerable<string> Paths(string settings) => new[] { settings, AchievementSettings.AssetPath, SourcePath, AssemblyPath, SourcePath + ".staged", AssemblyPath + ".staged" }
            .Concat(Directory.Exists(AchievementSettings.GeneratedDirectory) ? Directory.EnumerateFiles(AchievementSettings.GeneratedDirectory, "*", SearchOption.AllDirectories).Select(path => path.Replace('\\', '/')) : Enumerable.Empty<string>());
        public List<FileChange> Preview(string id) {
            if (id is not (AchievementSetupAction.Create or AchievementSetupAction.Validate or AchievementSetupAction.PreviewCatalog or AchievementSetupAction.ApplyCatalog)) throw new InvalidOperationException("Unknown Achievement authoring action.");
            var settings = Find();
            if (id == AchievementSetupAction.Create) {
                if (settings) return new List<FileChange>();
                LocalAuthoringFiles.RequirePath(AchievementSettings.AssetPath, true);
                return LocalAuthoringFiles.WithMetadata(new List<FileChange> { LocalAuthoringFiles.Change(AchievementSettings.AssetPath) });
            }
            if (!settings) throw new InvalidOperationException("Create Achievement settings before validating or applying the catalog.");
            var generated = Prepare(settings);
            if (id == AchievementSetupAction.Validate || Current(settings, generated)) return new List<FileChange>();
            return LocalAuthoringFiles.WithMetadata(new List<FileChange> {
                LocalAuthoringFiles.Change(AssetDatabase.GetAssetPath(settings)), LocalAuthoringFiles.Change(SourcePath, LocalAuthoringFiles.Digest(generated)),
                LocalAuthoringFiles.Change(AssemblyPath, LocalAuthoringFiles.Digest(AchievementArtifacts.AssemblyContent))
            });
        }
        public void Apply(string id) {
            IssueService.RequireMutation();
            if (Playing || id is not (AchievementSetupAction.Create or AchievementSetupAction.ApplyCatalog)) throw new InvalidOperationException("Only explicit Achievement mutation actions outside Play mode can write.");
            var settings = Find();
            if (id == AchievementSetupAction.Create) {
                if (settings) return;
                LocalAuthoringFiles.RequirePath(AchievementSettings.AssetPath, true); AchievementSettingsProvider.CreateAsset();
                var created = Find() ?? throw new IOException("Achievement settings were not created."); AssetDatabase.SaveAssetIfDirty(created); return;
            }
            if (!settings) throw new InvalidOperationException("Create Achievement settings first.");
            var generated = Prepare(settings); if (!Current(settings, generated)) AchievementArtifacts.Apply(settings);
        }
        internal static byte[] Prepare(AchievementSettings settings) {
            LocalAuthoringFiles.RequirePath(AssetDatabase.GetAssetPath(settings)); LocalAuthoringFiles.RequireGenerated(SourcePath, AssemblyPath);
            byte[] generated;
            try { generated = AchievementArtifacts.Generate(settings); }
            catch (Exception error) when (error is ArgumentException or NullReferenceException) { throw new InvalidOperationException("Achievement definitions are malformed. Review them in the editor."); }
            var previous = Previous(settings.appliedAuthoring);
            if (previous == null) {
                if (new[] { SourcePath, AssemblyPath }.Any(path => File.Exists(path) || File.Exists(path + ".meta"))) throw new InvalidOperationException("Achievement artifacts have no applied ownership snapshot. Restore them through the editor.");
            } else {
                RequireStable(previous, settings.stateGuid, settings.definitions);
                RequireOwnedFile(SourcePath, AchievementArtifacts.Generate(previous.stateGuid, previous.definitions));
                RequireOwnedFile(AssemblyPath, AchievementArtifacts.AssemblyContent);
            }
            return generated;
        }
        internal static AppliedCatalog Previous(string json) {
            if (string.IsNullOrEmpty(json)) return null;
            try {
                var previous = ActionInput.Parse<AppliedCatalog>(json);
                if (previous.definitions == null || previous.definitions.Any(row => row == null)) throw new ArgumentException();
                AchievementArtifacts.Generate(previous.stateGuid, previous.definitions);
                if (previous.definitions.Any(row => row.appliedSymbol != row.symbol || row.appliedTarget != row.target || row.appliedSchema != row.schema)) throw new ArgumentException();
                return previous;
            } catch (Exception error) when (error is ArgumentException or InvalidOperationException or NullReferenceException) { throw new InvalidOperationException("The applied Achievement snapshot is malformed. Restore it through the editor."); }
        }
        internal static void RequireStable(AppliedCatalog previous, string stateGuid, IEnumerable<AchievementDefinition> definitions) {
            if (previous.stateGuid != stateGuid) throw new InvalidOperationException("Changing the Achievement Data slot requires an explicit migration outside headless authoring.");
            var current = definitions.ToDictionary(row => row.guid, StringComparer.Ordinal);
            foreach (var row in previous.definitions) {
                if (!current.TryGetValue(row.guid, out var next) || next.symbol != row.symbol) throw new InvalidOperationException("Achievement renames/removals require the editor refactor workflow.");
                if (next.target != row.target || next.schema != row.schema) throw new InvalidOperationException("Achievement target/schema edits require an explicit Data migration outside headless authoring.");
            }
        }
        internal static void RequireOwnedFile(string path, byte[] expected) {
            if (File.Exists(path) && !File.ReadAllBytes(path).SequenceEqual(expected)) throw new InvalidOperationException("Generated Achievement source or assembly has unowned edits. Restore it through the editor.");
        }
        static bool Current(AchievementSettings settings, byte[] generated) => !EditorUtility.IsDirty(settings) && !AchievementArtifacts.HasPending(settings)
            && settings.definitions.All(row => row.appliedSymbol == row.symbol && row.appliedTarget == row.target && row.appliedSchema == row.schema)
            && File.Exists(SourcePath) && File.ReadAllBytes(SourcePath).SequenceEqual(generated) && File.Exists(AssemblyPath) && File.ReadAllBytes(AssemblyPath).SequenceEqual(AchievementArtifacts.AssemblyContent);
        public List<FileChange> Readback(List<FileChange> changes) => LocalAuthoringFiles.Readback(changes);
    }
}