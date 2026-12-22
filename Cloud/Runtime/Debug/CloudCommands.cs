using System.Threading.Tasks;
using RiseOn.Debug;
using UnityEngine.UIElements;
namespace RiseOn.Achievement.Cloud {
    internal static partial class CloudCommands {
        [DebugElement("Inspect pending achievements", Category = "Achievement.Cloud")]
        private static VisualElement DebugCloud() {
            var view = new VisualElement(); var rows = new Label(); view.Add(rows);
            rows.schedule.Execute(() => {
                var last = AchievementCloudSdk.Diagnostics; rows.text = last?.ToString() ?? "Not initialized";
                if (last != null) foreach (var row in last.Keys) rows.text += $"\n{row.Key:N}: local {row.LocalSteps}, ACK {row.AcknowledgedSteps}, pending {row.Pending}, {row}";
            }).Every(250);
            view.Add(new Button(async () => rows.text = (await AchievementCloudSdk.RetryPendingAsync()).ToString()) { text = "Retry pending" });
            view.Add(new Button(async () => rows.text = (await AchievementCloudSdk.LoadAsync(true)).ToString()) { text = "Load platform data" });
            view.Add(new Button(async () => rows.text = (await AchievementCloudSdk.ShowAsync()).ToString()) { text = "Show achievements" });
            return view;
        }
    }
}