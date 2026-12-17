// 역할: 게임 창이 포커스를 잃었을 때(다른 창 클릭, Alt+Tab) "아무 키나 누르면 이어서" 안내를 모든 창보다 앞에 그린다 (작업 규칙 2번).
// 붙이는 곳: 직접 붙이지 않는다. UiRoot가 만들어질 때 같은 오브젝트에 붙인다.
// 왜 따로 두나: OnGUI 순서는 스크립트마다 하나(GUI.depth)라, UiRoot(메뉴 -50) 안에서 그리면 같은 -50인 마을 건물 창이
//              그 위에 그려져 안내를 가렸다(12-17 일지 "화면겹침"). 이 스크립트만 GuiOrder.FocusNotice(가장 앞)를 쓴다.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.UI
{
    public sealed class FocusNoticeGui : MonoBehaviour
    {
        private void OnGUI()
        {
            GUI.depth = GuiOrder.FocusNotice; // 맨 앞에서 정한다(작업 규칙 2번: Layout 때 순서가 정해진다)
            if (!PauseService.Has(PauseReason.FocusLost)) return;
            if (Event.current.type != EventType.Repaint) return;
            var root = UiRoot.Instance;
            string text = root != null ? root.FocusText : null;
            if (string.IsNullOrEmpty(text)) return;
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            var box = new UiRect(w / 2 - 150, h / 2 - 20, 300, 40);
            MenuDraw.Panel(box);
            MenuDraw.Text(box, text, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.TextColor);
        }
    }
}
