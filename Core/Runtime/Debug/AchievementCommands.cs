using System;
using System.Threading.Tasks;
using RiseOn.Debug;
using System.Linq;
using UnityEngine.UIElements;
namespace RiseOn.Achievement {
    internal static partial class AchievementCommands {
        [DebugElement("Inspect local achievements", Category = "Achievement")]
        private static VisualElement DebugAchievements() {
            var view = new VisualElement();
            var status = new Label(); view.Add(status);
            var rows = new VisualElement(); view.Add(rows);
            foreach (var key in AchievementCatalog.Definitions ?? Array.Empty<AchievementKey>()) {
                var label = new Label(); rows.Add(label);
                rows.Add(new Button(async () => status.text = (await AchievementSdk.UnlockAsync(key)).ToString()) { text = "Unlock " + key.Name });
                if (key is ProgressAchievementKey progress) {
                    var total = new LongField("Total steps"); rows.Add(total);
                    rows.Add(new Button(async () => status.text = (await AchievementSdk.IncrementAsync(progress, total.value)).ToString()) { text = "Set " + key.Name + " total" });
                }
                label.schedule.Execute(() => {
                    var snapshot = AchievementSdk.Load(); var entry = snapshot.Entries.FirstOrDefault(x => x.Key.Id == key.Id);
                    label.text = entry == null ? key.Name + ": " + snapshot.Result : $"{key.Name}: {entry.Steps}/{key.Target}, completed {entry.Completed}, visible {entry.Visible}";
                }).Every(250);
            }
            return view;
        }
    }
}