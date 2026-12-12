using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
namespace RiseOn.Achievement.Cloud.Generator {
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class AchievementCloudAnalyzer : DiagnosticAnalyzer {
        private static readonly DiagnosticDescriptor wrapped = new("ROAC001", "Use RiseOn achievements", "Use {0} instead of {1}", "RiseOn.Achievement.Cloud", DiagnosticSeverity.Warning, true);
        private static readonly DiagnosticDescriptor raw = new("ROAC002", "Unwrapped platform achievement operation", "{0} is outside the Achievement.Cloud API; document the platform-only reason beside a local #pragma warning disable ROAC002", "RiseOn.Achievement.Cloud", DiagnosticSeverity.Warning, true);
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(wrapped, raw);
        public override void Initialize(AnalysisContext context) {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None); context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(start => {
                if (start.Compilation.AssemblyName is "RiseOn.Achievement.Cloud" or "RiseOn.Achievement.Cloud.Editor" or "RiseOn.Achievement.Cloud.GameKit" or "Google.Play.Games" or "Apple.GameKit") return;
                if (!start.Compilation.ReferencedAssemblyNames.Any(value => value.Name is "RiseOn.Achievement.Cloud")) return;
                start.RegisterOperationAction(Check, OperationKind.Invocation, OperationKind.MethodReference, OperationKind.PropertyReference, OperationKind.FieldReference);
            });

            static void Check(OperationAnalysisContext context) {
                ISymbol member = context.Operation switch { IInvocationOperation call => call.TargetMethod, IMethodReferenceOperation method => method.Method, IPropertyReferenceOperation property => property.Property, IFieldReferenceOperation field => field.Field, _ => null };
                if (member == null) return;
                var type = member.ContainingType?.ToDisplayString(); var assembly = member.ContainingAssembly?.Name; var name = member.Name;
                string replacement = null; var outside = false;
                if (assembly is "Google.Play.Games" && type is "GooglePlayGames.PlayGamesPlatform" or "GooglePlayGames.BasicApi.IPlayGamesClient" or "GooglePlayGames.Android.AndroidClient") {
                    replacement = name switch {
                        "ReportProgress" or "UnlockAchievement" or "IncrementAchievement" or "SetStepsAtLeast" => "AchievementSdk.UnlockAsync or AchievementSdk.IncrementAsync(totalSteps)",
                        "LoadAchievements" => "AchievementCloudSdk.LoadAsync", "ShowAchievementsUI" => "AchievementCloudSdk.ShowAsync", _ => null
                    };
                    outside = name is "RevealAchievement" or "ResetAllAchievements";
                }
                if (assembly is "Apple.GameKit") {
                    if (type is "Apple.GameKit.GKAchievement") {
                        replacement = name switch { "Report" or "PercentComplete" or "Init" => "AchievementSdk.UnlockAsync or AchievementSdk.IncrementAsync(totalSteps)", "LoadAchievements" => "AchievementCloudSdk.LoadAsync", _ => null };
                        outside = name is "ResetAchievements";
                    }
                    if (type is "Apple.GameKit.GKAchievementDescription" && name is "LoadAchievementDescriptions" or "LoadImage") replacement = "AchievementCloudSdk.LoadAsync";
                    if (type is "Apple.GameKit.GKGameCenterViewController" && name is "InitWithAchievement" or "InitWithAchievementID") replacement = "AchievementCloudSdk.ShowAsync";
                    if (type is "Apple.GameKit.GKGameCenterViewControllerState" && name is "Achievements") replacement = "AchievementCloudSdk.ShowAsync";
                }
                if (assembly != null && assembly.StartsWith("UnityEngine", StringComparison.Ordinal)) {
                    if (type is "UnityEngine.Social" or "UnityEngine.SocialPlatforms.ISocialPlatform" or "UnityEngine.SocialPlatforms.GameCenter.GameCenterPlatform") replacement = name switch {
                        "ReportProgress" or "CreateAchievement" => "AchievementSdk.UnlockAsync or AchievementSdk.IncrementAsync(totalSteps)",
                        "LoadAchievements" or "LoadAchievementDescriptions" => "AchievementCloudSdk.LoadAsync", "ShowAchievementsUI" => "AchievementCloudSdk.ShowAsync", _ => null
                    };
                    if (type is "UnityEngine.SocialPlatforms.IAchievement" && name is "ReportProgress" or "percentCompleted") replacement = "AchievementSdk.UnlockAsync or AchievementSdk.IncrementAsync(totalSteps)";
                }
                if (outside) context.ReportDiagnostic(Diagnostic.Create(raw, context.Operation.Syntax.GetLocation(), member.ToDisplayString()));
                else if (replacement != null) context.ReportDiagnostic(Diagnostic.Create(wrapped, context.Operation.Syntax.GetLocation(), replacement, member.ToDisplayString()));
            }
        }

    }
}