using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RiseOn.Core.Editor;

namespace RiseOn.Achievement.Editor {
    /// <summary>Headless Achievement authoring actions. They inspect or write project assets only and never load state, submit progress or contact platform services.</summary>
    internal sealed class AchievementSetupAction : ICoreAction {
        internal const string Create = "achievement.settings.create";
        internal const string Validate = "achievement.catalog.validate";
        internal const string PreviewCatalog = "achievement.catalog.preview";
        internal const string ApplyCatalog = "achievement.catalog.apply";

        readonly IAchievementSetupBackend backend;
        public ActionDescriptor Descriptor { get; }

        internal AchievementSetupAction(string id) : this(id, new AchievementSetupBackend()) { }
        internal AchievementSetupAction(string id, IAchievementSetupBackend backend) {
            if (id is not (Create or Validate or PreviewCatalog or ApplyCatalog)) throw new ArgumentException("Unknown Achievement setup action.", nameof(id));
            this.backend = backend ?? throw new ArgumentNullException(nameof(backend));
            Descriptor = new ActionDescriptor {
                id = id,
                kind = id is Validate or PreviewCatalog ? ActionKind.Edit : ActionKind.Mutation,
                headless = true,
                requiresRequestId = id is Create or ApplyCatalog,
                requiresRecompile = id == ApplyCatalog,
                description = id == Create ? "Create Achievement settings without replacing an existing asset" : id == Validate ? "Validate Achievement authoring without writing" : id == PreviewCatalog ? "Preview the Achievement catalog and generated code without writing" : "Apply the validated Achievement catalog and generated code",
                sideEffects = id == Create ? "Creates Achievement authoring settings and Unity metadata; never loads state or contacts platform services" : id is Validate or PreviewCatalog ? "None" : "Writes only reviewed project-owned Achievement settings and generated source/assembly; never loads state, contacts platform services or accesses a device"
            };
        }

        public ActionPlan Preview(string inputJson) {
            ActionInput.Parse<EmptyActionInput>(inputJson);
            var revision = backend.Revision;
            var state = backend.State;
            var changes = backend.Preview(Descriptor.id);
            if (revision != backend.Revision || state != backend.State) throw new InvalidOperationException("Achievement authoring changed during preview. Preview again.");
            return new ActionPlan {
                actionId = Descriptor.id, inputJson = inputJson ?? "{}", revision = revision, preparationJson = state,
                changes = changes, requiresRecompile = Descriptor.requiresRecompile && RequiresRecompile(changes),
                warnings = changes.Any(change => change.operation != "delete" && string.IsNullOrEmpty(change.afterHash)) ? new[] { "Unity serializes Achievement assets and metadata on execution; paths with no predicted after-hash are included for review." } : Array.Empty<string>()
            };
        }

        public ActionResult Apply(ActionPlan plan, string expectedRevision) {
            if (plan == null || string.IsNullOrEmpty(expectedRevision) || plan.revision != expectedRevision || expectedRevision != backend.Revision) return Error("stalePlan", "Achievement project revision changed. Preview again.");
            if (plan.actionId != Descriptor.id) return Error("invalidInput", "The plan belongs to another action.");
            try { ActionInput.Parse<EmptyActionInput>(plan.inputJson); } catch (ArgumentException) { return Error("invalidInput", "Achievement setup requires an empty JSON object."); }
            try {
                if (string.IsNullOrEmpty(plan.preparationJson) || plan.preparationJson != backend.State) return Error("stalePlan", "Achievement authoring or generated outputs changed. Preview again.");
                if (Descriptor.id is Create or ApplyCatalog && backend.Playing) return Error("unsupportedMode", "Change Achievement authoring outside Play mode.");
                var changes = backend.Preview(Descriptor.id);
                if (expectedRevision != backend.Revision || plan.preparationJson != backend.State || !SameChanges(plan.changes, changes)) return Error("stalePlan", "Achievement outputs changed after preview. Preview again.");
                if (Descriptor.id is Validate or PreviewCatalog) return new ActionResult { status = "previewed", changes = changes };
                if (changes.Count == 0) return new ActionResult { status = "noOp" };
                backend.Apply(Descriptor.id);
                return new ActionResult { status = "applied", changed = true, changes = backend.Readback(changes), requiresRecompile = RequiresRecompile(changes) };
            } catch (InvalidOperationException) { return Error("needsInput", "Achievement setup needs valid authored settings. Review validation and preview again; renames/removals use the production refactor workflow."); }
            catch (IOException) { return Error("writeFailed", "Achievement setup could not write its project files. Check file access and preview again."); }
            catch (UnauthorizedAccessException) { return Error("writeFailed", "Achievement setup files are not writable. Check file access and preview again."); }
        }

        static bool RequiresRecompile(List<FileChange> changes) => changes.Any(change => string.Equals(change.path, AchievementSetupBackend.SourcePath, StringComparison.OrdinalIgnoreCase) || string.Equals(change.path, AchievementSetupBackend.AssemblyPath, StringComparison.OrdinalIgnoreCase) || change.path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || change.path.EndsWith(".asmref", StringComparison.OrdinalIgnoreCase));
        static bool SameChanges(List<FileChange> first, List<FileChange> second) => first != null && second != null && first.Count == second.Count && first.Zip(second, (a, b) => a != null && b != null && a.path == b.path && a.beforeHash == b.beforeHash && a.afterHash == b.afterHash && a.operation == b.operation).All(equal => equal);
        static ActionResult Error(string code, string message) => new() { status = code, errorCode = code, message = message };
    }

    internal interface IAchievementSetupBackend {
        string Revision { get; }
        string State { get; }
        bool Playing { get; }
        List<FileChange> Preview(string id);
        void Apply(string id);
        List<FileChange> Readback(List<FileChange> changes);
    }
}