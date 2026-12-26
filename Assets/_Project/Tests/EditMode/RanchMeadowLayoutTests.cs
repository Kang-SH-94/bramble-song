// 역할: 목장 풀밭 화면 배치·이름표 테스트 — 라비가 몇 마리든 풀밭 안에 서고 저마다 누를 수 있는지, 액자 칸이 겹치지 않는지, 이름표가 저장 상태와 맞는지.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class RanchMeadowLayoutTests
    {
        private static readonly int[][] Screens = { new[] { 960, 540 }, new[] { 960, 600 }, new[] { 1260, 540 }, new[] { 1290, 540 }, new[] { 960, 720 }, new[] { 1920, 540 } };

        [Test]
        public void FitsEveryScreen()
        {
            foreach (var sc in Screens)
            {
                string where = sc[0] + "x" + sc[1];
                var l = RanchMeadowLayout.For(sc[0], sc[1], 20);
                var sign = new UiRect(l.SignX - 145, l.SignY, 290, 64);
                var back = new UiRect(sc[0] - 20 - 150, sc[1] - 30, 150, 28); // "Esc 나가기" 자리
                Apart(new List<UiRect> { l.Count, sign, l.Tonight, l.Coins, l.Field, Grow(l.Frame, 10), l.Jobs, l.Song, l.Grow, back }, new UiRect(0, 0, sc[0], sc[1]), where);
                Assert.IsFalse(l.SongNote.Overlaps(sign) || l.SongNote.Overlaps(Grow(l.Frame, 10)), where + " 저녁 연주 쪽지가 간판·액자와 겹친다");
            }
        }

        [Test]
        public void EveryLabiStandsInTheMeadowAndCanBePressed()
        {
            int most = BuildingRules.RanchCapacity(BuildingRules.MaxLevel);
            for (int n = 0; n <= most; n++)
            {
                var l = RanchMeadowLayout.For(960, 540, n);
                Assert.AreEqual(n, l.Labi.Length);
                for (int i = 0; i < n; i++)
                {
                    string who = n + "마리 중 " + i;
                    Assert.IsTrue(l.Labi[i].Inside(l.Field), who + " 그림이 풀밭 밖 " + l.Labi[i]);
                    Assert.IsTrue(l.Tags[i].Inside(l.Field), who + " 이름표가 풀밭 밖 " + l.Tags[i]);
                    Assert.IsFalse(l.Labi[i].Overlaps(l.SongNote), who + " 저녁 연주 쪽지에 가린다");
                    Assert.GreaterOrEqual(l.Labi[i].H, 70, who + " 너무 작다");
                    // 앞줄부터 누른 것으로 치므로, 앞줄에 가리고도 얼굴(위쪽 절반) 가운데가 남아야 한다
                    float x = l.Labi[i].X + l.Labi[i].W / 2f, y = l.Labi[i].Y + l.Labi[i].H * 0.35f;
                    for (int k = i + 1; k < n; k++) Assert.IsFalse(l.Hits[k].Contains(x, y), who + " 얼굴이 " + k + "에 가린다");
                    for (int k = i + 1; k < n; k++)
                    {
                        bool overHead = l.Tags[i].Bottom > l.Labi[k].Y && l.Tags[i].Y < l.Labi[k].Y + l.Labi[k].H / 2;
                        int apart = System.Math.Abs(l.Tags[i].X + l.Tags[i].W / 2 - l.Labi[k].X - l.Labi[k].W / 2);
                        Assert.IsTrue(!overHead || apart >= l.Tags[i].W / 3, who + " 이름표가 앞줄 " + k + " 얼굴을 덮는다 " + apart);
                    }
                    for (int k = i + 1; k < n; k++) Assert.IsFalse(l.Tags[i].Overlaps(l.Tags[k]), who + " 이름표가 " + k + "와 겹친다");
                }
            }
        }

        [Test]
        public void PickedLabiPageHasNoOverlap()
        {
            var l = RanchMeadowLayout.For(960, 540, 5);
            var page = new List<UiRect> { l.Name, l.Picture, l.Exp, l.StatRow, l.Produce, l.Mood, l.FoodHead, l.Go, l.Sell, l.Hint };
            var hungry = new List<UiRect>(page);
            hungry.AddRange(l.Medals);
            hungry.AddRange(l.Prices);
            Apart(hungry, l.Frame, "먹이 주기 전");
            page.Add(l.Fed);
            Apart(page, l.Frame, "먹인 뒤");
            var song = new List<UiRect> { l.SongHead, l.SongHelp };
            Assert.IsFalse(l.SongDone.Overlaps(l.SongHelp) || !l.SongDone.Inside(l.SongNote));
            song.AddRange(l.SongMedals);
            song.AddRange(l.SongTexts);
            Apart(song, l.SongNote, "저녁 연주");
        }

        [Test]
        public void TagTellsWhatTheLabiIsDoing()
        {
            var save = new SaveData();
            save.SetLevel(BuildingId.Ranch, 1);
            save.Ranch.Add(new MonsterInstance { Id = 1, SpeciesId = "mouse", Level = 1 });
            save.Ranch.Add(new MonsterInstance { Id = 2, SpeciesId = "fox", Level = 1 });
            RanchWorkRules.EnsureStarters(save);
            Assert.AreEqual(RanchTag.None, RanchMeadowRules.TagOf(save, 1));
            save.RanchStations[0].WorkerId = 1;
            Assert.AreEqual(RanchTag.Working, RanchMeadowRules.TagOf(save, 1));
            save.RanchHungryIds.Add(1);
            Assert.AreEqual(RanchTag.Hungry, RanchMeadowRules.TagOf(save, 1));
            save.CompanionIds.Add(2);
            Assert.AreEqual(RanchTag.Companion, RanchMeadowRules.TagOf(save, 2));
            Assert.AreEqual(2, RanchMeadowRules.FirstPick(save, 0), "처음에는 함께 다니는 라비");
            Assert.AreEqual(1, RanchMeadowRules.FirstPick(save, 1), "앞서 고른 라비를 기억한다");
            Assert.AreEqual(2, RanchMeadowRules.FirstPick(save, 99), "판 라비는 잊는다");
        }

        private static UiRect Grow(UiRect r, int by) { return new UiRect(r.X - by, r.Y - by, r.W + 2 * by, r.H + 2 * by); }

        private static void Apart(List<UiRect> rects, UiRect frame, string where)
        {
            for (int i = 0; i < rects.Count; i++)
            {
                Assert.IsTrue(rects[i].Inside(frame), where + " 칸 밖: " + i + " " + rects[i]);
                for (int k = i + 1; k < rects.Count; k++) Assert.IsFalse(rects[i].Overlaps(rects[k]), where + " 겹침: " + i + ", " + k);
            }
        }
    }
}
