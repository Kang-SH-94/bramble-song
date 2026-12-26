// 역할: 우두머리전 한 장면(BossSceneRules)의 자리를 확인한다 — 아무도 화면 밖으로 잘리지 않고, 노트 길·왼쪽 칸을 덮지 않는다.
// 붙이는 곳: 없음 (EditMode 테스트).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BossSceneTests
    {
        // 화면 반 너비(설계 픽셀, 높이 1080): 16:10, 16:9, 21:9
        private static readonly float[] Halves = { 864, 960, 1260 };
        private static readonly int[] KeyCounts = { 4, 6, 8 };

        [Test]
        public void ConcertCastStaysInsideTheScreen()
        {
            foreach (float half in Halves)
                foreach (int keys in KeyCounts)
                {
                    float k, boss, companion, shepherd;
                    BossSceneRules.ConcertSpots(half, keys, out k, out boss, out companion, out shepherd);
                    Assert.LessOrEqual(-boss + BossSceneRules.BossHalf * k, half, "우두머리 " + half + "/" + keys);
                    Assert.LessOrEqual(shepherd + BossSceneRules.ShepherdHalf * k, half, "목동 " + half + "/" + keys);
                    Assert.Less(companion, shepherd, "동료가 목동보다 우두머리 쪽에 선다");
                }
        }

        [Test]
        public void ConcertCastDoesNotCoverTheNoteRoad()
        {
            foreach (int keys in KeyCounts)
            {
                float k, boss, companion, shepherd;
                BossSceneRules.ConcertSpots(960, keys, out k, out boss, out companion, out shepherd);
                float road = RhythmRoad.ClearHalf(keys, BossSceneRules.ConcertFootY);
                Assert.GreaterOrEqual(-boss - BossSceneRules.BossHalf * k, road - 1, "우두머리 " + keys);
                // 동료는 난간에 조금 걸칠 수 있어도 노트가 지나는 칸은 덮지 않는다
                float lanes = RhythmRoad.HalfWidth(keys) * RhythmRoad.ScaleAtY(BossSceneRules.ConcertFootY);
                Assert.GreaterOrEqual(companion - BossSceneRules.CompanionHalf * k, lanes, "동료 " + keys);
            }
        }

        [Test]
        public void DuelCastFacesEachOtherWithoutStandingOnOneSpot()
        {
            Assert.Less(BossSceneRules.BossX, BossSceneRules.CompanionX);
            Assert.GreaterOrEqual(BossSceneRules.ShepherdX - BossSceneRules.CompanionX, BossSceneRules.CompanionHalf + 60);
            Assert.GreaterOrEqual(BossSceneRules.CompanionX - BossSceneRules.BossX, TamingSceneRules.LabiHalf, "우두머리 그림과 겹쳐 서지 않는다");
        }

        [Test]
        public void DuelTextsFloatAboveTheHeads()
        {
            float heads = TamingSceneRules.FootY - BossSceneRules.ShepherdFootUp - BossSceneRules.ShepherdHeight;
            Assert.LessOrEqual(BossSceneRules.JudgeY + 64, heads);
            // 2단계를 기다릴 때 알림 줄도 머리 위
            Assert.LessOrEqual(BossSceneRules.WaitMessageY, BossSceneRules.ConcertFootY - BossSceneRules.ShepherdFootUp - BossSceneRules.ShepherdHeight);
        }
    }
}
