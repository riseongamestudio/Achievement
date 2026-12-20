using NUnit.Framework;
namespace RiseOn.Achievement.Cloud.Tests {
    public sealed class DebugModuleTests {
        [TestCase("5.0.0", true), TestCase("5.9.9", true), TestCase("3.0.1", false), TestCase("4.0.0", false), TestCase("6.0.0-preview.1", false), TestCase(null, false), TestCase("", false), TestCase("5.0.1", true), TestCase("5.1.0-preview.1", true), TestCase("5.0.0-preview.1", false), TestCase("5.0.1+build.1", true), TestCase("4.9.9", false), TestCase("6.0.0", false), TestCase("invalid", false)]
        public void SettingsMatchSupportedDebugRange(string version, bool supported) { Assert.That(Editor.DebugModule.Supports(version), Is.EqualTo(supported)); }
    }
}