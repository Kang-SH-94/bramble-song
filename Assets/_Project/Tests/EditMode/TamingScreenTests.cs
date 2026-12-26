// 역할: 새 테이밍창 규칙 검사. 풍경 그림 파일, 방울이 칸을 넘거나 이웃과 겹치지 않는지, 판·게이지·라비 자리, 편안함에 따라 번지는 풍경, 라비 자세.
// 붙이는 곳: 없음 (EditMode 테스트).
using System;
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TamingScreenTests
    {
        private static string Resource(string path)
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets", "_Project"))) dir = dir.Parent;
            Assert.IsNotNull(dir);
            return Path.Combine(dir.FullName, "Assets", "_Project", "Art", "Rhythm", "Resources", path + ".bytes");
        }

        [Test]
        public void EverySceneryPictureExists()
        {
            foreach (TamingScene scene in Enum.GetValues(typeof(TamingScene)))
                foreach (bool bloom in new[] { false, true })
                    Assert.IsTrue(File.Exists(Resource(TamingSceneRules.FileOf(scene, bloom))), scene + " " + bloom);
            for (int i = 0; i < 4; i++) Assert.IsTrue(File.Exists(Resource("RhythmFx/bud" + i)), "bud" + i);
        }

        [Test]
        public void SceneryFollowsThePlaceWhereTheLabiIsMet()
        {
            // 새소리 라비는 빈터와 샘가 두 곳에 산다: 만난 곳의 풍경이 나와야 한다
            Assert.AreEqual(TamingScene.Glade, TamingSceneRules.SceneAt("bird", HabitatId.Glade, false));
            Assert.AreEqual(TamingScene.Spring, TamingSceneRules.SceneAt("bird", HabitatId.Spring, false));
            Assert.AreEqual(TamingScene.Swamp, TamingSceneRules.SceneAt("croc", HabitatId.Swamp, false));
            Assert.AreEqual(TamingScene.Grove, TamingSceneRules.SceneAt("panther", HabitatId.Cave, true), "별빛 숲에서는 들어온 서식지가 아니라 숲 풍경");
            Assert.AreEqual(TamingScene.Cliff, TamingSceneRules.SceneAt("hawk", HabitatId.Spring, false));
        }

        [Test]
        public void HomeSceneryIsAPlaceTheLabiReallyLivesIn()
        {
            foreach (var spec in MonsterCatalog.All.Values)
            {
                if (spec.Id == "hawk") continue; // 폭풍매는 늘 구름 벼랑
                var home = TamingSceneRules.SceneOf(spec.Id);
                bool lives = spec.GroveOnly && home == TamingScene.Grove;
                foreach (var habitat in HabitatCatalog.All.Values)
                    if (Array.IndexOf(spec.Habitats ?? new HabitatId[0], habitat.Id) >= 0 || Array.IndexOf(habitat.FierceIds, spec.Id) >= 0)
                        lives |= TamingSceneRules.SceneAt(spec.Id, habitat.Id, false) == home;
                Assert.IsTrue(lives, spec.Id + " → " + home);
            }
        }

        [Test]
        public void OrbsStayInsideTheirRowAndCell()
        {
            float half = TamingSceneRules.OrbSize / 2 * MarkLayoutRules.MaxPop;
            Assert.LessOrEqual(half * 2, TamingSceneRules.RowHeight, "커진 방울이 줄 높이를 넘는다");
            float gap = MarkLayoutRules.BeatX(0, TamingSceneRules.SlotWidth, 0.5) - MarkLayoutRules.BeatX(0, TamingSceneRules.SlotWidth, 0);
            Assert.Less(TamingSceneRules.OrbSize, gap, "반 박 이웃 방울이 겹친다");
            for (int i = 0; i < 8; i++)
            {
                float x = MarkLayoutRules.BeatX(-TamingSceneRules.RowHalf, TamingSceneRules.SlotWidth, i / 2.0);
                Assert.GreaterOrEqual(x - half, -TamingSceneRules.RowHalf, "왼쪽 끝 방울이 줄 밖으로 나간다");
                Assert.LessOrEqual(x + half, TamingSceneRules.RowHalf, "오른쪽 끝 방울이 줄 밖으로 나간다");
            }
        }

        [Test]
        public void PartsOfThePanelDoNotOverlap()
        {
            float row = TamingSceneRules.RowHeight / 2;
            Assert.LessOrEqual(TamingSceneRules.CallY + row, TamingSceneRules.AnswerY - row, "두 줄이 겹친다");
            Assert.LessOrEqual(TamingSceneRules.AnswerY + row, TamingSceneRules.KeyTop, "키 칸이 대답 줄을 덮는다");
            Assert.LessOrEqual(TamingSceneRules.KeyTop + TamingSceneRules.KeyHeight, TamingSceneRules.KeyNameTop);
            Assert.LessOrEqual(TamingSceneRules.PanelTop + TamingSceneRules.PanelHeight, TamingSceneRules.DesignHeight);
            Assert.Less(TamingSceneRules.FootY, TamingSceneRules.PanelTop, "라비 발이 판에 가린다");
            Assert.Greater(TamingSceneRules.GaugeX - TamingSceneRules.GaugeHalf, TamingSceneRules.PanelHalf, "게이지가 판과 겹친다");
            // 그림판은 16:9라 가운데에서 화면 끝까지 960
            Assert.LessOrEqual(TamingSceneRules.GaugeX + TamingSceneRules.GaugeHalf, 960);
        }

        [Test]
        public void SceneryBloomsFromTheLabiOutward()
        {
            float near, far, lastNear = 0, lastFar = 0;
            for (int i = 0; i <= 20; i++)
            {
                TamingSceneRules.Bloom(i / 20f, out near, out far);
                Assert.GreaterOrEqual(near, lastNear);
                Assert.GreaterOrEqual(far, lastFar);
                Assert.GreaterOrEqual(near, far, "멀리가 둘레보다 먼저 밝아진다");
                lastNear = near;
                lastFar = far;
            }
            Assert.AreEqual(1, lastFar, 0.001f);
            TamingSceneRules.Bloom(0, out near, out far);
            Assert.AreEqual(0, near + far, 0.001f);
        }

        [Test]
        public void LabiShowsItsSideWhileCallingAndFlinchesAtMistakes()
        {
            Assert.AreEqual(PortraitPoseKind.Side, TamingSceneRules.PoseOf(false, true, 0.9, 99, 99, 0.1), "부르는 동안은 몸짓이 읽히는 옆모습");
            Assert.AreEqual(PortraitPoseKind.Alert, TamingSceneRules.PoseOf(false, false, 0.1, 99, 99, 99));
            Assert.AreEqual(PortraitPoseKind.Front, TamingSceneRules.PoseOf(false, false, 0.9, 99, 99, 99));
            Assert.AreEqual(PortraitPoseKind.Alert, TamingSceneRules.PoseOf(false, false, 0.9, 99, 99, 0.1));
        }

        [Test]
        public void EveryGestureKeyHasASpotInsideThePicture()
        {
            foreach (var spec in MonsterCatalog.All.Values)
                foreach (var key in GestureBodyParts.KeysFor(spec.Id))
                {
                    float x, y;
                    TamingSceneRules.AnchorOf(key, out x, out y);
                    Assert.That(x, Is.InRange(0.05f, 0.95f), spec.Id);
                    Assert.That(y, Is.InRange(0.05f, 0.95f), spec.Id);
                }
        }
    }
}
