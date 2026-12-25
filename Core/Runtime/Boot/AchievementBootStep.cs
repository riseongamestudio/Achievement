using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Bootstrap;
using RiseOn.Data;
namespace RiseOn.Achievement {
    public sealed class AchievementBootStep : BootStep {
        internal AchievementBootStep() { }
        internal enum Stage { LoadLocal }
        public override BootStepSettings CreateDefaults() {
            var settings = new BootStepSettings { Options = new BootFailureOptions { Title = "Can't load achievements", Message = "Try again, or play now and see them later.", ContinueFromAttempt = 1 } }; settings.Stages.Add(new BootStageSettings("LoadLocal", "Loading achievements")); return settings;
        }
        public override void Declare(BootDeclaration declaration) { declaration.Requires(DataSdk.Boot); declaration.Stages<Stage>(); }
        public override UniTask<BootResult> ExecuteAsync(BootContext context, CancellationToken token) {
            context?.Begin(Stage.LoadLocal);
            if (token.IsCancellationRequested) return UniTask.FromResult(BootResult.Canceled("Achievement boot canceled."));
            if (AchievementSettings.Current == null) {
                const string problem = "Achievement is not configured. Create settings and Apply in Project Settings > RiseOn > Achievement.";
                if (!UnityEngine.Application.isEditor) UnityEngine.Debug.LogError(problem);
                return UniTask.FromResult(BootResult.NotApplicable(problem, postcondition: true));
            }
            var result = AchievementSdk.Open();
            return UniTask.FromResult(result.IsSuccess ? BootResult.Succeeded("Local achievements") : BootResult.Failed(new BootFailure("RiseOn.Achievement", result.Code.ToString(), "LoadLocal", "Achievements could not be opened", result.ToString(), false, exception: result.Error.Exception)));
        }
    }
}