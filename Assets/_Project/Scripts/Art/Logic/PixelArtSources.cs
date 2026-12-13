// 역할: Art/Source 폴더의 그림 원본을 모두 읽고, 그림 규칙(접지, 크기, 빠진 키)을 검사한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 에디터 메뉴와 EditMode 테스트가 함께 쓴다.
using System.Collections.Generic;
using System.IO;

namespace BrambleSong.Logic
{
    public static class PixelArtSources
    {
        /// <summary>프로젝트 안의 원본 폴더 (Unity 프로젝트 폴더 기준).</summary>
        public const string SourceFolder = "Assets/_Project/Art/Source";
        public const int PixelsPerUnit = 16;
        /// <summary>낱장 그림 최대 크기(작업 규칙 1번: 낱장은 1024px 이하).</summary>
        public const int MaxSpriteSize = 1024;

        /// <summary>지금 폴더에서 위로 올라가며 원본 폴더를 찾는다. Unity에서는 프로젝트 폴더, 자동 검사에서는 bin 폴더에서 시작한다.</summary>
        public static string FindSourceRoot(string startDirectory)
        {
            var dir = new DirectoryInfo(startDirectory);
            while (dir != null)
            {
                var candidate = Path.Combine(dir.FullName, SourceFolder);
                if (Directory.Exists(candidate)) return candidate;
                dir = dir.Parent;
            }
            return null;
        }

        public static List<PixelSprite> LoadAll(string sourceRoot)
        {
            var palette = PixelPalette.Parse(File.ReadAllText(Path.Combine(sourceRoot, "palette.txt")));
            var all = new List<PixelSprite>();
            var files = Directory.GetFiles(sourceRoot, "*.txt", SearchOption.AllDirectories);
            System.Array.Sort(files, System.StringComparer.Ordinal); // PC마다 같은 순서
            foreach (var path in files)
            {
                if (Path.GetFileName(path) == "palette.txt") continue;
                var name = path.Substring(sourceRoot.Length).TrimStart('/', '\\');
                all.AddRange(PixelSheetParser.Parse(File.ReadAllText(path), palette, name));
            }
            return all;
        }

        /// <summary>그림 규칙에 어긋나는 점 목록. 비어 있으면 통과.</summary>
        public static List<string> FindProblems(List<PixelSprite> sprites)
        {
            var problems = new List<string>();
            var keys = new HashSet<string>();
            foreach (var s in sprites)
            {
                if (s.Width > MaxSpriteSize || s.Height > MaxSpriteSize)
                    problems.Add(s.Name + ": 1024px보다 크다");
                foreach (var f in s.Frames)
                {
                    if (!keys.Add(f.Key)) problems.Add(f.Key + ": 같은 키가 두 번 있다");
                    // 접지 검사: 기준점이 맨 아래 줄인 그림은 맨 아래 줄에 색이 있어야 땅에 붙어 보인다 (작업 규칙 10번)
                    if (s.PivotY == 0 && !s.Floats && !RowHasPixel(f, 0, s.Width))
                        problems.Add(f.Key + ": 맨 아래 줄이 비어 공중에 떠 보인다");
                    if (IsEmpty(f)) problems.Add(f.Key + ": 빈 그림");
                }
            }
            return problems;
        }

        private static bool RowHasPixel(PixelFrame f, int textureRow, int width)
        {
            for (int x = 0; x < width; x++)
                if ((f.Pixels[textureRow * width + x] & 0xFF) != 0) return true;
            return false;
        }

        private static bool IsEmpty(PixelFrame f)
        {
            foreach (var p in f.Pixels) if ((p & 0xFF) != 0) return false;
            return true;
        }
    }
}
