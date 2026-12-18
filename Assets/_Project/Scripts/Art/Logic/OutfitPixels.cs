// 역할: 목동 그림을 옷장 색으로 다시 칠한 픽셀을 만든다(엔진 없는 규칙 코드).
// 붙이는 곳: 없음. OutfitSprites(게임)와 테스트가 부른다.
// 왜: 그림 글자 격자(PixelFrame.Rows)에서 옷 글자만 다른 팔레트 색으로 바꾸면 그림을 새로 그리지 않아도
//     모든 동작(대기·걷기·연주·줍기)에 같은 옷 색이 입혀진다. 악기는 다른 글자(Q~X)라 그대로 남는다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class OutfitPixels
    {
        /// <summary>목동 그림 원본(그림 원본 폴더 기준).</summary>
        public const string SourceFile = "Characters/player.txt";

        /// <summary>목동 그림인지(player, player.act). 다른 그림(player로 시작하지 않는 것)은 색을 바꾸지 않는다.</summary>
        public static bool IsPlayerKey(string key)
        {
            return key != null && key.Length >= 6 && key[0] == 'p' && key.StartsWith("player", System.StringComparison.Ordinal)
                && (key.Length == 6 || key[6] == '.');
        }

        /// <summary>
        /// 한 장을 다시 칠한다. map은 글자 → 팔레트 이름(WardrobeRules.ColorMap). 바꾸지 않는 글자는 원래 픽셀을 그대로 쓴다.
        /// 픽셀 순서는 PixelSheetParser와 같다(아래 줄부터).
        /// </summary>
        public static uint[] Recolor(PixelSprite s, PixelFrame f, Dictionary<char, string> map, PixelPalette palette)
        {
            var px = (uint[])f.Pixels.Clone();
            if (map.Count == 0) return px;
            for (int y = 0; y < s.Height; y++)
            {
                int ty = s.Height - 1 - y;
                string row = f.Rows[y];
                for (int x = 0; x < s.Width; x++)
                {
                    string name;
                    if (!map.TryGetValue(row[x], out name)) continue;
                    uint col;
                    if (palette.Colors.TryGetValue(name, out col)) px[ty * s.Width + x] = col;
                }
            }
            return px;
        }
    }
}
