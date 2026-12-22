using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Achievement.Editor;
using UnityEditor;

namespace RiseOn.Achievement.Tests {
    public sealed class AchievementSimulationTests {
        [Test] public void SimulationIsEmbeddedWithoutAStandaloneMenuOrWindow() {
            Assert.That(typeof(EditorWindow).IsAssignableFrom(typeof(AchievementSimulation)), Is.False);
            var menus = typeof(AchievementSimulation).Assembly.GetTypes()
                .SelectMany(type => type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                .SelectMany(method => method.GetCustomAttributes<MenuItem>())
                .Select(menu => menu.menuItem);
            Assert.That(menus, Does.Not.Contain("RiseOn/Achievement/Simulation"));
        }

        [Test] public void CreatingPageControlsDoesNotOpenTheFixtureOrRequestARepaint() {
            var repaints = 0;
            var before = AchievementSdk.Load();
            var simulation = new AchievementSimulation(() => repaints++);
            var after = AchievementSdk.Load();
            Assert.That(simulation.Busy, Is.False);
            Assert.That(simulation.Status, Does.Contain("Open the Data fixture explicitly"));
            Assert.That(repaints, Is.Zero);
            Assert.That(after.Result.Code, Is.EqualTo(before.Result.Code));
            Assert.That(after.Version, Is.EqualTo(before.Version));
        }

        [Test] public async Task PendingActionSurvivesCollapsedPageAndRejectsDuplicateActions() {
            var repaints = 0;
            var calls = 0;
            var completion = new TaskCompletionSource<bool>();
            var simulation = new AchievementSimulation(() => repaints++);
            var pending = simulation.RunAsync(async () => { calls++; await completion.Task; });
            Assert.That(simulation.Busy, Is.True);
            await simulation.RunAsync(() => { calls++; return Task.CompletedTask; });
            Assert.That(calls, Is.EqualTo(1));
            // Collapsing the page stops Draw calls, but does not cancel the explicit operation.
            completion.SetResult(true);
            await pending;
            Assert.That(simulation.Busy, Is.False);
            Assert.That(repaints, Is.EqualTo(1));
            await simulation.RunAsync(() => { calls++; return Task.CompletedTask; });
            Assert.That(calls, Is.EqualTo(2));
            Assert.That(repaints, Is.EqualTo(2));
        }

        [Test] public async Task FailedActionRestoresControlsAndReportsErrorOnTheSettingsPage() {
            var repaints = 0;
            var simulation = new AchievementSimulation(() => repaints++);
            await simulation.RunAsync(() => Task.FromException(new InvalidOperationException("Fixture test failure")));
            Assert.That(simulation.Busy, Is.False);
            Assert.That(simulation.Status, Does.Contain("Fixture test failure"));
            Assert.That(repaints, Is.EqualTo(1));
            var called = false;
            await simulation.RunAsync(() => { called = true; return Task.CompletedTask; });
            Assert.That(called, Is.True);
            Assert.That(simulation.Busy, Is.False);
        }
    }
}