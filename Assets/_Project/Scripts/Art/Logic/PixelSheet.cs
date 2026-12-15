// 역할: 그림 원본(글자 격자 .txt)을 읽어 픽셀 색 배열로 바꾸는 규칙 코드.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 에디터 메뉴(PixelArtBuilder)가 이 결과로 PNG를 만들고, 테스트가 원본을 검사한다.
//
// 원본 형식 (한 줄에 하나, # 뒤는 설명):
//   colors o=e0 b=o2 ...    글자 → 팔레트 이름. 파일 맨 위에 둔다. '.'은 항상 투명.
//   sprite monster.fox      새 그림 시작. 이름은 그림 키의 앞부분.
//   size 23 15              가로 세로 픽셀.
//   pivot 11 0              기준점(왼쪽에서, 아래에서 픽셀). 캐릭터·소품은 발밑, 타일은 가운데.
//   fps idle 2 walk 8       동작별 초당 장 수.
//   variant b=y2 d=y1       변종: 글자 색을 바꾼 그림을 키 ".variant"로 하나 더 만든다.
//   float                   공중에 뜬 그림(박쥐 등): 맨 아래 줄이 비어도 된다.
//   frame walk              다음 size 세로 줄 수만큼이 한 장. "-"는 키 그대로, 그 밖은 키.동작.번호.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace BrambleSong.Logic
{
    /// <summary>원본 형식이 틀렸을 때. 파일 이름과 줄 번호를 알려 준다.</summary>
    public sealed class PixelSheetException : Exception
    {
        public PixelSheetException(string source, int line, string message)
            : base(source + " " + line + "번 줄: " + message) { }
    }

    /// <summary>마스터 팔레트: 모든 그림이 이 색만 쓴다. 색은 0xRRGGBBAA.</summary>
    public sealed class PixelPalette
    {
        private readonly Dictionary<string, uint> colors = new Dictionary<string, uint>();

        public IReadOnlyDictionary<string, uint> Colors { get { return colors; } }

        public static PixelPalette Parse(string text)
        {
            var p = new PixelPalette();
            var lines = SplitLines(text);
            for (int i = 0; i < lines.Length; i++)
            {
                var line = StripComment(lines[i]);
                if (line.Length == 0) continue;
                var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 2) throw new PixelSheetException("palette", i + 1, "\"이름 #색\" 꼴이어야 한다");
                p.colors[parts[0]] = ParseHex(parts[1], "palette", i + 1);
            }
            return p;
        }

        internal static uint ParseHex(string hex, string source, int line)
        {
            if (!hex.StartsWith("#") || (hex.Length != 7 && hex.Length != 9))
                throw new PixelSheetException(source, line, "색은 #RRGGBB 또는 #RRGGBBAA: " + hex);
            uint v;
            if (!uint.TryParse(hex.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v))
                throw new PixelSheetException(source, line, "색 글자가 틀렸다: " + hex);
            return hex.Length == 7 ? (v << 8) | 0xFF : v;
        }

        internal static string[] SplitLines(string text)
        {
            return text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        }

        internal static string StripComment(string line)
        {
            int c = line.IndexOf('#');
            // 색 값(#RRGGBB) 안의 #은 설명이 아니다: 줄 맨 앞이거나 앞이 공백인 "# "만 설명으로 본다
            if (c == 0 || (c > 0 && c + 1 < line.Length && line[c + 1] == ' ')) line = line.Substring(0, c);
            return line.Trim();
        }
    }

    /// <summary>그림 한 장. Pixels는 Unity 텍스처 순서(아래 줄부터, 왼쪽부터)의 0xRRGGBBAA.</summary>
    public sealed class PixelFrame
    {
        public string Key;
        public string Animation;
        public int Index;
        public uint[] Pixels;
        /// <summary>원래 글자 격자(위 줄부터). 변종 색 바꾸기와 검사에 쓴다.</summary>
        public string[] Rows;
    }

    public sealed class PixelSprite
    {
        public string Name;
        public int Width;
        public int Height;
        public int PivotX;
        public int PivotY;
        public bool Floats;
        public bool IsVariant;
        /// <summary>그림 해상도 배율(res 줄). 1 = 기본 16 PPU, 2 = 두 배로 세밀하게 그린 그림(32 PPU). 세계 속 크기는 같다.</summary>
        public int Res = 1;
        /// <summary>이 그림의 유닛당 픽셀. 해상도 배율만큼 늘려 세계 속 크기를 지킨다.</summary>
        public int PixelsPerUnit { get { return PixelArtSources.PixelsPerUnit * Res; } }
        public readonly Dictionary<string, float> Fps = new Dictionary<string, float>();
        public readonly List<PixelFrame> Frames = new List<PixelFrame>();

        /// <summary>그 동작의 장 수. 없으면 0.</summary>
        public int CountOf(string animation)
        {
            int n = 0;
            foreach (var f in Frames) if (f.Animation == animation) n++;
            return n;
        }
    }

    public static class PixelSheetParser
    {
        public static List<PixelSprite> Parse(string text, PixelPalette palette, string sourceName)
        {
            var result = new List<PixelSprite>();
            var charColors = new Dictionary<char, uint>();
            var lines = PixelPalette.SplitLines(text);
            PixelSprite cur = null;
            Dictionary<char, string> variant = null;
            var frameRows = new List<string>();
            string frameAnim = null;
            int frameLine = 0;

            Action finishFrame = () =>
            {
                if (frameAnim == null) return;
                if (frameRows.Count != cur.Height)
                    throw new PixelSheetException(sourceName, frameLine, cur.Name + " 프레임 줄 수 " + frameRows.Count + " ≠ 세로 " + cur.Height);
                cur.Frames.Add(BuildFrame(cur, frameAnim, frameRows, charColors, sourceName, frameLine));
                frameRows.Clear();
                frameAnim = null;
            };
            Action finishSprite = () =>
            {
                if (cur == null) return;
                finishFrame();
                if (cur.Frames.Count == 0) throw new PixelSheetException(sourceName, frameLine, cur.Name + "에 프레임이 없다");
                result.Add(cur);
                if (variant != null) result.Add(MakeVariant(cur, variant, palette, sourceName));
                cur = null;
                variant = null;
            };

            for (int i = 0; i < lines.Length; i++)
            {
                int lineNo = i + 1;
                // 프레임 줄은 설명을 허용하지 않는다(그림 글자 그대로)
                if (frameAnim != null && frameRows.Count < cur.Height)
                {
                    var row = lines[i].Trim();
                    if (row.Length != cur.Width)
                        throw new PixelSheetException(sourceName, lineNo, cur.Name + " 줄 너비 " + row.Length + " ≠ 가로 " + cur.Width);
                    frameRows.Add(row);
                    continue;
                }
                var line = PixelPalette.StripComment(lines[i]);
                if (line.Length == 0) continue;
                var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                switch (parts[0])
                {
                    case "colors":
                        for (int p = 1; p < parts.Length; p++)
                        {
                            var kv = SplitPair(parts[p], sourceName, lineNo);
                            charColors[kv.Key] = Lookup(palette, kv.Value, sourceName, lineNo);
                        }
                        break;
                    case "sprite":
                        finishSprite();
                        if (parts.Length != 2) throw new PixelSheetException(sourceName, lineNo, "sprite 다음에 이름 하나");
                        cur = new PixelSprite { Name = parts[1] };
                        break;
                    case "size":
                        Need(cur, sourceName, lineNo);
                        cur.Width = Int(parts, 1, sourceName, lineNo);
                        cur.Height = Int(parts, 2, sourceName, lineNo);
                        cur.PivotX = cur.Width / 2;
                        break;
                    case "pivot":
                        Need(cur, sourceName, lineNo);
                        cur.PivotX = Int(parts, 1, sourceName, lineNo);
                        cur.PivotY = Int(parts, 2, sourceName, lineNo);
                        break;
                    case "fps":
                        Need(cur, sourceName, lineNo);
                        for (int p = 1; p + 1 < parts.Length; p += 2)
                            cur.Fps[parts[p]] = float.Parse(parts[p + 1], CultureInfo.InvariantCulture);
                        break;
                    case "variant":
                        Need(cur, sourceName, lineNo);
                        variant = new Dictionary<char, string>();
                        for (int p = 1; p < parts.Length; p++)
                        {
                            var kv = SplitPair(parts[p], sourceName, lineNo);
                            Lookup(palette, kv.Value, sourceName, lineNo);
                            variant[kv.Key] = kv.Value;
                        }
                        break;
                    case "res":
                        // 두 배 해상도 그림: 칸은 두 배지만 세계 속 크기는 같게(유닛당 픽셀도 두 배)
                        Need(cur, sourceName, lineNo);
                        cur.Res = Int(parts, 1, sourceName, lineNo);
                        if (cur.Res < 1 || cur.Res > 4) throw new PixelSheetException(sourceName, lineNo, "res는 1~4");
                        break;
                    case "float":
                        Need(cur, sourceName, lineNo);
                        cur.Floats = true;
                        break;
                    case "frame":
                        Need(cur, sourceName, lineNo);
                        if (cur.Width <= 0 || cur.Height <= 0) throw new PixelSheetException(sourceName, lineNo, "frame 앞에 size가 있어야 한다");
                        finishFrame();
                        frameAnim = parts.Length > 1 ? parts[1] : "-";
                        frameLine = lineNo;
                        break;
                    default:
                        throw new PixelSheetException(sourceName, lineNo, "모르는 줄: " + parts[0]);
                }
            }
            finishSprite();
            return result;
        }

        private static PixelFrame BuildFrame(PixelSprite s, string anim, List<string> rows, Dictionary<char, uint> colors, string src, int line)
        {
            var px = new uint[s.Width * s.Height];
            for (int y = 0; y < s.Height; y++)
            {
                // 글자 격자는 위 줄부터, Unity 텍스처는 아래 줄부터라 뒤집는다
                int ty = s.Height - 1 - y;
                for (int x = 0; x < s.Width; x++)
                {
                    char c = rows[y][x];
                    if (c == '.') continue;
                    uint col;
                    if (!colors.TryGetValue(c, out col))
                        throw new PixelSheetException(src, line + 1 + y, s.Name + ": colors에 없는 글자 '" + c + "'");
                    px[ty * s.Width + x] = col;
                }
            }
            int index = s.CountOf(anim);
            return new PixelFrame
            {
                Animation = anim,
                Index = index,
                Key = anim == "-" ? s.Name : s.Name + "." + anim + "." + index,
                Pixels = px,
                Rows = rows.ToArray(),
            };
        }

        private static PixelSprite MakeVariant(PixelSprite src, Dictionary<char, string> map, PixelPalette palette, string source)
        {
            var v = new PixelSprite
            {
                Name = src.Name + ".variant",
                Width = src.Width,
                Height = src.Height,
                PivotX = src.PivotX,
                PivotY = src.PivotY,
                Floats = src.Floats,
                IsVariant = true,
                Res = src.Res,
            };
            foreach (var kv in src.Fps) v.Fps[kv.Key] = kv.Value;
            foreach (var f in src.Frames)
            {
                var px = (uint[])f.Pixels.Clone();
                var rows = f.Rows;
                for (int y = 0; y < src.Height; y++)
                {
                    int ty = src.Height - 1 - y;
                    for (int x = 0; x < src.Width; x++)
                    {
                        string name;
                        if (map.TryGetValue(rows[y][x], out name)) px[ty * src.Width + x] = palette.Colors[name];
                    }
                }
                v.Frames.Add(new PixelFrame
                {
                    Animation = f.Animation,
                    Index = f.Index,
                    Key = f.Animation == "-" ? v.Name : v.Name + "." + f.Animation + "." + f.Index,
                    Pixels = px,
                    Rows = rows,
                });
            }
            return v;
        }

        private static KeyValuePair<char, string> SplitPair(string s, string src, int line)
        {
            if (s.Length < 3 || s[1] != '=') throw new PixelSheetException(src, line, "\"글자=팔레트이름\" 꼴이어야 한다: " + s);
            if (s[0] == '.') throw new PixelSheetException(src, line, "'.'은 투명이라 색을 줄 수 없다");
            return new KeyValuePair<char, string>(s[0], s.Substring(2));
        }

        private static uint Lookup(PixelPalette palette, string name, string src, int line)
        {
            uint c;
            if (!palette.Colors.TryGetValue(name, out c)) throw new PixelSheetException(src, line, "팔레트에 없는 색 이름: " + name);
            return c;
        }

        private static int Int(string[] parts, int i, string src, int line)
        {
            int v;
            if (parts.Length <= i || !int.TryParse(parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out v))
                throw new PixelSheetException(src, line, parts[0] + " 숫자가 틀렸다");
            return v;
        }

        private static void Need(PixelSprite cur, string src, int line)
        {
            if (cur == null) throw new PixelSheetException(src, line, "sprite 줄이 먼저 와야 한다");
        }
    }
}
