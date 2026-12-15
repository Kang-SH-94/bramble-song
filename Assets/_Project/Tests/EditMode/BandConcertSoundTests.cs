// 역할: 공연 소리가 박에 맞는지 테스트. 맞힌 음이 누른 순간이 아니라 박 자리에 울리는지, 꾸밈음이 엇박으로 쏠리지 않는지 본다.
// 왜: 테스트 소감 "박자도 엇박도 심하고 노래처럼 안 들린다". 맞힌 음이 판정 폭만큼 흔들렸고, 어려움 꾸밈음이 모두 엇박이었다.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandConcertSoundTests
    {
        [Test]
        public void EarlyHitWaitsForTheBeat()
        {
            Assert.AreEqual(10.0, BandHitSound.When(10.0, 9.9), 1e-9, "일찍 치면 박 자리(10초)에 울린다");
            Assert.AreEqual(10.08, BandHitSound.When(10.0, 10.08), 1e-9, "늦게 치면 바로 울린다");
            Assert.AreEqual(0.52, BandHitSound.Length(0.6, 10.0, 10.08), 1e-9, "늦은 만큼 짧게");
            Assert.AreEqual(0.6, BandHitSound.Length(0.6, 10.0, 9.9), 1e-9, "일찍 치면 길이 그대로");
            Assert.AreEqual(BandHitSound.MinLength, BandHitSound.Length(0.05, 10.0, 10.1), 1e-9);
        }

        [Test]
        public void EmbellishmentsStayMostlyOnTheBeat()
        {
            foreach (var id in BandSongBook.Order)
                foreach (var d in new[] { BandDifficulty.Normal, BandDifficulty.Hard })
                {
                    var song = BandSongBook.Get(id);
                    var members = new List<MonsterInstance>
                    {
                        new MonsterInstance { Id = 1, SpeciesId = "mole" }, new MonsterInstance { Id = 2, SpeciesId = "bear" },
                        new MonsterInstance { Id = 3, SpeciesId = "deer" }, new MonsterInstance { Id = 4, SpeciesId = "mouse" },
                    };
                    var plain = new List<BandNote>();
                    BandArranger.Arrange(song, members, plain);
                    var arranged = new List<BandNote>(plain);
                    BandEmbellisher.Embellish(song, members, d, arranged);
                    int added = arranged.Count - plain.Count, off = 0;
                    int plainOff = 0;
                    foreach (var n in plain) if (n.Step % 2 != 0) plainOff++;
                    foreach (var n in arranged) if (n.Step % 2 != 0) off++;
                    off -= plainOff;
                    Assert.Greater(added, 0);
                    Assert.LessOrEqual(off, added * 0.5, id + " " + d + ": 더한 꾸밈음의 절반 넘게 엇박이면 박이 흐려진다");
                }
        }
    }
}
