using System;
using System.Collections.Generic;
using RiseOn.Bootstrapper;
using UnityEngine;
namespace RiseOn.Achievement.Cloud {
    [Serializable] internal sealed class MappingSettings {
        [SerializeField] internal string key;
        [SerializeField] internal string androidId;
        [SerializeField] internal string androidConstant;
        [SerializeField] internal string iosId;
    }
    internal sealed class AchievementCloudSettings : ScriptableObject {
        internal const string AssetPath = "Assets/RiseOn/Achievement.Cloud/Resources/RiseOnAchievementCloudSettings.asset";
        internal const string GeneratedDirectory = "Assets/RiseOn/Achievement.Cloud/Generated";
        [SerializeField] internal List<MappingSettings> mappings = new();
        [SerializeField] internal bool gameCenterBanner;
        [SerializeField] internal BootStepSettings boot = DefaultBoot();
        [SerializeField, HideInInspector] internal string fingerprint;
        [SerializeField, HideInInspector] internal string appliedAuthoring;
        internal static AchievementCloudSettings Current => Resources.Load<AchievementCloudSettings>("RiseOnAchievementCloudSettings");
        internal static BootStepSettings DefaultBoot() { var value = new BootStepSettings(); value.Stages.Add(new BootStageSettings("Bind", "Preparing platform achievements")); value.Actions.Clear(); return value; }
    }
}