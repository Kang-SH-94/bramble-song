// 역할: 부화장 화면 테스트 — 칸 겹침·넘침(여러 화면 비율), 짝이 되는 종이 앞에 오는지, 부모 목록 순서, 미리 보여 주는 값이 실제 알과 같은지,
//       새끼 그림의 얼굴이 가로세로 같은 배율인지.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class NurseryScreenTests
    {
        private static readonly int[][] Screens = { new[] { 960, 540 }, new[] { 960, 600 }, new[] { 1260, 540 }, new[] { 960, 720 }, new[] { 1920, 540 } };

        [Test]
        public void FitsEveryScreen()
        {
            foreach (var sc in Screens)
            {
                string where = sc[0] + "x" + sc[1];
                var l = NurseryLayout.For(sc[0], sc[1]);
                // 선반 테는 5칸, 액자 그림은 10칸 밖으로 나간다. 오른쪽 아래는 "Esc 나가기" 자리
                var back = new UiRect(sc[0] - 20 - 150, sc[1] - 30, 150, 28);
                Apart(new List<UiRect> { Grow(l.Cabinet, 5), Grow(l.Frame, 10), l.Coins, l.Grow, back }, new UiRect(0, 0, sc[0], sc[1]), where);

                var shelf = new List<UiRect> { l.EggHead, l.EggMore, l.KidHead, l.KidPager };
                shelf.AddRange(l.NestAt);
                shelf.AddRange(l.EggTags);
                Apart(shelf, l.Cabinet, where + " 알 칸");
                for (int n = 1; n <= NurseryLayout.KidsPerPage; n++)
                {
                    var kids = new List<UiRect> { l.KidHead, l.KidPager };
                    for (int i = 0; i < n; i++) kids.Add(l.Kid(i, n));
                    Apart(kids, l.Cabinet, where + " 새끼 " + n);
                    var tags = new List<UiRect>();
                    for (int i = 0; i < n; i++) tags.Add(l.KidTag(i, n));
                    Apart(tags, l.Cabinet, where + " 새끼 이름표 " + n);
                }

                var common = new List<UiRect> { l.Title, l.Parents[0], l.Parents[1], l.Gain, l.Go };
                var kinds = new List<UiRect>(common) { l.PickHead, l.PickPager };
                kinds.AddRange(l.Cards);
                Apart(kinds, l.Frame, where + " 종 카드");
                var list = new List<UiRect>(common) { l.ListHead, l.ListPager, l.ListBack };
                list.AddRange(l.Rows);
                Apart(list, l.Frame, where + " 부모 목록");
                for (int i = 0; i < 2; i++)
                    Apart(new List<UiRect> { l.ParentPictures[i], l.ParentNames[i], l.ParentStats[i], l.Swaps[i] }, l.Parents[i], where + " 부모 칸 " + i);
            }
        }

        [Test]
        public void KindsThatCanPairComeFirst()
        {
            var s = Save();
            Add(s, "mouse", LabiGender.Male);
            Add(s, "squirrel", LabiGender.Male);
            Add(s, "squirrel", LabiGender.Female).LastBredDay = s.Day; // 짝은 있지만 오늘은 쉰다
            Add(s, "fox", LabiGender.Male);
            Add(s, "fox", LabiGender.Female);
            Add(s, "bird", LabiGender.Female).GrowLeft = 2;
            var p = new NurseryPairs();
            p.Rebuild(s);
            Assert.AreEqual(3, p.Kinds.Count, "새끼만 있는 종은 고를 수 없다");
            Assert.AreEqual("fox", p.Kinds[0].SpeciesId);
            Assert.IsTrue(p.Kinds[0].Ready);
            Assert.AreEqual("squirrel", p.Kinds[1].SpeciesId);
            Assert.IsFalse(p.Kinds[1].Ready);
            Assert.AreEqual("mouse", p.Kinds[2].SpeciesId);
            Assert.AreEqual(1, p.Kids.Count);
        }

        [Test]
        public void ParentListPutsStrongestReadyLabiFirst()
        {
            var s = Save();
            var tired = Add(s, "fox", LabiGender.Male);
            tired.Attack = 30;
            tired.LastBredDay = s.Day;
            var weak = Add(s, "fox", LabiGender.Male);
            weak.Attack = 4;
            var strong = Add(s, "fox", LabiGender.Male);
            strong.Attack = 9;
            Add(s, "fox", LabiGender.Male).GrowLeft = 1;
            var list = new List<MonsterInstance>();
            NurseryPairs.Fill(s, "fox", LabiGender.Male, list);
            CollectionAssert.AreEqual(new[] { strong, weak, tired }, list);
        }

        [Test]
        public void PreviewMatchesTheEggThatIsLaid()
        {
            var s = Save();
            var a = Add(s, "fox", LabiGender.Male);
            var b = Add(s, "fox", LabiGender.Female);
            a.Attack = 12;
            b.Hp = 60;
            b.IsVariant = true;
            int attack, hp, lumi;
            NurseryPairs.Preview(s, a, b, out attack, out hp, out lumi);
            Assert.AreEqual(BreedCheck.Ok, VillageRules.Breed(s, a, b));
            var spec = MonsterCatalog.Get("fox");
            Assert.AreEqual(attack, s.Eggs[0].Attack - spec.BaseAttack, 0.51);
            Assert.AreEqual(hp, s.Eggs[0].Hp - spec.BaseHp, 0.51);
            Assert.AreEqual(100 * RanchRules.HatchVariantChanceFromVariantParent, lumi, 0.01);
        }

        [Test]
        public void KidFaceGrowsEvenlySoItIsNotSquashed()
        {
            // 얼굴 자리에 10×10 네모, 그 아래 몸. 새끼 그림에서도 네모는 네모여야 한다(다람쥐 얼굴이 찌그러진 지적).
            const int w = 60, h = 100;
            var px = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
                for (int x = 10; x < 50; x++)
                {
                    bool eye = y >= 70 && y < 80 && x >= 25 && x < 35; // 아래 줄부터 세므로 y가 큰 쪽이 위
                    int i = (y * w + x) * 4;
                    px[i] = (byte)(eye ? 255 : 0);
                    px[i + 3] = 255;
                }
            int ow, oh;
            var kid = LabiKidPicture.Shape(px, w, h, 0.5f, out ow, out oh);
            int minX = ow, maxX = 0, minY = oh, maxY = 0;
            for (int y = 0; y < oh; y++)
                for (int x = 0; x < ow; x++)
                    if (kid[(y * ow + x) * 4] > 127)
                    {
                        minX = System.Math.Min(minX, x);
                        maxX = System.Math.Max(maxX, x);
                        minY = System.Math.Min(minY, y);
                        maxY = System.Math.Max(maxY, y);
                    }
            Assert.AreEqual(maxX - minX, maxY - minY, 1);
            Assert.AreEqual(10 * LabiKidPicture.Head, maxX - minX + 1, 1.5);
            Assert.Less(oh, h * LabiKidPicture.Head, "몸은 머리만큼 커지지 않는다");
        }

        private static SaveData Save()
        {
            var s = new SaveData { Coins = 100, Day = 5 };
            s.SetLevel(BuildingId.Nursery, 1);
            s.SetLevel(BuildingId.Ranch, 3);
            return s;
        }

        private static MonsterInstance Add(SaveData s, string species, LabiGender g)
        {
            var spec = MonsterCatalog.Get(species);
            var m = new MonsterInstance { Id = s.NextMonsterId++, SpeciesId = species, Gender = g, Hp = spec.BaseHp, Attack = spec.BaseAttack, Speed = spec.BaseSpeed };
            s.Ranch.Add(m);
            return m;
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
