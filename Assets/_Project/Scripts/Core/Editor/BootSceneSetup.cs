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
            Ensure(true);
        }

        private static void Ensure(bool force)
        {
            if (force || !File.Exists(Path))
            {
                if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Project", "Scenes");
                // 지금 열린 씬을 건드리지 않게 새 씬을 따로 열어 저장하고 닫는다.
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                EditorSceneManager.SaveScene(scene, Path);
                EditorSceneManager.CloseScene(scene, true);
                AssetDatabase.Refresh();
            }
            var scenes = EditorBuildSettings.scenes;
            if (scenes.Length != 1 || scenes[0].path != Path || !scenes[0].enabled)
            {
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Path, true) };
                UnityEngine.Debug.Log("[Bramble Song] Build Settings에 시작 씬을 등록했어요: " + Path);
            }
            // 처음 열었을 때 아무 씬도 없으면(Untitled) 시작 씬을 연다.
            var active = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path) && !active.isDirty && SceneManager.sceneCount == 1)
                EditorSceneManager.OpenScene(Path, OpenSceneMode.Single);
        }
    }
}
