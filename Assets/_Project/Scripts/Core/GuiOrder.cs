// 역할: OnGUI로 그리는 것들의 앞뒤 순서 표. GUI.depth 숫자는 여기 값만 쓴다 (정렬 표는 한 곳에, 작업 규칙 10번).
// 붙이는 곳: 없음 (상수 모음). 각 OnGUI 맨 앞에서 GUI.depth = GuiOrder.X; 로 쓴다.
// 왜 맨 앞인가: Unity는 Layout(배치) 이벤트 때 GUI.depth로 그리기 순서를 정한다. Repaint 때만 정하면(return 뒤에 두면)
// 순서가 기본값 0으로 섞여, 세계 화면이 HUD·튜토리얼 안내 위에 덮여 그려진다 (화면에 아무 안내도 안 보이던 버그).
namespace BrambleSong
{
    public static class GuiOrder
    {
        /// <summary>세계 그림판(LowResView). 화면 전체를 칠하므로 가장 뒤.</summary>
        public const int World = 100;
        /// <summary>세계 위에 겹쳐 그리는 연출(별빛 숲 별자리 선·빛 기둥, StarGroveFx). 세계 위, HUD·말풍선 아래.</summary>
        public const int WorldFx = 50;
        /// <summary>놀이 화면 HUD (마을·지도·서식지). 세계 위.</summary>
        public const int Hud = 0;
        /// <summary>튜토리얼 안내 상자. HUD 위, 메뉴 아래.</summary>
        public const int TutorialHint = -40;
        /// <summary>메뉴(타이틀, 일시정지, 옵션, 튜토리얼 카드). 가장 앞.</summary>
        public const int Menu = -50;
        /// <summary>
        /// 창이 포커스를 잃었을 때 "누르면 이어서" 안내(FocusNoticeGui). 메뉴·건물 창보다도 앞.
        /// 메뉴와 같은 -50이면 같은 순서의 다른 창(마을 건물 창 등)이 그 위에 그려져 안내를 가렸다(12-17 일지 "화면겹침").
        /// </summary>
        public const int FocusNotice = -60;
    }
}
