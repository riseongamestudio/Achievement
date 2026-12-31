using System.Collections.Generic;
using System.Linq;
using RiseOn.Platform.Platforms.Editor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Achievement.Cloud.Editor {
    internal sealed class AchievementStandIn : PlatformStandIn {
        private readonly IReadOnlyList<AchievementEntry> entries;
        internal AchievementStandIn(IReadOnlyList<AchievementEntry> entries) { this.entries = entries; }
        protected override Place Position => Place.Sheet;
        protected override float CornerRadius => Look.IsIOS ? 36 : 8;
        protected override Color Background => Look.IsIOS ? new Color(.24f, .29f, .47f, .9f) : Color.white;
        protected override void Back() { Close(); }
        internal void Dismiss() { Close(); }

        protected override VisualElement Draw() {
            var ink = Look.IsIOS ? Color.white : (Color) new Color32(0x20, 0x21, 0x24, 255);
            var completed = entries.Count(entry => entry.Completed);
            var total = entries.Count;
            var content = Column();
            if (Look.IsIOS) {
                content.Add(GameCenterHeading("Achievements", Close));
                var count = Text(completed + "/" + total, 54, Color.white, true);
                var summary = Column(count, Text("Total Completed", 17, Color.white, true));
                Pad(summary, 20, 0);
                summary.style.marginBottom = 20;
                content.Add(summary);
            } else {
                var title = Text("Achievements", 22, ink);
                title.style.flexGrow = 1;
                title.style.unityTextAlign = TextAnchor.MiddleCenter;
                var header = Row(PlayerAvatar(RiseOn.Auth.AuthSdk.State.Self?.DisplayName ?? "", 32), title, IconButton(new StandInIcon(StandInIcon.Mark.Close, 18, ink), Close));
                Pad(header, 24, 8);
                content.Add(header);
                var count = Text(completed + " / " + total, 40, ink);
                count.style.unityTextAlign = TextAnchor.MiddleCenter;
                Pad(count, 24, 12);
                content.Add(count);
                content.Add(Line(new Color(.86f, .87f, .88f)));
            }
            var scroll = new ScrollView();
            scroll.style.maxHeight = Look.IsIOS ? StyleKeyword.None : 360;
            scroll.style.flexGrow = 1;
            if (Look.IsIOS) {
                Group("Completed", entries.Where(entry => entry.Visible && entry.Completed));
                Group("Locked", entries.Where(entry => entry.Visible && !entry.Completed));
            } else {
                var suggested = Text("SUGGESTED", 13, new Color(.4f, .41f, .42f));
                Pad(suggested, 40, 20);
                scroll.Add(suggested);
                foreach (var entry in entries.Where(entry => entry.Visible)) scroll.Add(Entry(entry));
            }
            content.Add(scroll);
            content.style.flexGrow = content.style.flexShrink = 1;
            if (!Look.IsIOS) GoogleTypeface(content);
            content.style.flexShrink = 0;
            var viewport = new ScrollView(ScrollViewMode.Vertical);
            viewport.style.flexGrow = viewport.style.flexShrink = 1;
            viewport.Add(content);
            return viewport;

            void Group(string title, IEnumerable<AchievementEntry> values) {
                var group = values.ToArray();
                if (group.Length == 0) return;
                var heading = Text(title, 24, Color.white, true);
                Pad(heading, 20, 16);
                scroll.Add(heading);
                var cards = new ScrollView(ScrollViewMode.Horizontal);
                cards.contentContainer.style.flexDirection = FlexDirection.Row;
                cards.style.flexShrink = 0;
                cards.style.height = 300;
                foreach (var entry in group) cards.Add(Entry(entry));
                scroll.Add(cards);
            }
        }

        private VisualElement Entry(AchievementEntry entry) {
            var ink = Look.IsIOS ? Color.white : (Color) new Color32(0x20, 0x21, 0x24, 255);
            var percent = Mathf.Clamp01((float) entry.Steps / entry.Key.Target);
            var badge = Text(Mathf.RoundToInt(percent * 100) + "%", 17, Look.IsIOS ? Color.white : new Color(0, .5f, .38f), true);
            badge.style.width = badge.style.height = 56;
            badge.style.unityTextAlign = TextAnchor.MiddleCenter;
            Border(badge, 4, Look.IsIOS ? PlatformLook.Clear(1, .35f, .4f) : new Color(.7f, .87f, .81f));
            Round(badge, 28, 28);
            var title = Text(entry.Key.Name, 20, ink, Look.IsIOS);
            var progress = Text(entry.Steps + " / " + entry.Key.Target, 17, ink);
            var words = Column(title, progress);
            words.style.flexShrink = 1;
            words.style.marginLeft = 16;
            var row = Look.IsIOS ? Column(badge, words) : Row(badge, words);
            Pad(row, 40, 12);
            if (Look.IsIOS) {
                row.style.backgroundColor = PlatformLook.Clear(1, .14f, .3f);
                row.style.width = 172;
                row.style.minHeight = 270;
                row.style.marginLeft = 20;
                row.style.marginBottom = 12;
                row.style.alignItems = Align.Center;
                Pad(row, 16, 24);
                badge.style.width = badge.style.height = 112;
                badge.style.fontSize = 28;
                Round(badge, 56, 56);
                words.style.marginLeft = 0;
                words.style.marginTop = 20;
                title.style.unityTextAlign = progress.style.unityTextAlign = TextAnchor.MiddleCenter;
                Round(row, 22, 22);
            }
            return row;
        }
    }
}