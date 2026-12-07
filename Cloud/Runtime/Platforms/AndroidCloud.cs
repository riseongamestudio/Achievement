#if UNITY_ANDROID
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using RiseOn.Auth;
using UnityEngine;
namespace RiseOn.Achievement.Cloud {
    internal sealed class AndroidCloud : ICloudPlatform {
        private static async Task<(CloudResult result, string json)> Call(string operation, params object[] args) {
            var completed = new TaskCompletionSource<(CloudResult, string)>();
            Callback callback = null;
            try {
                callback = new Callback(operation, completed);
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                using var bridge = new AndroidJavaClass("com.riseon.achievementcloud.AchievementBridge");
                var arguments = new List<object> { activity }; arguments.AddRange(args); arguments.Add(callback);
                bridge.CallStatic(operation, arguments.ToArray()); return await completed.Task;
            }
            catch (Exception error) { return (new(CloudCode.NativeFailure, operation, AuthPlatform.Android, error.Message, error.GetType().FullName, error: error), null); }
            finally { GC.KeepAlive(callback); }
        }
        public async Task<CloudResult> Report(CloudMapping mapping, long steps, bool banner) { return (await Call("report", mapping.android, checked((int)steps), checked((int)mapping.target))).result; }
        public async Task<NativeLoad> Load(bool force) {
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
            } catch (Exception error) { return new(new(CloudCode.NativeFailure, "Load", AuthPlatform.Android, error.Message, "PlayGames.Payload", error: error)); }
        }
        public async Task<CloudResult> Show() { return (await Call("show")).result; }
        public void Dispose() { }
        private sealed class Callback : AndroidJavaProxy {
            private readonly string operation;
            private readonly TaskCompletionSource<(CloudResult, string)> completed;
            internal Callback(string operation, TaskCompletionSource<(CloudResult, string)> completed) : base("com.riseon.achievementcloud.AchievementBridge$Callback") { this.operation = operation; this.completed = completed; }
            [UnityEngine.Scripting.Preserve]
            public void complete(string json, string domain, string code, string message) {
                var result = domain == null ? new CloudResult(operation is "show" ? CloudCode.Closed : CloudCode.Success, operation, AuthPlatform.Android) : new CloudResult(code switch { "InvalidMapping" => CloudCode.InvalidMapping, "Busy" => CloudCode.Busy, "Canceled" or "16" => CloudCode.Canceled, _ => CloudCode.NativeFailure }, operation, AuthPlatform.Android, message, domain, code);
                CloudThread.Post(() => completed.TrySetResult((result, json)));
            }
        }
    }
}
#endif