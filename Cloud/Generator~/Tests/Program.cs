using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using RiseOn.Achievement.Cloud.Generator;
internal static class Program {
    private static int count;
    private static int Main() {
        try {
            var platform = Reference("Google.Play.Games", "namespace GooglePlayGames { public class PlayGamesPlatform { public void ReportProgress() {} public void LoadAchievements() {} public void ShowAchievementsUI() {} public void RevealAchievement() {} } }");
            var homonym = Reference("Homonym", "namespace GooglePlayGames { public class PlayGamesPlatform { public void ReportProgress() {} } }");
            var cloud = Reference("RiseOn.Achievement.Cloud", "public class CloudMarker {}");
            Check("using P = GooglePlayGames.PlayGamesPlatform; class C { void M(P p) { p.ReportProgress(); } }", "Game", platform, cloud, 1, "AchievementSdk");
            Check("using P = GooglePlayGames.PlayGamesPlatform; class C { void M(P p) { System.Action a = p.LoadAchievements; } }", "Game", platform, cloud, 1, "LoadAsync");
            Check("class C { void M(GooglePlayGames.PlayGamesPlatform p) { p.ShowAchievementsUI(); } }", "Game", platform, cloud, 1, "ShowAsync");
            Check("class C { void M(GooglePlayGames.PlayGamesPlatform p) { p.RevealAchievement(); } }", "Game", platform, cloud, 1, "outside", "ROAC002");
            Check("class C { void M(GooglePlayGames.PlayGamesPlatform p) { p.ReportProgress(); } }", "Game", platform, null, 0);
            Check("class C { void M(GooglePlayGames.PlayGamesPlatform p) { p.ReportProgress(); } }", "Game", homonym, cloud, 0);
            Check("class C { void M(GooglePlayGames.PlayGamesPlatform p) { p.ReportProgress(); } }", "RiseOn.Achievement.Cloud.GameKit", platform, cloud, 0);
            Check("class C { void M(GooglePlayGames.PlayGamesPlatform p) { p.ReportProgress(); } }", "RiseOn.Achievement.Cloud.GameKit.Other", platform, cloud, 1);
            Check("#pragma warning disable ROAC001 // The platform-only fixture deliberately bypasses the pack.\nclass C { void M(GooglePlayGames.PlayGamesPlatform p) { p.ReportProgress(); } }", "Game", platform, cloud, 0);
            var apple = Reference("Apple.GameKit", "namespace Apple.GameKit { public class GKAchievement { public static void Report() {} public static void ResetAchievements() {} public double PercentComplete {get;set;} } }");
            Check("class C { void M(Apple.GameKit.GKAchievement a) { a.PercentComplete=10; Apple.GameKit.GKAchievement.Report(); } }", "Game", apple, cloud, 2);
            Check("class C { void M() { Apple.GameKit.GKAchievement.ResetAchievements(); } }", "Game", apple, cloud, 1, "outside", "ROAC002");
            Check("#pragma warning disable ROAC002 // Reveal is platform-only.\nclass C { void M(GooglePlayGames.PlayGamesPlatform p) { p.RevealAchievement(); p.ReportProgress(); } }", "Game", platform, cloud, 1, "AchievementSdk");
            Check("#pragma warning disable ROAC001 // This fixture suppresses wrapper calls only.\nclass C { void M(GooglePlayGames.PlayGamesPlatform p) { p.ReportProgress(); p.RevealAchievement(); } }", "Game", platform, cloud, 1, "outside", "ROAC002");
            Check("#pragma warning disable ROAC002 // Reset is platform-only.\nclass C { void M(Apple.GameKit.GKAchievement a) { Apple.GameKit.GKAchievement.ResetAchievements(); a.PercentComplete=10; Apple.GameKit.GKAchievement.Report(); } }", "Game", apple, cloud, 2);
            Check("#pragma warning disable ROAC001\nclass C { void M() { Apple.GameKit.GKAchievement.Report(); Apple.GameKit.GKAchievement.ResetAchievements(); } }", "Game", apple, cloud, 1, "outside", "ROAC002");
            Check("class C { void M(GooglePlayGames.PlayGamesPlatform p) {\n#pragma warning disable ROAC002 // Reveal is platform-only.\np.RevealAchievement();\n#pragma warning restore ROAC002\np.RevealAchievement(); } }", "Game", platform, cloud, 1, "outside", "ROAC002");
            var descriptors = new AchievementCloudAnalyzer().SupportedDiagnostics;
            if (descriptors.Select(value => value.Id).Distinct().Count() != descriptors.Length) throw new Exception("Diagnostic IDs must be unique.");
            Console.WriteLine(count + " analyzer checks passed"); return 0;
        } catch (Exception error) { Console.Error.WriteLine(error); return 1; }
        static MetadataReference Reference(string name, string source) {
            using var memory = new MemoryStream(); var compilation = Compile(name, source, null, null); var result = compilation.Emit(memory);
            if (!result.Success) throw new Exception(string.Join("\n", result.Diagnostics)); return MetadataReference.CreateFromImage(memory.ToArray());
        }
        static void Check(string source, string name, MetadataReference native, MetadataReference cloud, int expected, string message = null, string id = "ROAC001") {
            var compilation = Compile(name, source, native, cloud);
            var errors = compilation.GetDiagnostics().Where(value => value.Severity is DiagnosticSeverity.Error).ToArray();
            if (errors.Length > 0) throw new Exception(string.Join("\n", errors.Select(value => value.ToString())));
            var diagnostics = compilation.WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new AchievementCloudAnalyzer())).GetAnalyzerDiagnosticsAsync().GetAwaiter().GetResult();
            if (diagnostics.Length != expected || diagnostics.Any(value => value.Id != id) || (message != null && diagnostics.Any(value => !value.GetMessage().Contains(message)))) throw new Exception("Unexpected diagnostics: " + string.Join("\n", diagnostics)); count++;
        }
    }
    private static CSharpCompilation Compile(string name, string source, MetadataReference native, MetadataReference cloud) {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")).Split(Path.PathSeparator).Select(path => MetadataReference.CreateFromFile(path)).Cast<MetadataReference>().ToList();
        if (native != null) references.Add(native); if (cloud != null) references.Add(cloud);
        return CSharpCompilation.Create(name, new[] { CSharpSyntaxTree.ParseText(source) }, references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

}