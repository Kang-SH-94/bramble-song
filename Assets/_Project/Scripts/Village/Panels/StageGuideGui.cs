// 역할: 무대 창 안내 화면(공연 탭·합주 보너스 탭)이 같이 쓰는 그리기: 까닭을 적은 띠, 번호 붙은 차례 칸, 파트를 쉬운 말로 푼 글.
// 붙이는 곳: 없음 (정적 함수). StageBandSection·StageBonusSection·LabiPickerScreen이 부른다.
using BrambleSong.Logic;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Village
{
    public static class StageGuideGui
    {
        /// <summary>안내 띠 높이와, 다음 칸까지(제목이 윗테에 걸치는 몫 포함)의 거리. 논리 픽셀.</summary>
        public const float WhyHeight = 38, WhyStep = 53;

        private static readonly string[] PartKeys = { "band.does.rhythm", "band.does.bass", "band.does.harmony", "band.does.melody", "band.does.sparkle" };
        private static readonly string[] PartKo = { "쿵짝, 박자를 잡아요", "둥둥, 낮게 받쳐요", "화음으로 감싸요", "노래 가락을 불러요", "반짝, 사이를 꾸며요" };

        /// <summary>파트가 하는 일을 쉬운 말로. "베이스" 같은 음악 말을 모르는 사람도 알게 한다.</summary>
        public static string Does(BandPart p) { return VillageText.Get(PartKeys[(int)p], PartKo[(int)p]); }

        public static BandPart PartOf(MonsterInstance m) { return BandRules.VoiceOf(MonsterCatalog.Get(m.SpeciesId)).Part; }

        /// <summary>한 줄 글(높이 h 논리 픽셀).</summary>
        public static void Text(float x, float y, float w, string text, Color color, bool bold = false, TextAnchor anchor = TextAnchor.MiddleLeft, float h = 14)
        {
            VillageGui.Label(new Rect(x, y, w, h * VillageGui.S), text, VillageGui.BodySize, anchor, bold, color);
        }

        /// <summary>탭 맨 위 안내 띠: 무엇을 하는지(굵게) + 하면 무엇이 좋은지.</summary>
        public static void Why(float x, float y, float w, string what, string gain)
        {
            float s = VillageGui.S;
            var r = new Rect(x, y, w, WhyHeight * s);
            StageGui.Card(r, UiSkin.NoteFill, UiSkin.Line);
            VillageGui.Icon(new Rect(r.x + 8 * s, r.y + 8 * s, 22 * s, 22 * s), "icon.flute", 2);
            Text(r.x + 40 * s, r.y + 4 * s, w - 48 * s, what, UiSkin.Text, true, TextAnchor.MiddleLeft, 15);
            Text(r.x + 40 * s, r.y + 19 * s, w - 48 * s, gain, UiSkin.Dim, false, TextAnchor.MiddleLeft, 15);
        }

        /// <summary>
        /// 번호 붙은 차례 칸. now면 금빛 테(지금 할 일), done이면 번호 대신 체크. 깜빡이지 않는다(눈 피로 규칙).
        /// </summary>
        public static void Step(Rect r, string number, string title, bool now, bool done)
        {
            float s = VillageGui.S;
            var color = now ? UiSkin.AccentFill : done ? UiSkin.Good : UiSkin.Line;
            if (now) Hud.Fill(new Rect(r.x - 2 * s, r.y - 2 * s, r.width + 4 * s, r.height + 4 * s), UiSkin.AccentFill);
            StageGui.Section(r, null, color);
            var plate = new Rect(r.x + 8 * s, r.y - 7 * s, VillageGui.TextWidth(title, VillageGui.BodySize, true) + 28 * s, 14 * s);
            HudZones.BeginAllowEdge(); // 칸 제목은 일부러 윗테에 걸쳐 그린다
            Hud.Fill(plate, new Color(UiSkin.PanelFill.r, UiSkin.PanelFill.g, UiSkin.PanelFill.b, 1f));
            var badge = new Rect(plate.x + 2 * s, plate.y + s, 14 * s, 12 * s);
            Hud.Fill(badge, color);
            if (done) StageGui.Check(badge.x + 3 * s, badge.y + 3 * s, UiSkin.TextOnDark);
            else VillageGui.Label(badge, number, VillageGui.BodySize, TextAnchor.MiddleCenter, true, UiSkin.InkOn(color));
            VillageGui.Label(new Rect(badge.xMax + 5 * s, plate.y, plate.xMax - badge.xMax - 5 * s, plate.height), title, VillageGui.BodySize, TextAnchor.MiddleLeft, true, UiSkin.Text);
            HudZones.EndAllowEdge();
        }

        /// <summary>라비 그림을 칸에 맞춰 그린다. 루미(색 다른 변종)는 색이 다르니 게임 속 변종 그림.</summary>
        public static void Labi(Rect r, MonsterInstance m, bool sing)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (m.IsVariant) { VillageGui.Icon(r, LabiPickerScreen.VariantIcon(m.SpeciesId), 2); return; }
            PictureCache.DrawFit(r, PictureCache.Get(sing ? LabiPickerScreen.SingPath(m.SpeciesId) : LabiPickerScreen.FrontPath(m.SpeciesId), LabiPickerScreen.AlertPath(m.SpeciesId)), Color.white);
        }
    }
}
