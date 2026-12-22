using System;
using RiseOn.Core;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using Apple.Core;
using Apple.Core.Runtime;
using Apple.GameKit;
using RiseOn.Auth;
using UnityEngine;
namespace RiseOn.Achievement.Cloud.GameKit {
    internal sealed class GameKitCloud : ICloudPlatform {
        private static bool showing;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Register() { AchievementCloudSdk.gameKitPlatform = () => new GameKitCloud(); showing = false; }
        private static Result<CloudCode> Error(Exception error, string operation) {
            if (error is GameKitException native) return CloudResults.Of(CloudCode.NativeFailure, operation, native.NSError.LocalizedDescription, native.NSError.Domain, native.NSError.Code.ToString(), error);
            return CloudResults.Of(CloudCode.NativeFailure, operation, error.Message, error.GetType().FullName, exception: error);
        }
        public async UniTask<Result<CloudCode>> Report(CloudMapping mapping, long steps, bool banner) {
            try {
                using var achievement = GKAchievement.Init(mapping.ios);
                achievement.PercentComplete = CloudReceipt.Percent(steps, mapping.target); achievement.ShowCompletionBanner = banner;
                using var values = new NSMutableArray<GKAchievement>(new[] { achievement });
                await GKAchievement.Report(values);
                return CloudResults.Of(CloudCode.Success, "Report");
            } catch (Exception error) { return Error(error, "Report"); }
        }
        public async UniTask<NativeLoad> Load(bool force) {
            var rows = new Dictionary<string, NativeAchievement>(StringComparer.Ordinal);
            Result<CloudCode> definitionError = null, stateError = null;
            try {
                using var descriptions = await GKAchievementDescription.LoadAchievementDescriptions();
                if (descriptions != null) foreach (var description in descriptions) {
                    using (description) {
                        var row = new NativeAchievement { id = description.Identifier, name = description.Title, before = description.UnachievedDescription, after = description.AchievedDescription, points = description.MaximumPoints, hidden = description.IsHidden, source = "GameCenter", fresh = null };
                        rows[row.id] = row;
                        Texture2D image = null;
                        try { image = await description.LoadImage(); row.image = image == null ? null : image.EncodeToPNG(); }
                        catch (Exception error) { row.imageError = Error(error, "LoadImage"); }
                        finally { if (image != null) UnityEngine.Object.Destroy(image); }
                    }
                }
            } catch (Exception error) { definitionError = Error(error, "LoadDescriptions"); }
            try {
                using var achievements = await GKAchievement.LoadAchievements();
                if (achievements != null) foreach (var achievement in achievements) {
                    using (achievement) {
                        if (!rows.TryGetValue(achievement.Identifier, out var row)) rows[achievement.Identifier] = row = new NativeAchievement { id = achievement.Identifier, source = "GameCenter", fresh = null };
                        row.percent = achievement.PercentComplete; row.completed = achievement.IsCompleted;
                    }
                }
            } catch (Exception error) { stateError = Error(error, "LoadStates"); }
            foreach (var row in rows.Values) { row.definitionError = definitionError; row.stateError = stateError; }
            return new(definitionError ?? stateError ?? CloudResults.Of(CloudCode.Success, "Load"), rows.Values.ToArray());
        }
        public async UniTask<Result<CloudCode>> Show() {
            if (showing) return CloudResults.Of(CloudCode.Busy, "Show", "The achievements UI is already open.");
            showing = true;
            try {
                using var controller = GKGameCenterViewController.InitWithState(GKGameCenterViewControllerState.Achievements);
                await controller.Present();
                return CloudResults.Of(CloudCode.Closed, "Show");
            } catch (Exception error) { return Error(error, "Show"); }
            finally { showing = false; }
        }
        public void Dispose() { }
    }
}