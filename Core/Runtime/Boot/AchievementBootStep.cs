using System;
using System.Threading;
using System.Threading.Tasks;
using RiseOn.Bootstrapper;
using RiseOn.Data;
namespace RiseOn.Achievement {
    public sealed class AchievementBootStep : BootStep {
        internal AchievementBootStep() { }
        internal enum Stage { LoadLocal }
        public override BootStepSettings CreateDefaults() {
            var settings = new BootStepSettings(); settings.Stages.Add(new BootStageSettings("LoadLocal", "Loading achievements")); settings.Actions.Clear(); return settings;
        }
        public override void Declare(BootDeclaration declaration) { declaration.Requires(DataSdk.Boot); declaration.Stages<Stage>(); }
        public override Task<BootResult> ExecuteAsync(BootContext context, CancellationToken token) {
            context?.Begin(Stage.LoadLocal);
            if (token.IsCancellationRequested) return Task.FromResult(BootResult.Canceled("Achievement boot canceled."));
            var result = AchievementSdk.Open();
            return Task.FromResult(result.IsSuccess ? BootResult.Succeeded("Local achievements") : BootResult.Failed(new BootFailure("RiseOn.Achievement", result.Code.ToString(), "LoadLocal", "Achievements could not be opened", result.ToString(), Array.Empty<BootAction>(), exception: result.Data?.Error)));
        }
    }
}