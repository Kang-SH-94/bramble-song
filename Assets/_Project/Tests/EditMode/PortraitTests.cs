// 역할: 도감·달래기 큰 라비 그림(초상)의 움직임 규칙과 초상 그림 원본(층 크기, 빠진 층)을 검사한다.
using System.Collections.Generic;
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PortraitMotionTests
    {
        [Test]
        public void SameInputGivesSamePose()
        {
            // 난수 없이 시간·seed로만 정해진다: 같은 때 같은 자세(버그 재현·테스트용).
            int seed = PortraitMotion.SeedOf("sheep");
            for (double t = 0; t < 20; t += 0.37)
            {
                var a = PortraitMotion.Compute(t, seed, PortraitReaction.None, 0);
                var b = PortraitMotion.Compute(t, seed, PortraitReaction.None, 0);
                Assert.AreEqual(a.BreathY, b.BreathY);
                Assert.AreEqual(a.Blink, b.Blink);
                Assert.AreEqual(a.EarFrame, b.EarFrame);
            }
            Assert.AreEqual(PortraitMotion.SeedOf("fox"), PortraitMotion.SeedOf("fox"));
            Assert.AreNotEqual(PortraitMotion.SeedOf("fox"), PortraitMotion.SeedOf("sheep"));
        }

        [Test]
        public void IdleStaysSmallAndOnTheGround()
        {
            // 가만히 있을 때는 1~2칸만 움직인다(눈이 피로하지 않게, 작업 규칙 10번). 다리·전체는 땅에 그대로.
            int seed = PortraitMotion.SeedOf("fox");
            for (double t = 0; t < 30; t += 0.05)
            {
                var p = PortraitMotion.Compute(t, seed, PortraitReaction.None, 0);
                Assert.That(p.BreathY, Is.InRange(0f, 1f));
                Assert.That(p.HeadY, Is.InRange(0f, 0.6f));
                Assert.AreEqual(0f, p.AllX);
                Assert.AreEqual(0f, p.AllY);
                Assert.AreEqual(0f, p.LegFrontY);
                Assert.AreEqual(0f, p.LegBackY);
            }
        }

        [Test]
        public void BlinksNowAndThenButNotOften()
        {
            // 30초에 깜빡임이 4~12번, 감은 시간은 전체의 10% 아래(늘 감고 있거나 한 번도 안 감으면 안 된다).
            int seed = PortraitMotion.SeedOf("sheep");
            int blinks = 0, closedSteps = 0, steps = 0;
            bool was = false;
            for (double t = 0; t < 30; t += 0.01)
            {
                bool b = PortraitMotion.Compute(t, seed, PortraitReaction.None, 0).Blink;
                if (b && !was) blinks++;
                if (b) closedSteps++;
                was = b;
                steps++;
            }
            Assert.That(blinks, Is.InRange(4, 12));
            Assert.Less(closedSteps, steps / 10);
        }

        [Test]
        public void ReactionsMoveTheMatchingPartAndEnd()
        {
            int seed = 7;
            var idle = PortraitMotion.Compute(1.0, seed, PortraitReaction.None, 0);
            // 앞발 몸짓은 앞발을 든다, 뒷발은 뒷발을, 기쁨은 뛰고 눈을 웃는 모양(감음)으로.
            Assert.Greater(PortraitMotion.Compute(1.0, seed, PortraitReaction.Paw, 0.25).LegFrontY, 1f);
            Assert.Greater(PortraitMotion.Compute(1.0, seed, PortraitReaction.Foot, 0.25).LegBackY, 1f);
            var happy = PortraitMotion.Compute(1.0, seed, PortraitReaction.Happy, 0.27);
            Assert.Greater(happy.AllY, 3f);
            Assert.IsTrue(happy.Blink);
            Assert.AreEqual(1, PortraitMotion.Compute(1.0, seed, PortraitReaction.Ear, 0.1).EarFrame);
            Assert.AreNotEqual(0f, PortraitMotion.Compute(1.0, seed, PortraitReaction.Flinch, 0.05).AllX);
            // 반응 시간이 지나면 가만히 있을 때와 같다.
            foreach (PortraitReaction r in System.Enum.GetValues(typeof(PortraitReaction)))
            {
                var after = PortraitMotion.Compute(1.0, seed, r, PortraitMotion.ReactionLength(r) + 0.01);
                Assert.AreEqual(idle.AllY, after.AllY, r.ToString());
                Assert.AreEqual(idle.LegFrontY, after.LegFrontY, r.ToString());
                Assert.AreEqual(idle.HeadY, after.HeadY, r.ToString());
            }
        }

        [Test]
        public void ReactionsNeverLeaveTheHopRoom()
        {
            // 그리는 쪽이 칸 위에 6칸(HopRoom)을 남긴다. 어떤 반응도 그보다 높이 뛰면 칸 밖으로 나간다.
            foreach (PortraitReaction r in System.Enum.GetValues(typeof(PortraitReaction)))
            {
                for (double a = 0; a < 1; a += 0.01)
                {
                    var p = PortraitMotion.Compute(3.3, 11, r, a);
                    Assert.LessOrEqual(p.AllY + p.BreathY + p.HeadY, 6f, r + " " + a);
                    Assert.LessOrEqual(System.Math.Abs(p.AllX), 2f, r + " " + a);
                }
            }
        }

        [Test]
        public void GestureNumbersMapToBodyParts()
        {
            // 달래기 몸짓 번호(꼬리·앞발·귀·고개·발·몸·등·입)와 같은 순서.
            Assert.AreEqual(PortraitReaction.Tail, PortraitMotion.FromGesture((int)PhraseKind.Fall));
            Assert.AreEqual(PortraitReaction.Paw, PortraitMotion.FromGesture(1));
            Assert.AreEqual(PortraitReaction.Mouth, PortraitMotion.FromGesture(7));
            Assert.AreEqual(PortraitReaction.None, PortraitMotion.FromGesture(-1));
            Assert.AreEqual(PortraitReaction.None, PortraitMotion.FromGesture(8));
        }

        [Test]
        public void CalmPicksTheMostRecentEvent()
        {
            double age;
            // 아무 일도 없으면 반응 없음.
            Assert.AreEqual(PortraitReaction.None, CalmPortraitRules.Pick(-1, 99, 99, Judgement.Perfect, 99, out age));
            // 방금 몸짓을 했으면 그 부위.
            Assert.AreEqual(PortraitReaction.Ear, CalmPortraitRules.Pick(2, 0.1, 99, Judgement.Perfect, 0.05, out age));
            Assert.AreEqual(0.1, age, 1e-9);
            // 실수가 더 최근이면 움찔, 맞은 판정(완벽)은 움찔이 아니다.
            Assert.AreEqual(PortraitReaction.Flinch, CalmPortraitRules.Pick(2, 0.2, 99, Judgement.Miss, 0.05, out age));
            Assert.AreEqual(PortraitReaction.Ear, CalmPortraitRules.Pick(2, 0.2, 99, Judgement.Good, 0.05, out age));
            // 깨끗한 대답 뒤에는 기쁨.
            Assert.AreEqual(PortraitReaction.Happy, CalmPortraitRules.Pick(0, 0.4, 0.1, Judgement.Perfect, 0.1, out age));
            // 같은 때면 움찔이 앞선다(실수가 또렷이 보이게).
            Assert.AreEqual(PortraitReaction.Flinch, CalmPortraitRules.Pick(0, 0.1, 0.1, Judgement.WrongNote, 0.1, out age));
            // 시간이 지난 일은 무시.
            Assert.AreEqual(PortraitReaction.None, CalmPortraitRules.Pick(0, 5, 5, Judgement.Miss, 5, out age));
        }
    }

    public class PortraitArtTests
    {
        private static readonly string[] Parts = { "tail", "leg_back", "body", "leg_front", "head", "ear" };

        [Test]
        public void PortraitLayersShareOneCanvas()
        {
            // 초상 층은 같은 캔버스에 겹쳐 그리므로 크기가 모두 같아야 부위가 제자리에 놓인다.
            var root = PixelArtSources.FindSourceRoot(Directory.GetCurrentDirectory())
                       ?? PixelArtSources.FindSourceRoot(TestContext.CurrentContext.TestDirectory);
            Assert.IsNotNull(root, "그림 원본 폴더를 찾지 못했다");
            var byName = new Dictionary<string, PixelSprite>();
            foreach (var s in PixelArtSources.LoadAll(root)) byName[s.Name] = s;
            int found = 0;
            foreach (var id in MonsterCatalog.All.Keys)
            {
                PixelSprite body;
                if (!byName.TryGetValue("portrait." + id + ".body", out body)) continue; // 초상이 없는 종은 게임 그림을 키워 쓴다
                found++;
                Assert.AreEqual(1, body.CountOf("idle"), id + " 몸통 층");
                foreach (var part in Parts)
                {
                    PixelSprite layer;
                    if (!byName.TryGetValue("portrait." + id + "." + part, out layer)) continue;
                    Assert.AreEqual(body.Width, layer.Width, id + "." + part + " 너비");
                    Assert.AreEqual(body.Height, layer.Height, id + "." + part + " 높이");
                    Assert.That(layer.CountOf("idle"), Is.InRange(1, 2), id + "." + part + " 장 수(기본 + 움직인 모양)");
                }
                Assert.IsTrue(byName.ContainsKey("portrait." + id + ".head"), id + " 머리 층");
                Assert.AreEqual(1, byName["portrait." + id + ".head"].CountOf("blink"), id + " 감은 눈");
            }
            // 이끼양 임시 초상이 있어야 한다(사용자 요청 그림 느낌).
            Assert.GreaterOrEqual(found, 1);
            Assert.IsTrue(byName.ContainsKey("portrait.sheep.body"));
        }
    }
}
