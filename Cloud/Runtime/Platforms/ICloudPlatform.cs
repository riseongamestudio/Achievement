using System;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace RiseOn.Achievement.Cloud {
    internal sealed class NativeAchievement {
        internal string id, name, before, after, imageUri, source;
        internal byte[] image;
        internal long? points, steps, target;
        internal bool? hidden, completed, fresh;
        internal double? percent;
        internal DateTimeOffset observedAt = DateTimeOffset.UtcNow;
        internal CloudResult definitionError, stateError, imageError;
    }
    internal sealed class NativeLoad {
        internal readonly CloudResult result;
        internal readonly IReadOnlyList<NativeAchievement> values;
        internal NativeLoad(CloudResult result, IReadOnlyList<NativeAchievement> values = null) { this.result = result; this.values = values ?? Array.Empty<NativeAchievement>(); }
    }
    internal interface ICloudPlatform : IDisposable {
        Task<CloudResult> Report(CloudMapping mapping, long steps, bool banner);
        Task<NativeLoad> Load(bool force);
        Task<CloudResult> Show();
    }
    internal sealed class UnsupportedCloud : ICloudPlatform {
        private static CloudResult Error(string operation) { return new(CloudCode.Unsupported, operation, detail: "Achievement cloud is supported on Android, iOS, and the Editor simulation."); }
        public Task<CloudResult> Report(CloudMapping mapping, long steps, bool banner) { return Task.FromResult(Error("Report")); }
        public Task<NativeLoad> Load(bool force) { return Task.FromResult(new NativeLoad(Error("Load"))); }
        public Task<CloudResult> Show() { return Task.FromResult(Error("Show")); }
        public void Dispose() { }
    }
}