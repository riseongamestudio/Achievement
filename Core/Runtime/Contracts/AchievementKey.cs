using System;
namespace RiseOn.Achievement {
    public class AchievementKey {
        public Guid Id { get; }
        public string Name { get; }
        public long Target { get; }
        public bool Hidden { get; }
        public int Schema { get; }
        public AchievementKey(Guid id, string name, long target, bool hidden, int schema = 1) {
            if (id == Guid.Empty || string.IsNullOrWhiteSpace(name) || target < 1 || schema < 1) throw new ArgumentException("An achievement requires a stable GUID, name, positive target and schema.");
            Id = id; Name = name; Target = target; Hidden = hidden; Schema = schema;
        }
    }
    public sealed class ProgressAchievementKey : AchievementKey {
        public ProgressAchievementKey(Guid id, string name, long target, bool hidden, int schema = 1) : base(id, name, target, hidden, schema) {
            if (target <= 1) throw new ArgumentOutOfRangeException(nameof(target), "Progress achievements require more than one step.");
        }
    }
}