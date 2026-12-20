using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Achievement.Cloud.Editor {
    [InitializeOnLoad]
    internal static class AchievementCloudAiRegistration {
        static AchievementCloudAiRegistration() {
            Revision.RegisterContext("achievement.cloud.authoring", AchievementCloudSetupBackend.AuthoringState);
            foreach (var id in new[] { AchievementCloudSetupAction.Create, AchievementCloudSetupAction.Validate, AchievementCloudSetupAction.PreviewCatalog, AchievementCloudSetupAction.ApplyCatalog })
                ProviderRegistry.Register<EmptyActionInput>(new AchievementCloudSetupAction(id));
        }
    }
}