// 역할: 옷장 화면 배치 테스트 — 의상이 한 벌에서 스무 벌까지 늘어도 칸이 안 겹치고 화면 안에 있는지, 굴림으로 모든 의상에 닿는지.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class WardrobeLayoutTests
    {
        private static readonly int[][] Screens = { new[] { 960, 540 }, new[] { 960, 600 }, new[] { 1260, 540 }, new[] { 1290, 540 }, new[] { 960, 720 }, new[] { 864, 540 } };

        [Test]
        public void NothingOverlapsForAnyNumberOfOutfits()
        {
            foreach (var sc in Screens)
                for (int count = 1; count <= 20; count++)
                    for (int top = 0; top <= WardrobeLayout.ClampTop(99, count); top++)
                    {
                        string where = sc[0] + "x" + sc[1] + " " + count + "벌 " + top + "줄";
                        var l = WardrobeLayout.For(sc[0], sc[1], count, top);
                        var screen = new UiRect(0, 0, sc[0], sc[1]);
                        Assert.IsTrue(l.Left.Inside(screen) && l.Right.Inside(screen) && l.Threads.Inside(screen), where);
                        Assert.IsFalse(l.Left.Overlaps(l.Right), where);
                        Assert.IsFalse(l.Threads.Overlaps(l.Right), where);
                        Assert.GreaterOrEqual(l.Right.X - l.Left.Right, 180, "일러스트가 액자에 가리지 않는 너비: " + where);
                        Assert.LessOrEqual(l.StandFoot, sc[1], where);
                        Assert.GreaterOrEqual(l.StandFoot - l.StandH, 70 + (sc[1] - 540) / 2, "간판에 머리가 닿지 않게: " + where);

                        var left = new List<UiRect> { l.ListHead };
                        for (int i = 0; i < l.Shown; i++) left.Add(l.Cards[i]);
                        if (l.Track.H > 0) { left.Add(l.Track); Assert.IsTrue(l.Thumb.Inside(l.Track), where); }
                        Apart(left, l.Left, where);

                        var color = new List<UiRect> { l.Name, l.About, l.LookHead, l.Look, l.InfoHead, l.Message, l.Reset, l.Buy };
                        foreach (var r in l.PartLabel) color.Add(r);
                        foreach (var r in l.Swatch) color.Add(r);
                        Apart(color, l.Right, where);
                        var set = new List<UiRect> { l.Name, l.About, l.LookHead, l.Look, l.InfoHead, l.Message, l.Action };
                        set.AddRange(l.Items);
                        Apart(set, l.Right, where);
                    }
        }

        private static void Apart(List<UiRect> rects, UiRect frame, string where)
        {
            for (int i = 0; i < rects.Count; i++)
            {
                Assert.IsTrue(rects[i].Inside(frame), where + " 액자 밖: " + i);
                for (int k = i + 1; k < rects.Count; k++) Assert.IsFalse(rects[i].Overlaps(rects[k]), where + " 겹침: " + i + ", " + k);
            }
        }

        [Test]
        public void EveryOutfitCanBeReachedByScrolling()
        {
            for (int count = 1; count <= 20; count++)
            {
                var seen = new HashSet<int>();
                for (int top = 0; top <= WardrobeLayout.ClampTop(99, count); top++)
                {
                    var l = WardrobeLayout.For(960, 540, count, top);
                    for (int i = 0; i < l.Shown; i++) seen.Add(l.First + i);
                    if (l.Track.H > 0) Assert.AreEqual(top, l.TopAt(l.Thumb.Y + l.Thumb.H / 2f, count), "손잡이를 누르면 그 자리다");
                }
                Assert.AreEqual(count, seen.Count);
                for (int set = 0; set < count; set++)
                {
                    var l = WardrobeLayout.For(960, 540, count, WardrobeLayout.TopFor(set, 0, count));
                    Assert.IsTrue(set >= l.First && set < l.First + l.Shown, "입은 의상이 처음부터 보인다");
                }
            }
        }
    }
}
