using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Achievement.Editor {
    [InitializeOnLoad]
    internal static class AchievementAiRegistration {
        static AchievementAiRegistration() {
            Revision.RegisterContext("achievement.authoring", AchievementSetupBackend.AuthoringState);
            foreach (var id in new[] { AchievementSetupAction.Create, AchievementSetupAction.Validate, AchievementSetupAction.PreviewCatalog, AchievementSetupAction.ApplyCatalog })
                ProviderRegistry.Register<EmptyActionInput>(new AchievementSetupAction(id));
        }
    }
}