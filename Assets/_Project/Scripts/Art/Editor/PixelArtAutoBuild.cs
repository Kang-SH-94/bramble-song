// 역할: 에디터를 열거나 코드가 다시 컴파일된 뒤, 그림 결과물이 없거나 그림 원본·만드는 코드가 바뀌었으면
// "그림 만들기"를 스스로 한 번 돌린다. 받아오기(Pull) 뒤 메뉴 누르기를 잊어 옛 그림이나 단색 덩어리로 테스트하는 일을 막는다.
// 붙이는 곳: 없음 (에디터가 스스로 부른다). 메뉴 "Bramble Song → 그림 만들기"는 그대로 쓸 수 있다.
using System.IO;
using System.Security.Cryptography;
using System.Text;
using BrambleSong.Logic;
using UnityEditor;
using UnityEngine;

namespace BrambleSong.Art.EditorTools
{
    [InitializeOnLoad]
    public static class PixelArtAutoBuild
    {
        private const string GeneratedRoot = "Assets/_Project/Art/Generated";
        // 결과물 폴더 안(git 제외)에 둔다: PC마다 "마지막으로 만든 원본"이 다를 수 있어서.
        private const string HashFile = GeneratedRoot + "/source-hash.txt";
        private const string LibraryFile = GeneratedRoot + "/Resources/" + PixelArtLibrary.ResourcePath + ".asset";
        // 만드는 방식(기준점, 가져오기 설정, 그림 표)이 바뀌어도 다시 만들도록 만드는 코드도 같이 센다.
        private static readonly string[] CodeFolders =
        {
            "Assets/_Project/Scripts/Art/Editor",
            "Assets/_Project/Scripts/Art/Logic",
        };

        static PixelArtAutoBuild()
        {
            // 컴파일 직후에는 AssetDatabase가 바쁠 수 있어 에디터가 한숨 돌린 뒤 확인한다 (소리 만들기와 같은 방식).
            EditorApplication.delayCall += BuildIfNeeded;
        }

        private static void BuildIfNeeded()
        {
            // 작업 규칙 4번: Play 중에는 만들지 않는다.
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            string sourceRoot = PixelArtSources.FindSourceRoot(Directory.GetCurrentDirectory());
            if (sourceRoot == null) return; // 원본이 없으면 PixelArtBuilder가 오류를 알린다. 여기서는 조용히 넘어간다.

            string expected = ComputeHash(sourceRoot);
            bool upToDate = File.Exists(LibraryFile) && File.Exists(HashFile) && File.ReadAllText(HashFile) == expected;
            if (upToDate) return;

            EnsureSpriteAtlasV2();
            Debug.Log("[Art] 그림 결과물이 없거나 그림 원본이 바뀌어서 그림을 새로 만들어요.");
            PixelArtBuilder.Build();
            // 만들기에 실패해 그림 표가 없으면 표시를 남기지 않는다: 다음에 에디터를 열 때 다시 해 본다.
            if (File.Exists(LibraryFile)) File.WriteAllText(HashFile, expected);
        }

        /// <summary>
        /// 아틀라스는 Sprite Atlas V2가 켜져 있어야 만들어진다. 꺼져 있으면 사람이 설정 창을 찾아가야 해서, 여기서 켠다.
        /// 이 값은 프로젝트 설정(ProjectSettings/EditorSettings.asset)이라 모든 PC에 같이 쓰인다.
        /// </summary>
        private static void EnsureSpriteAtlasV2()
        {
            if (EditorSettings.spritePackerMode.ToString().StartsWith("SpriteAtlasV2")) return;
            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
            Debug.Log("[Art] Sprite Packer(스프라이트 패커)를 Sprite Atlas V2 - Enabled(켜짐)로 바꿨어요.");
        }

        /// <summary>원본 폴더와 만드는 코드의 파일 이름·내용을 순서대로 이어 MD5로 줄인다.</summary>
        private static string ComputeHash(string sourceRoot)
        {
            using (var md5 = MD5.Create())
            {
                AddFolder(md5, sourceRoot, "*.txt");
                foreach (var folder in CodeFolders)
                    if (Directory.Exists(folder)) AddFolder(md5, folder, "*.cs");
                md5.TransformFinalBlock(new byte[0], 0, 0);
                var sb = new StringBuilder(32);
                foreach (var b in md5.Hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        private static void AddFolder(MD5 md5, string folder, string pattern)
        {
            var files = Directory.GetFiles(folder, pattern, SearchOption.AllDirectories);
            // 정렬: 운영체제마다 파일 목록 순서가 달라 같은 원본인데 다른 값이 나오지 않게 한다.
            System.Array.Sort(files, System.StringComparer.Ordinal);
            foreach (var f in files)
            {
                var name = Encoding.UTF8.GetBytes(Path.GetFileName(f));
                md5.TransformBlock(name, 0, name.Length, null, 0);
                // 줄바꿈을 맞춘다: git이 Windows에서 CRLF로 받으면 내용은 같은데 값이 달라져 매번 다시 만들게 된다.
                var text = File.ReadAllText(f).Replace("\r\n", "\n");
                var bytes = Encoding.UTF8.GetBytes(text);
                md5.TransformBlock(bytes, 0, bytes.Length, null, 0);
            }
        }
    }
}
