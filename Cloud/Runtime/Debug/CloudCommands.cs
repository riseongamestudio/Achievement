#if UNITY_EDITOR || DEBUG_TOOLS
using System.Threading.Tasks;
using RiseOn.Debug;
using UnityEngine.UIElements;
namespace RiseOn.Achievement.Cloud {
    public static partial class AchievementCloudSdk {
        [DebugElement("Achievement.Cloud / Pending achievements")]
        private static VisualElement DebugCloud() {
            var view = new VisualElement(); var rows = new Label(); view.Add(rows);
            rows.schedule.Execute(() => {
                var last = Diagnostics; rows.text = last?.Result.ToString() ?? "Not initialized";
                if (last != null) foreach (var row in last.Keys) rows.text += $"\n{row.Key:N}: local {row.LocalSteps}, ACK {row.AcknowledgedSteps}, pending {row.Pending}, {row.Result}";
            }).Every(250);
            view.Add(new Button(async () => rows.text = (await RetryPendingAsync()).Result.ToString()) { text = "Retry pending" });
            view.Add(new Button(async () => rows.text = (await LoadAsync(true)).Result.ToString()) { text = "Load platform data" });
            view.Add(new Button(async () => rows.text = (await ShowAsync()).ToString()) { text = "Show achievements" });
            return view;
        }
    }
}
#endif