// 역할: 빌드하는 동안만 게임 아이콘(보름달과 솜털쥐)을 프로젝트 설정에 넣는다. 실행 파일·창·작업 표시줄이 모두 이 아이콘을 쓴다.
// 붙이는 곳: 없음. ShareBuild.Build가 빌드 앞뒤로 Apply / Restore를 부른다.
// 왜 프로젝트 설정에 늘 넣어 두지 않나: 설정은 그림 에셋(PNG + .meta)을 가리켜야 하는데, 손으로 만든 PNG .meta는 Unity가 다시 써서
//     변경 목록에 뜬다(작업 규칙 4번). 그래서 원본은 .bytes로 두고 빌드 때 git에 안 올리는 Generated 폴더에 PNG로 풀어 쓴다.
// 원본: 이 파일 옆 AppIcon/icon_<크기>.bytes. 48칸 이하는 얼굴만 당긴 그림이라 큰 그림을 줄여 쓰지 않는다.
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace BrambleSong.EditorTools
{
    internal static class AppIcon
    {
        private const string SourceFolder = "Assets/_Project/Scripts/Core/Editor/AppIcon";
        private const string OutputFolder = "Assets/_Project/Art/Generated/AppIcon";
        private const int LargestSource = 512; // Unity는 1024칸도 묻지만 Windows는 256칸까지만 쓴다

        /// <summary>아이콘을 넣고, 되돌릴 때 쓸 원래 아이콘을 돌려준다.</summary>
        public static Texture2D[] Apply()
        {
            NamedBuildTarget target = NamedBuildTarget.Standalone;
            Texture2D[] before = PlayerSettings.GetIcons(target, IconKind.Application);
            int[] sizes = PlayerSettings.GetIconSizes(target, IconKind.Application);
            Directory.CreateDirectory(OutputFolder);
            var icons = new Texture2D[sizes.Length];
            for (int i = 0; i < sizes.Length; i++) icons[i] = Load(Mathf.Min(sizes[i], LargestSource));
            PlayerSettings.SetIcons(target, icons, IconKind.Application);
            return before;
        }

        public static void Restore(Texture2D[] before)
        {
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, before, IconKind.Application);
        }

        private static Texture2D Load(int size)
        {
            string source = SourceFolder + "/icon_" + size + ".bytes";
            // 없는 크기를 조용히 넘기면 그 크기만 유니티 모양으로 나온다. 빌드를 멈춰 알린다.
            if (!File.Exists(source)) throw new BuildFailedException("[빌드] 아이콘 원본이 없어요: " + source);
            string path = OutputFolder + "/icon_" + size + ".png";
            File.Copy(source, path, true);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None; // 48칸이 64칸으로 늘어나 흐려지지 않게
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
