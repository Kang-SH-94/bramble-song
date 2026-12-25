// 역할: 새 화풍 목동 그림에서 모자·목도리·웃옷 칸을 색으로 골라 옷장 색으로 바꿔 칠하는 규칙(엔진 없는 코드).
// 붙이는 곳: 없음. OutfitTintSprites가 그림 한 장을 읽어 칸마다 부른다. 검사: OutfitTintTests.
// 왜: 옛 픽셀 목동은 그림 글자로 옷을 찾았지만(OutfitPixels) 새 목동은 색이 이어진 그림이라 글자가 없다. 새 그림은 모자(밀짚색)·목도리(빨강)·
//     웃옷(올리브색)의 색이 머리카락·피부·배낭과 뚜렷이 달라, 색과 몸의 자리로 고르면 모든 방향·걸음에 가면 그림을 따로 만들지 않아도 된다.
using System;

namespace BrambleSong.Logic
{
    /// <summary>그림의 이 자리에 무엇이 있을 수 있는지. 모자는 머리에만, 목도리·웃옷은 몸에만 찾는다(배낭 위 담요·머리카락을 옷으로 잘못 고르지 않게).</summary>
    [Flags]
    public enum OutfitArea { None = 0, Head = 1, Body = 2 }

    public static class OutfitTint
    {
        /// <summary>기능 스위치: 끄면 새 화풍 목동은 옷장 색과 상관없이 기본 옷이다(작업 규칙 9번).</summary>
        public static readonly bool Enabled = true;

        /// <summary>부위별 기본 색(원본 그림에서 잰 값). 옷장 기본 색 견본에도 쓴다.</summary>
        public static readonly byte[][] Base =
        {
            new byte[] { 215, 163, 90 },  // 모자: 밀짚
            new byte[] { 200, 10, 20 },   // 목도리: 빨강
            new byte[] { 120, 110, 62 },  // 웃옷: 올리브 초록
        };

        /// <summary>옷장 색 사다리(WardrobeRules.Ramps, 어두운 → 밝은)에서 옷의 바탕이 되는 단계.</summary>
        public const int RampStep = 2;

        // 서 있는 목동 한 칸에서 머리·몸이 차지하는 높이(위에서부터 비율). 챙은 눈 위까지, 웃옷은 턱 아래부터 무릎 위까지.
        private const float HatBottom = 0.30f, BodyTop = 0.38f, BodyBottom = 0.80f;

        /// <summary>목동 한 사람이 다 들어 있는 그림에서 이 줄(위에서부터 0~1)이 머리인지 몸인지.</summary>
        public static OutfitArea AreaOfRow(float fromTop)
        {
            if (fromTop < HatBottom) return OutfitArea.Head;
            return fromTop > BodyTop && fromTop < BodyBottom ? OutfitArea.Body : OutfitArea.None;
        }

        /// <summary>뼈대 그림판의 머리 부위에서 모자가 차지하는 줄 수(위에서부터). 그 아래 땋은 머리는 칠하지 않는다.</summary>
        public const int RigHatRows = 48;

        /// <summary>뼈대 부위(ShepherdRigTable 이름)가 머리인지 몸인지. 팔·다리·배낭·눈꺼풀은 옷 색이 없다.</summary>
        public static OutfitArea AreaOfPart(string rigPart)
        {
            return rigPart == "head" ? OutfitArea.Head : rigPart == "body" ? OutfitArea.Body : OutfitArea.None;
        }

        /// <summary>이 색이 어느 부위인지(OutfitPart 숫자), 아니면 -1.</summary>
        public static int PartOf(byte r, byte g, byte b, OutfitArea area)
        {
            int max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
            if (max < 40 || max == min) return -1; // 테(짙은 갈색)와 회색은 그대로
            float sat = (max - min) / (float)max;
            float hue = max == r ? 60f * (g - b) / (max - min) : max == g ? 60f * (2f + (b - r) / (float)(max - min)) : 60f * (4f + (r - g) / (float)(max - min));
            if (hue < 0f) hue += 360f;
            // 그늘진 머리카락은 밀짚 그늘과 색이 가까워진다: 어두울수록 더 노란 색만 모자로 본다
            if ((area & OutfitArea.Head) != 0 && max >= 78 && hue > (max < 130 ? 36f : 27f) && hue < 50f && sat > 0.36f) return (int)OutfitPart.Hat;
            if ((area & OutfitArea.Body) != 0)
            {
                // 목도리 가장자리는 피부·웃옷·햇빛과 섞여 덜 진하고 조금 노랗다. 빼면 색을 바꿔도 빨간 테가 남는다(배낭 가죽은 색상 15도 이상이라 안 걸린다)
                if ((hue > 335f || hue < 13.5f) && sat > 0.56f) return (int)OutfitPart.Scarf;
                if (hue > 41f && hue < 82f && sat > 0.40f && max < 165) return (int)OutfitPart.Shirt;
            }
            return -1;
        }

        /// <summary>
        /// 한 칸을 새 색으로. 밝기는 원래 그림의 명암을 그대로 따라간다(햇빛·주름이 남는다).
        /// </summary>
        public static void Paint(int part, byte[] target, ref byte r, ref byte g, ref byte b)
        {
            var from = Base[part];
            float shade = Math.Max(r, Math.Max(g, b)) / (float)Math.Max(from[0], Math.Max(from[1], from[2]));
            if (shade > 1.2f) shade = 1.2f;
            r = Clip(target[0] * shade);
            g = Clip(target[1] * shade);
            b = Clip(target[2] * shade);
        }

        private static byte Clip(float v) { return v >= 255f ? (byte)255 : (byte)(v + 0.5f); }
    }
}
