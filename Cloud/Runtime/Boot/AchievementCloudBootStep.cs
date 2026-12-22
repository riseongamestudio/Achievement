using System;
using System.Threading;
using System.Threading.Tasks;
using RiseOn.Auth;
using RiseOn.Bootstrap;
namespace RiseOn.Achievement.Cloud {
    public sealed class AchievementCloudBootStep : BootStep {
        internal AchievementCloudBootStep() { }
        internal enum Stage { Bind }
        public override BootStepSettings CreateDefaults() { var value = new BootStepSettings(); value.Stages.Add(new BootStageSettings("Bind", "Preparing platform achievements")); value.Actions.Clear(); return value; }
        public override void Declare(BootDeclaration declaration) { declaration.Requires(AchievementSdk.Boot); declaration.Requires(AuthSdk.Boot); declaration.Stages<Stage>(); }
        public override Task<BootResult> ExecuteAsync(BootContext context, CancellationToken token) {
            context?.Begin(Stage.Bind);
            if (token.IsCancellationRequested) return Task.FromResult(BootResult.Canceled("Achievement.Cloud boot canceled."));
            if (UnityEngine.Application.isEditor && AchievementCloudSettings.Current == null) return Task.FromResult(BootResult.NotApplicable("Achievement.Cloud is not configured. Open Project Settings > RiseOn > Achievement > Cloud.", postcondition: true));
            var result = AchievementCloudSdk.Open();
            if (result.Code is CloudCode.Unsupported) return Task.FromResult(BootResult.NotApplicable(result.Detail, true));
            if (result.Code is CloudCode.NotReady) return Task.FromResult(BootResult.Degraded("Local achievements remain available; platform sync is not set up in this build.", true));
            if (!result.IsSuccess) return Task.FromResult(BootResult.Failed(new BootFailure("RiseOn.Achievement.Cloud", result.Code.ToString(), "Bind", "Platform achievements could not be prepared", result.ToString(), Array.Empty<BootAction>(), exception: result.Error)));
            return Task.FromResult(AuthSdk.State.Status is AuthStatus.SignedIn ? BootResult.Succeeded("Achievement.Cloud") : BootResult.Degraded("Local achievements remain available.", true));
        }
    }
}