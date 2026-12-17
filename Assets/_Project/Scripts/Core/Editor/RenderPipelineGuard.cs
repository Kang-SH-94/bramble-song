// 역할: 에디터를 열거나 코드가 다시 컴파일될 때, 그리기 방식(렌더 파이프라인)이 저장소의 URP 2D 설정을 쓰는지 확인하고 아니면 맞춘다.
// 붙이는 곳: 붙이지 않는다. [InitializeOnLoad]로 에디터가 스스로 부른다.
// 왜: Unity는 켜져 있는 동안 받아온(pull) ProjectSettings/GraphicsSettings.asset을 바로 다시 읽지 않을 수 있다.
//     그러면 에디터를 껐다 켜기 전까지 옛 방식(Built-in)으로 그리고, 나중에 프로젝트를 저장할 때 옛 값으로 덮어써
//     GitHub Desktop 변경 목록에 뜬다. 코드가 다시 컴파일될 때 여기서 맞춰 두면 재시작 없이 바로 URP 2D로 그린다.
using UnityEditor;
using UnityEngine.Rendering;

namespace BrambleSong.EditorTools
{
    [InitializeOnLoad]
    internal static class RenderPipelineGuard
    {
        // Assets/_Project/Rendering/URP2D_Pipeline.asset 의 GUID(.meta). 파일을 옮겨도 GUID는 그대로라 경로 대신 쓴다.
        private const string PipelineGuid = "af4fb6a0b4bb4edbbc43036eaf2d9b48";

        static RenderPipelineGuard()
        {
            // 갓 받은 저장소를 처음 열 때는 에셋 가져오기가 끝나기 전일 수 있어 한 박자 뒤에 확인한다(작업 규칙 2번).
            EditorApplication.delayCall += Apply;
        }

        private static void Apply()
        {
            // Play 중에 바꾸면 그리던 화면이 중간에 다시 만들어진다. Play가 아닐 때(다음 컴파일·다음 열기) 맞춘다.
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            string path = AssetDatabase.GUIDToAssetPath(PipelineGuid);
            if (string.IsNullOrEmpty(path)) return; // 아직 가져오기 전이면 다음 기회에
            var asset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(path);
            if (asset == null) return;
            if (GraphicsSettings.defaultRenderPipeline == asset) return; // 이미 맞으면 아무것도 안 바꾼다(변경 목록 그대로)
            GraphicsSettings.defaultRenderPipeline = asset;
        }
    }
}
