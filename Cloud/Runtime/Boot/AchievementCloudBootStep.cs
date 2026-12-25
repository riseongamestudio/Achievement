using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Auth;
using RiseOn.Bootstrap;
namespace RiseOn.Achievement.Cloud {
    public sealed class AchievementCloudBootStep : BootStep {
        internal AchievementCloudBootStep() { }
        internal enum Stage { Bind }
        public override BootStepSettings CreateDefaults() { var value = new BootStepSettings { Options = new BootFailureOptions { Title = "Can't update achievements", Message = "Try again, or play now. They will be updated later.", ContinueFromAttempt = 1 } }; value.Stages.Add(new BootStageSettings("Bind", "Preparing platform achievements")); return value; }
        public override void Declare(BootDeclaration declaration) { declaration.Requires(AchievementSdk.Boot); declaration.Requires(AuthSdk.Boot); declaration.Stages<Stage>(); }
        public override UniTask<BootResult> ExecuteAsync(BootContext context, CancellationToken token) {
            context?.Begin(Stage.Bind);
            if (token.IsCancellationRequested) return UniTask.FromResult(BootResult.Canceled("Achievement.Cloud boot canceled."));
            if (UnityEngine.Application.isEditor && AchievementCloudSettings.Current == null) return UniTask.FromResult(BootResult.NotApplicable("Achievement.Cloud is not configured. Open Project Settings > RiseOn > Achievement > Cloud.", postcondition: true));
            var result = AchievementCloudSdk.Open();
            if (result.Code is CloudCode.Unsupported) return UniTask.FromResult(BootResult.NotApplicable(result.Error.Message, true));
            if (result.Code is CloudCode.NotReady) return UniTask.FromResult(BootResult.Degraded("Local achievements remain available; platform sync is not set up in this build.", true));
            if (!result.IsSuccess) return UniTask.FromResult(BootResult.Failed(new BootFailure("RiseOn.Achievement.Cloud", result.Code.ToString(), "Bind", "Platform achievements could not be prepared", result.ToString(), false, exception: result.Error.Exception)));
            return UniTask.FromResult(AuthSdk.State.Status is AuthStatus.SignedIn ? BootResult.Succeeded("Achievement.Cloud") : BootResult.Degraded("Local achievements remain available.", true));
        }
    }
}