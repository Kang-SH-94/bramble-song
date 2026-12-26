// 역할: 공연곡의 두 가지 난이도를 그린다. 곡 난이도(1~5, 곡 그림 위 별 다섯)와 지금 칠 악보의 단계(1~10, 난이도 단추의 숫자와 그 아래 음표 줄).
// 붙이는 곳: 없음 (일반 C# 클래스). BandPickBoard(무대 창·공연 테스트)와 SongPickerScreen이 하나씩 들고, 글을 다시 만들 때 Refresh를 부른다.
// 왜 그림이 다른가: 곡 난이도를 숫자로 쓰면 악보 단계와 어긋나 보인다("8레벨 곡"인데 보통으로 치면 4레벨). 숫자는 난이도 단추에만 쓴다.
using BrambleSong.Localization;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.UI
{
    public sealed class SongLevelGui
    {
        private const string NoteMark = "SongMarks/note", StarMark = "SongMarks/star";
        private const int NumberSize = 16; // 등급이 있든 없든, 창이 어디든 같은 크기
        private const int TagH = 18, MarkW = 11;

        // 그릴 때 문자열을 새로 만들지 않게 미리 만들어 둔다(0번은 쓰지 않는다)
        private readonly string[] numbers = new string[BandLevelRules.Max + 1];
        private string gradeTitle;

        public void Refresh()
        {
            for (int i = BandLevelRules.Min; i <= BandLevelRules.Max; i++) numbers[i] = i.ToString();
            gradeTitle = Loc.Get("song.grade");
        }

        /// <summary>난이도 단추 속 단계 숫자. level이 0이면(아직 재는 중) 그리지 않는다.</summary>
        public void Number(UiRect r, int level, bool on)
        {
            if (level > 0) GladeGui.Big(r, numbers[level], NumberSize, on ? UiSkin.Text : UiSkin.LevelColor(level), TextAnchor.MiddleCenter);
        }

        /// <summary>단계만큼 채운 음표 열 개.</summary>
        public void Bar(UiRect r, int level)
        {
            if (level <= 0) return;
            int step = Mathf.Min(17, r.W / BandLevelRules.Max);
            for (int i = 0; i < BandLevelRules.Max; i++) Mark(r.X + i * step, r.Y + (r.H - 14) / 2, 14, NoteMark, i < level);
        }

        /// <summary>곡 난이도: 그림 위 종이 표. right·y = 종이의 오른쪽 끝과 위. titled면 앞에 "곡 난이도"를 적는다. grade가 0이면(재는 중) 그리지 않는다.</summary>
        public void Grade(int right, int y, int grade, bool titled)
        {
            if (grade <= 0) return;
            int titleW = titled ? WidthOf(gradeTitle) + 6 : 0, markW = SongGradeRules.Max * MarkW + 2;
            var r = new UiRect(right - titleW - markW - 12, y, titleW + markW + 12, TagH);
            GladeGui.Paper(r, false);
            if (titled) GladeGui.Fit(new UiRect(r.X + 6, y, titleW, TagH), gradeTitle, UiSkin.Dim, TextAnchor.MiddleLeft);
            int x = r.X + 6 + titleW;
            for (int i = 0; i < SongGradeRules.Max; i++) Mark(x + i * MarkW, y + 3, 12, StarMark, i < grade);
        }

        private static int WidthOf(string text) { return Mathf.CeilToInt(Hud.TextWidth(text, MenuDraw.Style(1, TextAnchor.MiddleCenter)) / MenuDraw.Scale); }

        // 빈 자리는 같은 그림을 옅게: 모두 몇 개 가운데 몇 개인지 보인다
        private static void Mark(int x, int y, int size, string path, bool on)
        {
            var tex = PictureCache.Get(path);
            if (tex == null || Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, on ? 1f : 0.24f);
            GUI.DrawTexture(MenuDraw.ToScreen(new UiRect(x, y, size, size)), tex);
            GUI.color = old;
        }
    }
}
