// 역할: "마을로 가기" 버튼 그리기(주홍 나무 버튼 + 집 그림 + 글 + 둥근 키 표). 걷는 화면과 서식지 지도가 같은 모습을 쓴다.
// 붙이는 곳: 없음. HabitatScreen.DrawKeys와 RegionMapPanel.DrawHomeRow가 부른다.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public static class HomeButton
    {
        private static string Label { get { return Hud.Text("habitat.prompt.leave", "마을로 가기"); } }

        /// <summary>걷는 화면 아래 키 띠의 오른쪽 끝에 그리고 클릭을 받는다. 키 안내가 길어 자리가 모자라면 글을 뺀다.</summary>
        public static void DrawInStrip(Rect area, float s, float hintsRight)
        {
            float label = Hud.TextWidth(Label, Hud.Style(12, TextAnchor.MiddleLeft, true));
            float badge = BadgeWidth(s);
            float w = HomeButtonRules.Width(label, badge, s);
            bool withLabel = HomeButtonRules.LabelFits(hintsRight, area.xMax, w, s);
            if (!withLabel) w = HomeButtonRules.Width(0f, badge, s);
            var r = new Rect(area.xMax - w - HomeButtonRules.Margin * s, area.yMax - 28 * s, w, HomeButtonRules.Height * s);
            bool hover = Hud.ClickArea(r, ClickAction.GoHome);
            Draw(r, s, withLabel, hover);
        }

        /// <summary>모습만 그린다. 누르기는 부른 쪽이 맡는다.</summary>
        public static void Draw(Rect r, float s, bool withLabel, bool hover)
        {
            string label = withLabel ? Label : "";
            HudZones.CheckInside(r, label);
            if (Event.current.type != EventType.Repaint) return;
            // 버튼 그림을 못 읽었을 때도 누를 곳이 보이게 같은 주홍 둥근 칸으로 그린다.
            if (!UiSkin.Plank(r, s, UiPart.ButtonGo)) UiSkin.Round(r, r.height / 2, UiSkin.RoleGo);
            if (hover) UiSkin.Round(r, r.height / 2, UiSkin.GoHoverGlow);

            var ls = Hud.Style(12, TextAnchor.MiddleLeft, true);
            float lw = withLabel ? Hud.TextWidth(label, ls) : 0f;
            float bw = BadgeWidth(s), bh = HomeButtonRules.BadgeSize * s, icon = HomeButtonRules.IconSize * s;
            float total = HomeButtonRules.ContentWidth(lw, bw, s);
            float x = Mathf.Round(r.center.x - total / 2), cy = r.center.y;
            UiSkin.Icon(new Rect(x, cy - icon / 2, icon, icon), UiIcon.Home, UiSkin.TextOnDark);
            if (withLabel) UiSkin.Label(new Rect(x + icon + HomeButtonRules.IconGap * s, r.y, lw + 4 * s, r.height), label, ls, UiSkin.TextOnDark);
            var b = new Rect(x + total - bw, cy - bh / 2, bw, bh);
            UiSkin.Round(b, bh / 2, UiSkin.GoBadge);
            UiSkin.Label(new Rect(b.x - 2 * s, b.y, b.width + 4 * s, b.height), PlayInput.KeyName("GoHome"), Hud.Style(11, TextAnchor.MiddleCenter, true), UiSkin.TextOnDark);
        }

        private static float BadgeWidth(float s)
        {
            return HomeButtonRules.BadgeWidth(Hud.TextWidth(PlayInput.KeyName("GoHome"), Hud.Style(11, TextAnchor.MiddleCenter, true)), s);
        }
    }
}
