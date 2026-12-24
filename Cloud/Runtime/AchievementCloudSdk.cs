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
        private static Action<AchievementChange> local;
        private static Action<AuthState> auth;
        internal static Func<ICloudPlatform> editorPlatform;
        internal static Func<ICloudPlatform> gameKitPlatform;
        internal static CloudRetryState Diagnostics => session?.Last;
        public static bool IsReady => session != null;
        private static bool unsupportedReported;
        private static bool notSetUp;
        private static bool notSetUpReported;
        internal static bool Supported => Application.platform is RuntimePlatform.Android or RuntimePlatform.IPhonePlayer or RuntimePlatform.WindowsEditor or RuntimePlatform.OSXEditor or RuntimePlatform.LinuxEditor;
        private static Result<CloudCode> Unavailable(string operation) { return CloudResults.Of(notSetUp ? CloudCode.NotReady : Supported ? CloudCode.NotInitialized : CloudCode.Unsupported, operation, message: notSetUp ? "Platform achievements are not set up in this build; local progress is retained for later sync." : Supported ? "Run AchievementCloudSdk.Boot first." : "Achievement.Cloud supports Android, iOS, and Editor simulation; local achievements remain available."); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { unsupportedReported = false; notSetUpReported = false; Shutdown(); CloudBinding.Clear(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Capture() { CloudThread.Capture(); }
        internal static Result<CloudCode> Open() {
            CloudThread.Capture(); Shutdown();
            if (!Supported) {
                var result = Unavailable("Boot");
                if (!unsupportedReported) { unsupportedReported = true; UnityEngine.Debug.LogError(result.Error.Message); }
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
            if (CloudBinding.StateKey == null || CloudBinding.Mappings == null || settings == null || settings.fingerprint != CloudBinding.Fingerprint) return CloudResults.Of(CloudCode.InvalidMapping, "Boot", message: "Create and Apply Achievement.Cloud bindings.");
            var snapshot = AchievementSdk.Load(); if (!snapshot.IsSuccess) return CloudResults.Of(CloudCode.DataFailure, "Boot", message: snapshot.ToString());
            try {
                session = new(CreatePlatform(), CloudBinding.StateKey, CloudBinding.Mappings, CloudBinding.Banner, CloudIdentity.Read, Validate);
                local = _ => session?.Trigger();
                AchievementSdk.Changed += local;
                auth = _ => session?.Trigger();
                AuthSdk.StateChanged += auth; session.Trigger();
                Application.focusChanged += Focus; Application.quitting += Shutdown;
                _ = AwaitBoot(session, BootstrapSdk.WhenReady());
                return CloudResults.Of(CloudCode.Success, "Boot");
            } catch (Exception error) { Shutdown(); return CloudResults.Of(CloudCode.InvalidMapping, "Boot", message: error.Message, exception: error); }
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
            static async Task<Result<CloudCode>> Validate(long generation) {
                var result = await AuthSdk.ValidateSessionAsync(generation);
                return result.IsSuccess ? CloudResults.Of(CloudCode.Success, "ValidateSession") : CloudResults.Of(CloudCode.StaleSession, "ValidateSession", result.Error.Message, result.Error.VendorDomain, result.Error.VendorCode);
            }
        }
        /// <summary>Sends progress the platform has not acknowledged yet. Read <see cref="CloudRetryState.Keys"/> for each achievement.</summary>
        public static async UniTask<CloudRetryState> RetryPendingAsync(CancellationToken token = default) {
            await WaitForBootAsync(token);
            return session == null ? new(Unavailable(nameof(RetryPendingAsync))) : await CloudThread.Wait(session.Retry(), token);
        }
        public static async UniTask<CloudLoadState> LoadAsync(bool forceReload = false, CancellationToken token = default) {
            await WaitForBootAsync(token);
            return session == null ? new(Unavailable(nameof(LoadAsync))) : await CloudThread.Wait(session.Load(forceReload), token);
        }
        public static async UniTask<Result<CloudCode>> ShowAsync(CancellationToken token = default) {
            await WaitForBootAsync(token);
            return session == null ? Unavailable(nameof(ShowAsync)) : await CloudThread.Wait(Show(), token);

            // The mark stays until the screen closed, also when the caller stops waiting.
            static async Task<Result<CloudCode>> Show() {
                using var leave = PlannedLeave.Begin();
                return await session.Show();
            }
        }
        // A call made before the pack is open waits for its boot step.
        private static async UniTask WaitForBootAsync(CancellationToken token) {
            await UniTask.SwitchToMainThread(token);
            token.ThrowIfCancellationRequested();
            if (session != null || Boot.Result != null) return;
            try { await Boot.WhenReady(token); }
            catch (InvalidOperationException) { } // The running boot has no Achievement.Cloud step.
        }
        private static void Focus(bool focused) { if (focused) session?.Trigger(); }
        internal static bool HasPlatformMapping(AchievementCloudSettings settings, AuthPlatform platform) {
            return settings != null && settings.mappings.Exists(row => platform switch {
                AuthPlatform.Android => !string.IsNullOrWhiteSpace(row.androidId) || !string.IsNullOrWhiteSpace(row.androidConstant),
                AuthPlatform.IOS => !string.IsNullOrWhiteSpace(row.iosId),
                _ => false
            });
        }
        internal static void Shutdown() { notSetUp = false; Application.focusChanged -= Focus; Application.quitting -= Shutdown; if (local != null) AchievementSdk.Changed -= local; if (auth != null) AuthSdk.StateChanged -= auth; local = null; auth = null; session?.Dispose(); session = null; }
    }
}