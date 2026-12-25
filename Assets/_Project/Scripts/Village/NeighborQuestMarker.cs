// 역할: 새 퀘스트 이야기가 기다리는 이웃 머리 위에 금빛 말풍선 느낌표를 그린다. 모든 퀘스트가 같은 모양을 쓴다.
// 붙이는 곳: 없음 (정적 도구). VillageScreen.OnGUI가 창·도감이 닫혀 있을 때 부른다. 띄울지는 NeighborQuestMarks가 정한다.
// 왜: 퀘스트가 생긴 이웃을 멀리서도 알아보게(사용자 결정 12-23). 세계 그림이 아니라 HUD 층에 그려 밤에도 어두워지지 않는다.
// 움직이지 않는 그림이다. HUD 칸(왼쪽 위 목동·목표 등)에 걸리면 그 동안 그리지 않는다.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public static class NeighborQuestMarker
    {
        /// <summary>판 크기와 꼬리 길이(화면 배율 1 기준 픽셀).</summary>
        private const int Width = 32, Height = 30, Tail = 8;
        /// <summary>꼬리 끝과 머리 사이 간격(픽셀).</summary>
        private const int Gap = 2;
        /// <summary>머리 위로 차지하는 높이(이름표가 비킬 때 쓴다).</summary>
        public const int TotalHeight = Height + Tail + Gap;

        /// <param name="headTop">이웃 그림의 위 끝(세계 y).</param>
        public static void Draw(LowResView view, float s, float x, float headTop)
        {
            if (Event.current.type != EventType.Repaint || view == null) return;
            Vector2 anchor = view.WorldToGui(new Vector3(x, headTop, 0));
            float left = Mathf.Round(anchor.x - Width * s / 2), top = Mathf.Round(anchor.y - (Gap + Tail + Height) * s);
            float w = Width * s, h = (Height + Tail) * s;
            var screen = view.ScreenRect;
            // 화면 밖 이웃은 건너뛴다. 끝으로 당겨 그리면 엉뚱한 자리를 가리켜 보인다.
            if (left < screen.x || top < screen.y || left + w > screen.xMax || top + h > screen.yMax) return;
            if (HudZones.Current.Blocked(left, top, w, h)) return;
            UiSkin.QuestBubble(new Rect(left, top, w, Height * s), Tail, s);
        }
    }
}
