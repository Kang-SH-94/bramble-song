// 역할: 메뉴에서 위·아래로 고른 칸 번호를 옮긴다. 흐리게 막힌 칸은 건너뛰고, 끝에서는 반대쪽으로 돈다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 타이틀·일시정지·옵션 화면이 같이 쓴다.
using System;

namespace BrambleSong.Logic
{
    public sealed class MenuCursor
    {
        public int Index { get; private set; }

        /// <summary>칸 수와 칸마다 고를 수 있는지 묻는 함수. 칸 수는 탭마다 바뀌어서 매번 받는다.</summary>
        public void Move(int direction, int count, Func<int, bool> selectable)
        {
            if (count <= 0) { Index = 0; return; }
            int i = Index;
            for (int tries = 0; tries < count; tries++)
            {
                i = ((i + direction) % count + count) % count;
                if (selectable == null || selectable(i)) { Index = i; return; }
            }
        }

        /// <summary>칸 수가 줄었거나 지금 칸이 막혔으면 가까운 고를 수 있는 칸으로 옮긴다.</summary>
        public void Clamp(int count, Func<int, bool> selectable)
        {
            if (count <= 0) { Index = 0; return; }
            if (Index >= count) Index = count - 1;
            if (Index < 0) Index = 0;
            if (selectable != null && !selectable(Index)) Move(+1, count, selectable);
        }

        public void Set(int index)
        {
            Index = index;
        }
    }

    /// <summary>
    /// "한 번 더 누르면 확정" (새로 시작, 타이틀로 나가기처럼 되돌릴 수 없는 일).
    /// 첫 누름 뒤 정해진 시간 안에 같은 칸을 다시 누르면 확정. 다른 칸으로 옮기면 취소.
    /// </summary>
    public sealed class ConfirmTwice
    {
        public const double WindowSeconds = 3.0;

        private int armedItem = -1;
        private double armedAt;

        public bool IsArmed(int item, double now)
        {
            return armedItem == item && now - armedAt <= WindowSeconds;
        }

        /// <summary>눌렀을 때 부른다. 확정이면 true, 첫 누름이면 false(안내 글을 띄운다).</summary>
        public bool Press(int item, double now)
        {
            if (IsArmed(item, now)) { armedItem = -1; return true; }
            armedItem = item;
            armedAt = now;
            return false;
        }

        public void Cancel()
        {
            armedItem = -1;
        }
    }
}
