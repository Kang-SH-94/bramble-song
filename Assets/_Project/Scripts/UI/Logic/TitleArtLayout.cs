// 역할: 타이틀 로고 그림의 자리 표(layout_<언어>.txt)를 읽는다(엔진 없는 규칙 코드).
// 붙이는 곳: 없음. UI/TitleLogo.cs가 읽은 글을 넘긴다. 표는 tools/title/build_title_art.py가 만든다. EditMode 테스트 TitleArtLayoutTests.
// 좌표: 아틀라스 칸은 그림 픽셀(왼쪽 위 기준), 놓을 자리는 설계 화면 960×540(타이틀 배경 그림 480×270의 2배) 좌표.
using System.Collections.Generic;
using System.Globalization;

namespace BrambleSong.Logic
{
    /// <summary>아틀라스 칸(그림 픽셀, 왼쪽 위 기준).</summary>
    public struct AtlasRect
    {
        public int X, Y, W, H;
        public AtlasRect(int x, int y, int w, int h) { X = x; Y = y; W = w; H = h; }
    }

    public enum TitleSubKind
    {
        Lyric = 0, // 부제 글(크림색)
        Name = 1,  // 룰라비스트 중 흐린 조각
        Gold = 2,  // 룰라비스트 속 '라비': 흐림 → 금빛
    }

    /// <summary>그림 한 조각: 아틀라스 칸 + 설계 화면의 가운데 자리. Gold 부제는 금빛 그림 칸(Lit)이 하나 더 있다.</summary>
    public struct TitlePiece
    {
        public AtlasRect Rect, Lit;
        public float X, Y;
        public TitleSubKind Kind;
    }

    public sealed class TitleArtLayout
    {
        public int CanvasW = 960, CanvasH = 540, ArtScale = 2;
        public AtlasRect Ribbon, Note, Dot, Ring;
        /// <summary>리본 그림의 설계 화면 왼쪽 위.</summary>
        public float RibbonX, RibbonY;
        public readonly List<TitlePiece> Front = new List<TitlePiece>();
        public readonly List<TitlePiece> Back = new List<TitlePiece>();
        public readonly List<TitlePiece> Subtitle = new List<TitlePiece>();
        public float CurlFromX, CurlFromY, CurlToX, CurlToY;
        /// <summary>합주하는 라비 자리와 소리 색(0~255).</summary>
        public readonly List<float[]> Voices = new List<float[]>();

        public bool IsValid { get { return Ribbon.W > 0 && Note.W > 0 && Front.Count > 0 && Back.Count > 0 && Subtitle.Count > 0; } }

        /// <summary>표 글을 읽는다. 모르는 줄·깨진 줄은 건너뛴다(그 조각만 안 보이고 게임은 멈추지 않게).</summary>
        public static TitleArtLayout Parse(string text)
        {
            var layout = new TitleArtLayout();
            if (string.IsNullOrEmpty(text)) return layout;
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#') continue;
                var c = line.Split('\t');
                try
                {
                    switch (c[0])
                    {
                        case "canvas":
                            layout.CanvasW = I(c[1]); layout.CanvasH = I(c[2]); layout.ArtScale = I(c[3]);
                            break;
                        case "ribbon":
                            layout.Ribbon = R(c, 1); layout.RibbonX = F(c[5]); layout.RibbonY = F(c[6]);
                            break;
                        case "img":
                            var r = R(c, 2);
                            if (c[1] == "note") layout.Note = r;
                            else if (c[1] == "dot") layout.Dot = r;
                            else if (c[1] == "ring") layout.Ring = r;
                            break;
                        case "front":
                        case "back":
                            var p = new TitlePiece { Rect = R(c, 2), X = F(c[6]), Y = F(c[7]) };
                            (c[0] == "front" ? layout.Front : layout.Back).Add(p);
                            break;
                        case "sub":
                            var kind = c[2] == "gold" ? TitleSubKind.Gold : c[2] == "name" ? TitleSubKind.Name : TitleSubKind.Lyric;
                            var s = new TitlePiece { Rect = R(c, 3), X = F(c[7]), Y = F(c[8]), Kind = kind };
                            if (kind == TitleSubKind.Gold) s.Lit = R(c, 9);
                            layout.Subtitle.Add(s);
                            break;
                        case "curl":
                            layout.CurlFromX = F(c[1]); layout.CurlFromY = F(c[2]); layout.CurlToX = F(c[3]); layout.CurlToY = F(c[4]);
                            break;
                        case "voice":
                            layout.Voices.Add(new[] { F(c[2]), F(c[3]), F(c[4]), F(c[5]), F(c[6]) });
                            break;
                    }
                }
                catch (System.FormatException) { }
                catch (System.IndexOutOfRangeException) { }
            }
            return layout;
        }

        private static AtlasRect R(string[] c, int at) { return new AtlasRect(I(c[at]), I(c[at + 1]), I(c[at + 2]), I(c[at + 3])); }
        private static int I(string s) { return int.Parse(s, CultureInfo.InvariantCulture); }
        // 소수점은 늘 '.'(문화권 설정이 ','인 PC에서도 같은 값으로 읽히게)
        private static float F(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
    }
}
