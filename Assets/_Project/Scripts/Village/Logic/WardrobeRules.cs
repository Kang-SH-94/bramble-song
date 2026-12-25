// 역할: 옷장 규칙. 실타래(수집 기록으로만 모으는 꾸밈 재화)로 목동의 모자·목도리·웃옷 색을 사고 입는다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 오두막 창의 "옷장" 탭과 목동 그림 색 바꾸기(OutfitSprites)가 부른다.
// 왜: 수집 기록 보상이 멜·재료로 크게 나가면 마을 성장과 지역 순서가 빨라진다. 꾸밈만 바꾸는 재화로 주면
//     긴 목표의 보람은 남기고 진행 속도는 건드리지 않는다. 참고: 동물의 숲 마일(업적으로만 모이고 꾸미기에 쓰는 재화).
// 색은 그림 원본(Characters/player.txt)의 글자 → 팔레트 이름을 바꿔 칠한다. 모자 띠는 목도리와 같은 글자라 목도리 색을 따라간다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>바꿀 수 있는 부위. 저장에 숫자로 들어가므로 끝에만 더한다(작업 규칙 9번).</summary>
    public enum OutfitPart { Hat = 0, Scarf = 1, Shirt = 2 }

    public static class WardrobeRules
    {
        /// <summary>기능 스위치: 끄면 옷장 탭이 숨고 목동은 기본 색으로 그려진다 (작업 규칙 9번).</summary>
        public const bool Enabled = true;

        public const int PartCount = 3;
        public const int ColorsPerPart = 5;
        /// <summary>옷장 창의 부위 한 줄 높이(논리 픽셀).</summary>
        public const int RowHeight = 66;
        /// <summary>색 하나 값(실타래). 수집 기록 전부가 실타래 20개라 지금은 색 열 개쯤 열 수 있다.</summary>
        public const int Price = 2;

        /// <summary>부위별 그림 글자(어두운 → 밝은). player.txt의 colors 줄과 맞아야 한다(WardrobeRulesTests가 본다).</summary>
        public static readonly string[] Letters = { "jhge", "wmnG", "BzAyx" };

        /// <summary>
        /// 부위·색별 팔레트 이름(Letters와 같은 순서). 0번은 기본 옷(처음부터 가짐).
        /// 팔레트에 있는 색만 쓰고 형광·과한 채도는 넣지 않는다(작업 규칙 10번).
        /// </summary>
        public static readonly string[][][] Ramps =
        {
            new[] // 모자
            {
                new[] { "y0", "y1", "y2", "y3" }, // 밀짚
                new[] { "e1", "e2", "e3", "e4" }, // 갈색 가죽
                new[] { "s1", "s2", "s3", "s4" }, // 회색 펠트
                new[] { "p0", "b0", "b1", "b2" }, // 남색
                new[] { "s3", "s4", "s5", "c1" }, // 흰색
            },
            new[] // 목도리(+모자 띠)
            {
                new[] { "r0", "r1", "r2", "r3" }, // 빨강
                new[] { "b0", "b1", "b2", "b3" }, // 파랑
                new[] { "y0", "y1", "y2", "y3" }, // 노랑
                new[] { "p1", "p2", "p3", "p4" }, // 자두
                new[] { "w0", "w1", "w2", "w3" }, // 청록
            },
            new[] // 웃옷
            {
                new[] { "g0", "g1", "g2", "g3", "g4" }, // 초록
                new[] { "w0", "w1", "w2", "w3", "w4" }, // 청록
                new[] { "p0", "p1", "p2", "p3", "p4" }, // 자두
                new[] { "o0", "o1", "o2", "o3", "o4" }, // 주황
                new[] { "s3", "s4", "s5", "c0", "c1" }, // 크림
            },
        };

        /// <summary>번역표 키 끝말(part.color). 예: wardrobe.color.hat.1</summary>
        public static string NameKey(OutfitPart part, int color)
        {
            return "wardrobe.color." + PartKey(part) + "." + color;
        }

        public static string PartKey(OutfitPart part)
        {
            return part == OutfitPart.Hat ? "hat" : part == OutfitPart.Scarf ? "scarf" : "shirt";
        }

        /// <summary>가진 옷 칸 저장 숫자(부위 × 10 + 색).</summary>
        public static int Code(OutfitPart part, int color) { return (int)part * 10 + color; }

        public static bool Valid(int color) { return color >= 0 && color < ColorsPerPart; }

        /// <summary>지금 입은 색. 저장 값이 틀렸으면(옛 저장·고친 파일) 기본 색으로 본다.</summary>
        public static int Worn(SaveData save, OutfitPart part)
        {
            int c = part == OutfitPart.Hat ? save.OutfitHat : part == OutfitPart.Scarf ? save.OutfitScarf : save.OutfitShirt;
            return Valid(c) && IsOwned(save, part, c) ? c : 0;
        }

        /// <summary>세 부위 모두 기본 색인지. 그렇다면 그림을 새로 칠하지 않고 원래 그림을 쓴다.</summary>
        public static bool IsDefault(SaveData save)
        {
            return !Enabled || save == null
                || (Worn(save, OutfitPart.Hat) == 0 && Worn(save, OutfitPart.Scarf) == 0 && Worn(save, OutfitPart.Shirt) == 0);
        }

        public static bool IsOwned(SaveData save, OutfitPart part, int color)
        {
            if (color == 0) return true;
            return save.OwnedOutfits != null && save.OwnedOutfits.Contains(Code(part, color));
        }

        public static bool CanBuy(SaveData save, OutfitPart part, int color)
        {
            return Valid(color) && !IsOwned(save, part, color) && save.Threads >= Price;
        }

        /// <summary>실타래로 색을 사고 바로 입는다. 못 사면 false.</summary>
        public static bool Buy(SaveData save, OutfitPart part, int color)
        {
            if (!CanBuy(save, part, color)) return false;
            save.Threads -= Price;
            save.OwnedOutfits.Add(Code(part, color));
            SetWorn(save, part, color);
            return true;
        }

        /// <summary>가진 색으로 갈아입는다. 안 가진 색이면 false.</summary>
        public static bool Wear(SaveData save, OutfitPart part, int color)
        {
            if (!Valid(color) || !IsOwned(save, part, color)) return false;
            SetWorn(save, part, color);
            return true;
        }

        private static void SetWorn(SaveData save, OutfitPart part, int color)
        {
            if (part == OutfitPart.Hat) save.OutfitHat = color;
            else if (part == OutfitPart.Scarf) save.OutfitScarf = color;
            else save.OutfitShirt = color;
        }

        /// <summary>
        /// 그림 글자 → 팔레트 이름 바꾸기 표. 기본 색 부위는 넣지 않는다.
        /// hat·scarf·shirt는 색 번호(미리 입혀 보기에서 안 가진 색도 넣을 수 있게 저장과 따로 받는다).
        /// </summary>
        public static void ColorMap(int hat, int scarf, int shirt, Dictionary<char, string> result)
        {
            result.Clear();
            Add(0, hat, result);
            Add(1, scarf, result);
            Add(2, shirt, result);
        }

        private static void Add(int part, int color, Dictionary<char, string> result)
        {
            if (!Valid(color) || color == 0) return;
            var letters = Letters[part];
            var ramp = Ramps[part][color];
            for (int i = 0; i < letters.Length; i++) result[letters[i]] = ramp[i];
        }

        /// <summary>
        /// 옷장이 생기기 전 저장: 이미 받은 수집 기록의 실타래를 한 번만 채워 준다(그때는 멜·재료를 더 많이 받았지만 꾸미기는 막히지 않게).
        /// </summary>
        public static void InitFromProgress(SaveData save)
        {
            if (save.WardrobeVersion >= 1) return;
            save.WardrobeVersion = 1;
            if (save.ClaimedMilestones == null) return;
            foreach (int id in save.ClaimedMilestones)
                foreach (var d in MilestoneRules.All)
                    if ((int)d.Id == id) save.Threads += d.RewardThreads;
        }
    }
}
