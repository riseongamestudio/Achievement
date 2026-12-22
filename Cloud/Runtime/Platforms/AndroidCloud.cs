#if UNITY_ANDROID
using System;
using RiseOn.Core;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json.Linq;
using RiseOn.Auth;
using UnityEngine;
namespace RiseOn.Achievement.Cloud {
    internal sealed class AndroidCloud : ICloudPlatform {
        private static async UniTask<(Result<CloudCode> result, string json)> Call(string operation, params object[] args) {
            var completed = new UniTaskCompletionSource<(Result<CloudCode>, string)>();
            Callback callback = null;
            try {
                callback = new Callback(operation, completed);
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                using var bridge = new AndroidJavaClass("com.riseon.achievementcloud.AchievementBridge");
                var arguments = new List<object> { activity }; arguments.AddRange(args); arguments.Add(callback);
                bridge.CallStatic(operation, arguments.ToArray()); return await completed.Task;
            }
            catch (Exception error) { return (CloudResults.Of(CloudCode.NativeFailure, operation, error.Message, error.GetType().FullName, exception: error), null); }
            finally { GC.KeepAlive(callback); }
        }
        public async UniTask<Result<CloudCode>> Report(CloudMapping mapping, long steps, bool banner) { return (await Call("report", mapping.android, checked((int)steps), checked((int)mapping.target))).result; }
        public async UniTask<NativeLoad> Load(bool force) {
            var response = await Call("load", force);
            if (!response.result.IsSuccess) return new(response.result);
            var rows = new List<NativeAchievement>();
            try {
                foreach (var item in JArray.Parse(response.json)) rows.Add(new NativeAchievement {
                    id = (string)item["id"], name = (string)item["name"], before = (string)item["description"], after = (string)item["description"],
                    imageUri = (string)item["image"], points = (long?)item["points"], hidden = (bool?)item["hidden"], steps = (long?)item["steps"], target = (long?)item["target"],
                    completed = (bool?)item["completed"], percent = (double?)item["percent"], fresh = (bool?)item["fresh"], source = "PlayGames"
                });
                return new(response.result, rows.AsReadOnly());
            } catch (Exception error) { return new(CloudResults.Of(CloudCode.NativeFailure, "Load", error.Message, "PlayGames.Payload", exception: error)); }
        }
        public async UniTask<Result<CloudCode>> Show() { return (await Call("show")).result; }
        public void Dispose() { }
        private sealed class Callback : AndroidJavaProxy {
            private readonly string operation;
            private readonly UniTaskCompletionSource<(Result<CloudCode>, string)> completed;
            internal Callback(string operation, UniTaskCompletionSource<(Result<CloudCode>, string)> completed) : base("com.riseon.achievementcloud.AchievementBridge$Callback") { this.operation = operation; this.completed = completed; }
            [UnityEngine.Scripting.Preserve]
            public void complete(string json, string domain, string code, string message) {
                var result = domain == null ? CloudResults.Of(operation is "show" ? CloudCode.Closed : CloudCode.Success, operation) : CloudResults.Of(code switch { "InvalidMapping" => CloudCode.InvalidMapping, "Busy" => CloudCode.Busy, "Canceled" or "16" => CloudCode.Canceled, _ => CloudCode.NativeFailure }, operation, message, domain, code);
                CloudThread.Post(() => completed.TrySetResult((result, json)));
            }
        }
    }
}
#endif