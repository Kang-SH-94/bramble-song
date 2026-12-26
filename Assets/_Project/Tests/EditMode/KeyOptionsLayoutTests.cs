// 역할: 옵션 "조작" 탭 칸 자리 테스트. 노트 줄이 공연과 같은 차례로 놓이는지, 칸이 겹치거나 밖으로 나가지 않는지, 방향키로 모든 칸에 갈 수 있는지 본다.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class KeyOptionsLayoutTests
    {
        // 걷기 5칸, 서식지 9칸, 창 열기 9칸 + 되돌리기 1칸 (KeyOptionsBoard와 같다)
        private static List<int> Groups()
        {
            var g = new List<int>();
            for (int i = 0; i < 24; i++) g.Add(i < 5 ? 0 : i < 14 ? 1 : 2);
            return g;
        }

        private static KeyOptionsLayout Build(int keys, int w, int h, out OptionsLayout window)
        {
            window = MenuLayout.Options(w, h, 16, 1);
            return KeyOptionsLayout.Build(window.Rows, keys, Groups(), 2);
        }

        [Test]
        public void NothingOverlapsOrLeavesTheTab([Values(4, 6, 8)] int keys, [Values(960, 1260)] int w, [Values(540, 600)] int h)
        {
            OptionsLayout window;
            var l = Build(keys, w, h, out window);
            for (int i = 0; i < l.Items.Count; i++)
            {
                Assert.IsTrue(l.Items[i].Rect.Inside(window.Rows), "칸이 탭 밖: " + i + " " + l.Items[i].Rect);
                for (int j = i + 1; j < l.Items.Count; j++) Assert.IsFalse(l.Items[i].Rect.Overlaps(l.Items[j].Rect), "겹침: " + i + ", " + j);
                foreach (var head in l.Headings) Assert.IsFalse(l.Items[i].Rect.Overlaps(head.Rect), "제목과 겹침: " + i);
            }
            for (int i = 0; i < keys; i++)
            {
                Assert.IsTrue(l.LaneCap(keys, i).Inside(l.Picture));
                Assert.GreaterOrEqual(l.LaneCap(keys, i).W, 32, "키 판이 좁아 Space 글자가 안 들어간다");
            }
        }

        [Test]
        public void LanesGoLeftToRightLikeTheConcert([Values(4, 6, 8)] int keys)
        {
            OptionsLayout window;
            var l = Build(keys, 960, 540, out window);
            for (int i = 0; i < keys; i++)
            {
                Assert.AreEqual(KeyOptionKind.Lane, l.Items[1 + i].Kind);
                Assert.AreEqual(i, l.Items[1 + i].Index);
                if (i > 0) Assert.Greater(l.Items[1 + i].Rect.X, l.Items[i].Rect.X, "줄 차례가 화면과 다르다");
            }
        }

        [Test]
        public void ArrowKeysReachEveryItem([Values(4, 6, 8)] int keys)
        {
            OptionsLayout window;
            var l = Build(keys, 960, 540, out window);
            var seen = new HashSet<int> { 0 };
            var open = new Queue<int>(seen);
            while (open.Count > 0)
            {
                int at = open.Dequeue();
                int[] next = { l.Next(at, 1, 0), l.Next(at, -1, 0), l.Next(at, 0, 1), l.Next(at, 0, -1) };
                for (int i = at == 0 ? 2 : 0; i < 4; i++) // 키 수 칸에서 좌우는 키 수를 바꾼다
                    if (next[i] >= 0 && seen.Add(next[i])) open.Enqueue(next[i]);
            }
            Assert.AreEqual(l.Items.Count, seen.Count, "방향키로 갈 수 없는 칸이 있다");
            Assert.AreEqual(2, l.Next(1, 1, 0), "오른쪽은 바로 옆 줄");
            Assert.AreEqual(-1, l.Next(1, -1, 0), "맨 왼쪽 줄의 왼쪽에는 아무것도 없다");
        }
    }
}
