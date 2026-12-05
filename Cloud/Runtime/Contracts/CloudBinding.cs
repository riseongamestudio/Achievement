using System;
using System.Linq;
using RiseOn.Data;
namespace RiseOn.Achievement.Cloud {
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public sealed class CloudMapping {
        internal readonly Guid key;
        internal readonly long target;
        internal readonly int schema;
        internal readonly string android;
        internal readonly string ios;
        public CloudMapping(Guid key, long target, int schema, string android, string ios) { this.key = key; this.target = target; this.schema = schema; this.android = android; this.ios = ios; }
        internal string Id(RiseOn.Auth.AuthPlatform platform) { return platform switch { RiseOn.Auth.AuthPlatform.Android => android, RiseOn.Auth.AuthPlatform.IOS => ios, _ => throw new ArgumentOutOfRangeException(nameof(platform), platform, "Unsupported achievement platform.") }; }
        internal string ReceiptId(RiseOn.Auth.AuthPlatform platform) { return $"{platform}/{key:N}/{Id(platform)}/{target}/{schema}"; }
    }
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public static class CloudBinding {
        internal static DataKey<AchievementState> StateKey { get; private set; }
        internal static CloudMapping[] Mappings { get; private set; }
        internal static string Fingerprint { get; private set; }
        internal static bool Banner { get; private set; }
        public static void RegisterGenerated(DataKey<AchievementState> stateKey, CloudMapping[] mappings, string fingerprint, bool banner) {
            if (stateKey == null || mappings == null || mappings.Any(x => x == null || x.key == Guid.Empty || x.target < 1 || x.schema < 1) || mappings.Select(x => x.key).Distinct().Count() != mappings.Length) throw new ArgumentException("Cloud bindings need unique core keys and an Achievement state slot.");
            StateKey = stateKey; Mappings = (CloudMapping[])mappings.Clone(); Fingerprint = fingerprint; Banner = banner;
        }
        internal static void Clear() { StateKey = null; Mappings = null; Fingerprint = null; }
    }
}