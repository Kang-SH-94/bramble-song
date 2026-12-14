// 역할: 빌드에 넣을 시작 씬(Boot)을 만들고 Build Settings(빌드 설정)에 등록한다.
// 이 게임은 화면(타이틀, 튜토리얼, 마을, 지도, 서식지)을 씬이 아니라 코드로 갈아 끼운다(GameRoot.GoTo).
// 그래서 빌드에는 빈 시작 씬 하나만 있으면 되고, 씬이 뜨면 GameRoot가 스스로 만들어져 타이틀부터 띄운다.
// 붙이는 곳: 없음. 에디터를 열 때 스스로 돌고(없을 때만 만든다), 메뉴 Bramble Song > 시작 씬 다시 만들기로도 부를 수 있다.
// 결과물(Assets/_Project/Scenes/Boot.unity)은 git에 올리지 않는다(.gitignore).
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace BrambleSong.EditorTools
{
    [InitializeOnLoad]
    public static class BootSceneSetup
    {
        public const string Folder = "Assets/_Project/Scenes";
        public const string Path = Folder + "/Boot.unity";

        static BootSceneSetup()
        {
            // 에디터가 다 뜬 뒤에 한 번. Play 중에는 건드리지 않는다.
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                Ensure(false);
            };
        }

        [MenuItem("Bramble Song/시작 씬 다시 만들기 (Build Settings 등록)")]
        private static void Rebuild()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                UnityEngine.Debug.LogWarning("[Bramble Song] Play를 멈춘 뒤 다시 눌러 주세요.");
                return;
            }
            Ensure(true);
        }

        private static void Ensure(bool force)
        {
            bool openedBoot = false;
            if (force || !File.Exists(Path))
            {
                if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Project", "Scenes");
                if (!CreateBootScene(out openedBoot)) return;
                AssetDatabase.Refresh();
            }
            var scenes = EditorBuildSettings.scenes;
            if (scenes.Length != 1 || scenes[0].path != Path || !scenes[0].enabled)
            {
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Path, true) };
                UnityEngine.Debug.Log("[Bramble Song] Build Settings에 시작 씬을 등록했어요: " + Path);
            }
            // 처음 열었을 때 아무 씬도 없으면(Untitled) 시작 씬을 연다.
            if (!openedBoot && IsOnlyEmptyUntitledScene())
                EditorSceneManager.OpenScene(Path, OpenSceneMode.Single);
        }

        // 빈 Boot 씬을 만들어 Path에 저장한다. 만들었으면 true.
        // openedBoot: 만든 Boot 씬이 지금 열린 씬으로 남았는지.
        private static bool CreateBootScene(out bool openedBoot)
        {
            openedBoot = false;
            // 왜: Boot 씬이 이미 열려 있으면 같은 경로로 저장할 수 없다
            // ("Overwriting the same path as another open scene is not allowed"). 메뉴로 다시 만들 때 생긴다.
            // Boot는 코드가 만드는 빈 씬이라 버려도 잃을 것이 없으므로, 먼저 비우고 새로 만든다.
            var openBoot = SceneManager.GetSceneByPath(Path);
            if (openBoot.IsValid())
            {
                if (SceneManager.sceneCount == 1)
                {
                    // 열린 씬이 Boot 하나뿐이면 닫을 수 없으니(Unity는 씬 0개를 허용하지 않는다) 그 자리를 새 씬으로 바꾼다.
                    var replaced = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    EditorSceneManager.SaveScene(replaced, Path);
                    openedBoot = true;
                    return true;
                }
                EditorSceneManager.CloseScene(openBoot, true);
            }
            // 왜 경우를 나누나: Unity는 저장 안 된 Untitled(제목 없는) 씬이 열려 있으면
            // Additive(덧붙여 열기)로 새 씬을 못 만들고 InvalidOperationException을 낸다.
            // 저장소를 처음 받아 열면 늘 Untitled 씬 하나만 열려 있으므로 첫 열기에서 꼭 이 경우가 된다.
            if (IsOnlyEmptyUntitledScene())
            {
                // 버릴 것이 없는 빈 Untitled 씬뿐이면 그 자리에 Boot 씬을 만들고 그대로 열어 둔다.
                var single = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(single, Path);
                openedBoot = true;
                return true;
            }
            if (HasUntitledScene())
            {
                // 사용자가 손댄 Untitled 씬이 있으면 그 내용을 지우지 않도록 만들지 않고 안내만 한다(묻는 창은 띄우지 않는다).
                UnityEngine.Debug.LogWarning("[Bramble Song] 저장 안 된 Untitled 씬이 열려 있어 시작 씬을 아직 못 만들었어요. " +
                    "File(파일) → New Scene(새 씬)으로 바꾼 뒤 메뉴 Bramble Song → 시작 씬 다시 만들기를 눌러 주세요.");
                return false;
            }
            // 저장된 씬만 열려 있으면 그 씬을 건드리지 않게 새 씬을 따로 열어 저장하고 닫는다.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SaveScene(scene, Path);
            EditorSceneManager.CloseScene(scene, true);
            return true;
        }

        // 열린 씬이 손대지 않은 Untitled 씬 하나뿐인지(에디터를 처음 연 상태).
        private static bool IsOnlyEmptyUntitledScene()
        {
            if (SceneManager.sceneCount != 1) return false;
            var active = SceneManager.GetActiveScene();
            return string.IsNullOrEmpty(active.path) && !active.isDirty;
        }

        private static bool HasUntitledScene()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path)) return true;
            return false;
        }
    }
}
