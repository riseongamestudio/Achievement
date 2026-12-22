using System;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using RiseOn.Auth;
using RiseOn.Bootstrap;
using RiseOn.Core;
using UnityEngine;
namespace RiseOn.Achievement.Cloud {
    public static partial class AchievementCloudSdk {
        public static AchievementCloudBootStep Boot { get; } = new();
        private static CloudSession session;
        private static IDisposable local;
        private static Action<AuthState> auth;
        internal static Func<ICloudPlatform> editorPlatform;
        internal static Func<ICloudPlatform> gameKitPlatform;
        internal static CloudRetryResult Diagnostics => session?.Last;
        private static bool unsupportedReported;
        private static bool notSetUp;
        private static bool notSetUpReported;
        internal static bool Supported => Application.platform is RuntimePlatform.Android or RuntimePlatform.IPhonePlayer or RuntimePlatform.WindowsEditor or RuntimePlatform.OSXEditor or RuntimePlatform.LinuxEditor;
        private static CloudResult Unavailable(string operation) { return new(notSetUp ? CloudCode.NotReady : Supported ? CloudCode.NotInitialized : CloudCode.Unsupported, operation, detail: notSetUp ? "Platform achievements are not set up in this build; local progress is retained for later sync." : Supported ? "Run AchievementCloudSdk.Boot first." : "Achievement.Cloud supports Android, iOS, and Editor simulation; local achievements remain available."); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { unsupportedReported = false; notSetUpReported = false; Shutdown(); CloudBinding.Clear(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Capture() { CloudThread.Capture(); }
        internal static CloudResult Open() {
            CloudThread.Capture(); Shutdown();
            if (!Supported) {
                var result = Unavailable("Boot");
                if (!unsupportedReported) { unsupportedReported = true; UnityEngine.Debug.LogError(result.Detail); }
                return result;
            }
            var settings = AchievementCloudSettings.Current;
            if (!Application.isEditor && !HasPlatformMapping(settings, AuthSdk.State.Platform)) {
                notSetUp = true;
                if (!notSetUpReported) {
                    notSetUpReported = true;
                    if (AuthSdk.State.Status is not AuthStatus.LocalOnly || AuthSdk.State.Code is not AuthCode.Configuration) UnityEngine.Debug.LogWarning("RiseOn Achievement.Cloud: Platform achievements are not set up in this build; local progress is retained for later sync.");
                }
                return Unavailable("Boot");
            }
            if (CloudBinding.StateKey == null || CloudBinding.Mappings == null || settings == null || settings.fingerprint != CloudBinding.Fingerprint) return new(CloudCode.InvalidMapping, "Boot", detail: "Create and Apply Achievement.Cloud bindings.");
            var snapshot = AchievementSdk.Load(); if (!snapshot.Result.IsSuccess) return new(CloudCode.DataFailure, "Boot", detail: snapshot.Result.ToString());
            try {
                session = new(CreatePlatform(), CloudBinding.StateKey, CloudBinding.Mappings, CloudBinding.Banner, CloudIdentity.Read, Validate);
                local = AchievementSdk.ObserveChanges(_ => session?.Trigger());
                auth = _ => session?.Trigger();
                AuthSdk.StateChanged += auth; session.Trigger();
                Application.focusChanged += Focus; Application.quitting += Shutdown;
                _ = AwaitBoot(session, BootstrapSdk.WhenReady());
                return new(CloudCode.Success, "Boot", AuthSdk.State.Platform);
            } catch (Exception error) { Shutdown(); return new(CloudCode.InvalidMapping, "Boot", detail: error.Message, error: error); }
            static ICloudPlatform CreatePlatform() {
                switch (Application.platform) {
                    case RuntimePlatform.WindowsEditor: case RuntimePlatform.OSXEditor: case RuntimePlatform.LinuxEditor: return editorPlatform?.Invoke() ?? throw new InvalidOperationException("The Achievement.Cloud Editor simulation is unavailable.");
                    case RuntimePlatform.Android:
#if UNITY_ANDROID
                        return new AndroidCloud();
#else
                        throw new InvalidOperationException("The Android achievement adapter is not compiled.");
#endif
                    case RuntimePlatform.IPhonePlayer: return gameKitPlatform?.Invoke() ?? throw new InvalidOperationException("Install Apple GameKit 4.1.0 and Core 3.3.0.");
                    default: return new UnsupportedCloud();
                }
            }
            static async Task AwaitBoot(CloudSession target, UniTask completed) { try { await completed; target.Ready(); } catch (OperationCanceledException) { } catch (Exception error) { UnityEngine.Debug.LogException(error); } }
            static async Task<CloudResult> Validate(long generation) {
                var result = await AuthSdk.ValidateSessionAsync(generation);
                return result.IsSuccess ? new(CloudCode.Success, "ValidateSession", result.Value.Platform) : new(CloudCode.StaleSession, "ValidateSession", AuthSdk.State.Platform, result.Error.Message, result.Error.VendorDomain, result.Error.VendorCode);
            }
        }
        public static Task<CloudRetryResult> RetryPendingAsync(CancellationToken token = default) { return CloudThread.Call(() => token.IsCancellationRequested ? Task.FromResult(new CloudRetryResult(new(CloudCode.Canceled, "Retry"))) : session == null ? Task.FromResult(new CloudRetryResult(Unavailable("Retry"))) : CloudThread.Wait(session.Retry(), token, () => new CloudRetryResult(new(CloudCode.Canceled, "Retry")))); }
        public static Task<CloudLoadResult> LoadAsync(bool forceReload = false, CancellationToken token = default) { return CloudThread.Call(() => token.IsCancellationRequested ? Task.FromResult(new CloudLoadResult(new(CloudCode.Canceled, "Load"))) : session == null ? Task.FromResult(new CloudLoadResult(Unavailable("Load"))) : CloudThread.Wait(session.Load(forceReload), token, () => new CloudLoadResult(new(CloudCode.Canceled, "Load")))); }
        public static Task<CloudResult> ShowAsync(CancellationToken token = default) { return CloudThread.Call(() => token.IsCancellationRequested ? Task.FromResult(new CloudResult(CloudCode.Canceled, "Show")) : session == null ? Task.FromResult(Unavailable("Show")) : CloudThread.Wait(PlannedLeave.During(session.Show()), token, () => new CloudResult(CloudCode.Canceled, "Show"))); }
        private static void Focus(bool focused) { if (focused) session?.Trigger(); }
        internal static bool HasPlatformMapping(AchievementCloudSettings settings, AuthPlatform platform) {
            return settings != null && settings.mappings.Exists(row => platform switch {
                AuthPlatform.Android => !string.IsNullOrWhiteSpace(row.androidId) || !string.IsNullOrWhiteSpace(row.androidConstant),
                AuthPlatform.IOS => !string.IsNullOrWhiteSpace(row.iosId),
                _ => false
            });
        }
        internal static void Shutdown() { notSetUp = false; Application.focusChanged -= Focus; Application.quitting -= Shutdown; local?.Dispose(); if (auth != null) AuthSdk.StateChanged -= auth; local = null; auth = null; session?.Dispose(); session = null; }
    }
}