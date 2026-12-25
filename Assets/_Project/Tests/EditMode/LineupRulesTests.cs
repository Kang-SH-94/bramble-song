// 역할: 라비 고르기 창 미리 재기(LineupRules) 자동 테스트. 미리 본 편성이 실제로 세운 편성과 같은지 본다.
using System.Collections.Generic;
using System.Linq;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class LineupRulesTests
    {
        private static SaveData Save()
        {
            var save = new SaveData();
            save.SetLevel(BuildingId.Stage, BuildingRules.MaxLevel);
            int id = 1;
            foreach (var sp in new[] { "mole", "bear", "deer", "fox", "moth", "bird" }) save.Ranch.Add(new MonsterInstance { Id = id++, SpeciesId = sp });
            BandRules.Normalize(save);
            return save;
        }

        [Test]
        public void PreviewMatchesRealSeating()
        {
            for (int seat = 0; seat < BandRules.MaxSeats; seat++)
                for (int who = 1; who <= 6; who++)
                {
                    var save = Save();
                    BandRules.Seat(save, 0, 1);
                    BandRules.Seat(save, 1, 2);
                    BandRules.Seat(save, 3, 4);
                    var before = string.Join(",", save.BandSeats);
                    var preview = new List<MonsterInstance>();
                    LineupRules.MembersWith(save, seat, who, preview);
                    Assert.AreEqual(before, string.Join(",", save.BandSeats), "미리 보기가 저장을 바꿨다");
                    BandRules.Seat(save, seat, who);
                    var real = new List<MonsterInstance>();
                    BandRules.Members(save, real);
                    CollectionAssert.AreEqual(real.Select(m => m.Id), preview.Select(m => m.Id));
                }
        }

        [Test]
        public void NextEmptyWrapsAndStaysWhenFull()
        {
            var save = Save();
            BandRules.Seat(save, 4, 1);
            Assert.AreEqual(0, LineupRules.NextEmpty(save, 4));
            BandRules.Seat(save, 0, 2);
            Assert.AreEqual(1, LineupRules.NextEmpty(save, 4));
            for (int i = 0; i < 5; i++) BandRules.Seat(save, i, i + 1);
            Assert.AreEqual(2, LineupRules.NextEmpty(save, 2));
        }
    }
}
