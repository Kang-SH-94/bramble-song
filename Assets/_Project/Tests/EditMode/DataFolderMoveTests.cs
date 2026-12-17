// 역할: 게임 이름을 바꾼 뒤 옛 저장 폴더를 새 폴더로 옮기는 규칙(DataFolderMove) 테스트.
// 왜: 제품 이름을 bramble-song → Labi Harmony로 바꾸면 저장 폴더가 달라져 지금까지의 저장이 안 보인다(작업 규칙 8번).
//     또 "새로 시작"으로 지운 자동 저장이 다음 실행에 옛 폴더에서 되살아나면 안 된다.
using System;
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class DataFolderMoveTests
    {
        private string root;

        [SetUp]
        public void SetUp()
        {
            root = Path.Combine(Path.GetTempPath(), "dfm_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }

        private string OldDir { get { return Path.Combine(root, "DefaultCompany", "bramble-song"); } }
        private string NewDir { get { return Path.Combine(root, "ACCENT", "Labi Harmony"); } }

        [Test]
        public void CopiesSavesAndSettingsButNotLogsOrLogFolders()
        {
            Directory.CreateDirectory(Path.Combine(OldDir, "PlayJournal"));
            File.WriteAllText(Path.Combine(OldDir, "save.json"), "auto");
            File.WriteAllText(Path.Combine(OldDir, "save_slot2.json"), "slot2");
            File.WriteAllText(Path.Combine(OldDir, "settings.json"), "opts");
            File.WriteAllText(Path.Combine(OldDir, "Player.log"), "log");
            File.WriteAllText(Path.Combine(OldDir, "PlayJournal", "day.txt"), "big");

            Assert.AreEqual(3, DataFolderMove.Run(NewDir));
            Assert.AreEqual("auto", File.ReadAllText(Path.Combine(NewDir, "save.json")));
            Assert.AreEqual("slot2", File.ReadAllText(Path.Combine(NewDir, "save_slot2.json")));
            Assert.AreEqual("opts", File.ReadAllText(Path.Combine(NewDir, "settings.json")));
            Assert.IsFalse(File.Exists(Path.Combine(NewDir, "Player.log")), "Unity 로그는 안 옮긴다");
            Assert.IsFalse(Directory.Exists(Path.Combine(NewDir, "PlayJournal")), "기록 폴더는 안 옮긴다");
            Assert.IsTrue(File.Exists(Path.Combine(OldDir, "save.json")), "옛 폴더는 사본으로 남긴다");
        }

        [Test]
        public void RunsOnlyOnceSoDeletedAutosaveDoesNotComeBack()
        {
            Directory.CreateDirectory(OldDir);
            File.WriteAllText(Path.Combine(OldDir, "save.json"), "auto");
            Assert.AreEqual(1, DataFolderMove.Run(NewDir));
            File.Delete(Path.Combine(NewDir, "save.json")); // 새로 시작으로 자동 저장을 지웠다
            Assert.AreEqual(0, DataFolderMove.Run(NewDir));
            Assert.IsFalse(File.Exists(Path.Combine(NewDir, "save.json")), "지운 자동 저장이 되살아나면 안 된다");
        }

        [Test]
        public void DoesNotOverwriteNewerFilesInNewFolder()
        {
            Directory.CreateDirectory(OldDir);
            Directory.CreateDirectory(NewDir);
            File.WriteAllText(Path.Combine(OldDir, "settings.json"), "old");
            File.WriteAllText(Path.Combine(NewDir, "settings.json"), "new");
            DataFolderMove.Run(NewDir);
            Assert.AreEqual("new", File.ReadAllText(Path.Combine(NewDir, "settings.json")));
        }

        [Test]
        public void NothingHappensWithoutOldFolder()
        {
            Assert.AreEqual(0, DataFolderMove.Run(NewDir));
            Assert.IsFalse(Directory.Exists(NewDir), "옛 폴더가 없으면 새 폴더도 만들지 않는다");
        }

        [Test]
        public void FindsMacStyleOldFolder()
        {
            var c = DataFolderMove.OldFolderCandidates(Path.Combine(root, "com.ACCENT.Labi-Harmony"));
            Assert.Contains(Path.Combine(root, "com.DefaultCompany.bramble-song"), c);
        }
    }
}
