// 역할: 곡 난이도 단계(1~10)를 그린다. 작은 숫자 표(카드·난이도 단추)와 "난이도 6단계" + 열 칸 막대.
// 붙이는 곳: 없음 (일반 C# 클래스). BandPickBoard(무대 창·공연 테스트)와 SongPickerScreen이 하나씩 들고, 글을 다시 만들 때 Refresh를 부른다.
using BrambleSong.Localization;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.UI
{
    public sealed class SongLevelGui
    {
        public const int BadgeW = 20, BadgeH = 13;
        private const int BarTextW = 78, CellGap = 2;

        // 그릴 때 문자열을 새로 만들지 않게 미리 만들어 둔다(0번은 쓰지 않는다)
        private readonly string[] numbers = new string[BandLevelRules.Max + 1], names = new string[BandLevelRules.Max + 1];

        public void Refresh()
        {
            for (int i = BandLevelRules.Min; i <= BandLevelRules.Max; i++)
            {
                numbers[i] = i.ToString();
                names[i] = Loc.Format("band.level", i);
            }
        }

        /// <summary>숫자 표. level이 0이면(아직 재는 중) 그리지 않는다.</summary>
        public void Badge(int x, int y, int level)
        {
            if (level <= 0) return;
            var r = new UiRect(x, y, BadgeW, BadgeH);
            MenuDraw.Fill(r, UiSkin.TextOnDark); // 밝은 테: 주황 단추나 비슷한 색 그림 위에서도 숫자 표가 떠 보이게
            MenuDraw.Fill(new UiRect(x + 1, y + 1, BadgeW - 2, BadgeH - 2), UiSkin.LevelColor(level));
            GladeGui.Fit(new UiRect(x, y - 1, BadgeW, 16), numbers[level], UiSkin.TextOnDark);
        }

        /// <summary>"난이도 6단계" 글과 열 칸 막대. 칸이 좁으면(공연 테스트의 제목 줄 옆) 막대만 그린다. 숫자는 난이도 단추에도 있다.</summary>
        public void Bar(UiRect r, int level)
        {
            if (level <= 0) return;
            int text = r.W < BarTextW * 2 ? 0 : BarTextW + 4;
            if (text > 0) GladeGui.Fit(new UiRect(r.X, r.Y, BarTextW, r.H), names[level], UiSkin.Text, TextAnchor.MiddleLeft);
            int cell = (r.W - text + CellGap) / BandLevelRules.Max - CellGap;
            int x = r.Right - BandLevelRules.Max * (cell + CellGap) + CellGap; // 남는 픽셀은 글 쪽에 두어 오른쪽 끝을 맞춘다
            for (int i = 0; i < BandLevelRules.Max; i++)
                MenuDraw.Fill(new UiRect(x + i * (cell + CellGap), r.Y + 3, cell, r.H - 6), i < level ? UiSkin.LevelColor(level) : UiSkin.BarEmpty);
        }
    }
}
