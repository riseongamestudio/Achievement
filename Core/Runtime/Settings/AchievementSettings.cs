using System;
using System.Collections.Generic;
using RiseOn.Bootstrapper;
using UnityEngine;
namespace RiseOn.Achievement {
    [Serializable] internal sealed class AchievementDefinition {
        [SerializeField] internal string symbol = "FirstWin";
        [SerializeField] internal string guid = Guid.NewGuid().ToString("N");
        [SerializeField] internal long target = 1;
        [SerializeField] internal bool hidden;
        [SerializeField] internal int schema = 1;
        [SerializeField, HideInInspector] internal string appliedSymbol;
        [SerializeField, HideInInspector] internal string previousSymbol;
        [SerializeField, HideInInspector] internal long appliedTarget;
        [SerializeField, HideInInspector] internal int appliedSchema;
    }
    internal sealed class AchievementSettings : ScriptableObject {
        internal const string AssetPath = "Assets/RiseOn/Achievement/Resources/RiseOnAchievementSettings.asset";
        internal const string GeneratedDirectory = "Assets/RiseOn/Achievement/Generated";
        [SerializeField] internal List<AchievementDefinition> definitions = new();
        [SerializeField, HideInInspector] internal string stateGuid = Guid.NewGuid().ToString("N");
        [SerializeField] internal BootStepSettings boot = DefaultBoot();
        [SerializeField, HideInInspector] internal string appliedAuthoring;
        internal static AchievementSettings Current => Resources.Load<AchievementSettings>("RiseOnAchievementSettings");
        internal static BootStepSettings DefaultBoot() {
            var settings = new BootStepSettings(); settings.Stages.Add(new BootStageSettings("LoadLocal", "Loading achievements")); settings.Actions.Clear(); return settings;
        }
    }
}