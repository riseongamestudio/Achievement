using System;
using RiseOn.Core;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
namespace RiseOn.Achievement.Cloud {
    internal sealed class NativeAchievement {
        internal string id, name, before, after, imageUri, source;
        internal byte[] image;
        internal long? points, steps, target;
        internal bool? hidden, completed, fresh;
        internal double? percent;
        internal DateTimeOffset observedAt = DateTimeOffset.UtcNow;
        internal Result<CloudCode> definitionError, stateError, imageError;
    }
    internal sealed class NativeLoad {
        internal readonly Result<CloudCode> result;
        internal readonly IReadOnlyList<NativeAchievement> values;
        internal NativeLoad(Result<CloudCode> result, IReadOnlyList<NativeAchievement> values = null) { this.result = result; this.values = values ?? Array.Empty<NativeAchievement>(); }
    }
    internal interface ICloudPlatform : IDisposable {
        UniTask<Result<CloudCode>> Report(CloudMapping mapping, long steps, bool banner);
        UniTask<NativeLoad> Load(bool force);
        UniTask<Result<CloudCode>> Show();
    }
    internal sealed class UnsupportedCloud : ICloudPlatform {
        private static Result<CloudCode> Error(string operation) { return CloudResults.Of(CloudCode.Unsupported, operation, message: "Achievement cloud is supported on Android, iOS, and the Editor simulation."); }
        public UniTask<Result<CloudCode>> Report(CloudMapping mapping, long steps, bool banner) { return UniTask.FromResult(Error("Report")); }
        public UniTask<NativeLoad> Load(bool force) { return UniTask.FromResult(new NativeLoad(Error("Load"))); }
        public UniTask<Result<CloudCode>> Show() { return UniTask.FromResult(Error("Show")); }
        public void Dispose() { }
    }
}