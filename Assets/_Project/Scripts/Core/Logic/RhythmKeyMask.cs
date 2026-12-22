// 역할: 한 프레임에 눌리거나 떼어진 리듬 키 여럿을 비트 묶음(mask)으로 받아 하나씩 꺼내는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 공연(BandConcert)·달래기(HabitatController)·노래 테스트(SongTestScreen)가
//       PlayInput.RhythmPressedMask/ReleasedMask 값을 이걸로 돌며 키마다 판정한다.
// 왜: 예전엔 "이번 프레임에 누른 키 하나"만 읽어서, 두 키를 같은 프레임에 누르거나 떼면 하나가 사라졌다(동시 입력 버그).
//     화음 노트는 놓침이 되고, 홀드 키를 다른 키와 같이 떼면 홀드가 끝나지 않았다. 테스트 RhythmKeyMaskTests.
// 순서: 같은 프레임 안의 진짜 누른 순서는 알 수 없으므로 키 번호 순으로 꺼낸다. 뗌을 먼저 처리한 뒤 누름을 처리한다
//       (같은 키를 떼고 바로 다시 누른 경우 새 누름이 앞 홀드를 끊지 않게).
namespace BrambleSong.Logic
{
    public static class RhythmKeyMask
    {
        /// <summary>mask에서 from 이상인 가장 작은 키 번호. 없으면 −1. for (k = Next(m, 0); k >= 0; k = Next(m, k + 1)) 로 돈다.</summary>
        public static int Next(int mask, int from)
        {
            if (from < 0) from = 0;
            for (int k = from; k < 31; k++)
                if ((mask & (1 << k)) != 0) return k;
            return -1;
        }

        /// <summary>
        /// 이번 프레임에 뗀 키(up) 가운데 누름보다 먼저 처리할 것. 전부터 눌려 있던 키(held)는 "뗐다가 다시 누름"이라 뗌이 먼저다.
        /// 순서를 바꾸면 새로 누른 홀드가 앞 노트의 뗌에 바로 끊긴다.
        /// </summary>
        public static int ReleaseBeforePress(int up, int held) { return up & held; }

        /// <summary>
        /// 이번 프레임에 뗀 키 가운데 누름 다음에 처리할 것. 눌려 있지 않던 키는 한 프레임 안에 "눌렀다 바로 뗌"이라 누름이 먼저다.
        /// 뗌을 먼저 하면 키를 놓았는데도 누른 채로 남는다.
        /// </summary>
        public static int ReleaseAfterPress(int up, int held) { return up & ~held; }

        /// <summary>mask에 든 키 수.</summary>
        public static int Count(int mask)
        {
            int n = 0;
            while (mask != 0) { mask &= mask - 1; n++; }
            return n;
        }
    }
}
