using System;
using System.Collections.Generic;
namespace RiseOn.Achievement {
    // Public concrete JSON models are consumed by Data's generated codec and migration tools.
    public sealed class AchievementState {
        public Dictionary<string, AchievementProgress> Entries = new();
    }
    public sealed class AchievementProgress {
        public long Steps;
        public long Target;
        public int Schema;
    }
    public sealed class AchievementEntry {
        public AchievementKey Key { get; }
        public long Steps { get; }
        public bool Completed => Steps == Key.Target;
        public bool Visible => !Key.Hidden || Steps > 0;
        internal AchievementEntry(AchievementKey key, long steps) { Key = key; Steps = steps; }
    }
}