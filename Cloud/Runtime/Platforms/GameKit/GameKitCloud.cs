using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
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
        private static CloudResult Error(Exception error, string operation) {
            if (error is GameKitException native) return new(CloudCode.NativeFailure, operation, AuthPlatform.IOS, native.NSError.LocalizedDescription, native.NSError.Domain, native.NSError.Code.ToString(), error);
            return new(CloudCode.NativeFailure, operation, AuthPlatform.IOS, error.Message, error.GetType().FullName, error: error);
        }
        public async Task<CloudResult> Report(CloudMapping mapping, long steps, bool banner) {
            try {
                using var achievement = GKAchievement.Init(mapping.ios);
                achievement.PercentComplete = CloudReceipt.Percent(steps, mapping.target); achievement.ShowCompletionBanner = banner;
                using var values = new NSMutableArray<GKAchievement>(new[] { achievement });
                await GKAchievement.Report(values);
                return new(CloudCode.Success, "Report", AuthPlatform.IOS);
            } catch (Exception error) { return Error(error, "Report"); }
        }
        public async Task<NativeLoad> Load(bool force) {
            var rows = new Dictionary<string, NativeAchievement>(StringComparer.Ordinal);
            CloudResult definitionError = null, stateError = null;
            try {
                using var descriptions = await GKAchievementDescription.LoadAchievementDescriptions();
                if (descriptions != null) foreach (var description in descriptions) {
                    using (description) {
                        var row = new NativeAchievement { Id = description.Identifier, Name = description.Title, Before = description.UnachievedDescription, After = description.AchievedDescription, Points = description.MaximumPoints, Hidden = description.IsHidden, Source = "GameCenter", Fresh = null };
                        rows[row.Id] = row;
                        Texture2D image = null;
                        try { image = await description.LoadImage(); row.Image = image == null ? null : image.EncodeToPNG(); }
                        catch (Exception error) { row.ImageError = Error(error, "LoadImage"); }
                        finally { if (image != null) UnityEngine.Object.Destroy(image); }
                    }
                }
            } catch (Exception error) { definitionError = Error(error, "LoadDescriptions"); }
            try {
                using var achievements = await GKAchievement.LoadAchievements();
                if (achievements != null) foreach (var achievement in achievements) {
                    using (achievement) {
                        if (!rows.TryGetValue(achievement.Identifier, out var row)) rows[achievement.Identifier] = row = new NativeAchievement { Id = achievement.Identifier, Source = "GameCenter", Fresh = null };
                        row.Percent = achievement.PercentComplete; row.Completed = achievement.IsCompleted;
                    }
                }
            } catch (Exception error) { stateError = Error(error, "LoadStates"); }
            foreach (var row in rows.Values) { row.DefinitionError = definitionError; row.StateError = stateError; }
            return new(definitionError ?? stateError ?? new(CloudCode.Success, "Load", AuthPlatform.IOS), rows.Values.ToArray());
        }
        public async Task<CloudResult> Show() {
            if (showing) return new(CloudCode.Busy, "Show", AuthPlatform.IOS, "The achievements UI is already open.");
            showing = true;
            try {
                using var controller = GKGameCenterViewController.InitWithState(GKGameCenterViewControllerState.Achievements);
                await controller.Present();
                return new(CloudCode.Closed, "Show", AuthPlatform.IOS);
            } catch (Exception error) { return Error(error, "Show"); }
            finally { showing = false; }
        }
        public void Dispose() { }
    }
}