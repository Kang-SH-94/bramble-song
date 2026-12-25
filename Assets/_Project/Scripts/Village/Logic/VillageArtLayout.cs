// 역할: 구운 마을 땅 그림(NewArt/village_bg)이 지금 배치 표(VillageLayout)와 맞는지 보는 지문(숫자 하나)과, 울타리 조각 나누기.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). VillageScreen이 울타리 조각을 놓을 때 쓰고, 자동 테스트가 지문을 비교한다.
// 왜: 새 화풍 마을은 길·개울·그림자를 한 장으로 미리 굽는다. 배치만 바꾸고 그림을 다시 굽지 않으면 보이는 길과 막힘이
//     어긋나는데, 눈으로는 놓치기 쉽다. 테스트가 "그림을 다시 구우라"고 알려 준다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class VillageArtLayout
    {
        /// <summary>땅 그림에 들어간 배치(길·개울·연못·광장·울타리·건물 자리·소품·장식)의 지문. 1/100타일까지 본다.</summary>
        public static int Fingerprint(List<DecorItem> decor)
        {
            uint h = 2166136261u;
            Mix(ref h, VillageLayout.PathSamples);
            Mix(ref h, VillageLayout.StreamSamples);
            Mix(ref h, VillageLayout.FenceRuns);
            Mix(ref h, new[] { VillageLayout.PlazaX, VillageLayout.PlazaY, VillageLayout.PlazaRX, VillageLayout.PlazaRY,
                VillageLayout.PondX, VillageLayout.PondY, VillageLayout.PondRX, VillageLayout.PondRY });
            Mix(ref h, VillageLayout.Bridge);
            for (int i = 0; i < VillageLayout.SpotCount; i++) Mix(ref h, VillageLayout.Footprint((VillageSpot)i));
            foreach (var r in VillageLayout.Houses) Mix(ref h, r);
            if (VillageLayout.HasStop) Mix(ref h, VillageLayout.StopFoot);
            foreach (var d in VillageLayout.Props) Mix(ref h, d);
            foreach (var d in decor) Mix(ref h, d);
            foreach (var b in VillageGardens.Beds) Mix(ref h, new[] { b.CenterX, b.CenterY, b.W, b.H, b.Crops.Length });
            foreach (var d in VillageGardens.Plants) Mix(ref h, d);
            Mix(ref h, VillageGardens.Fences);
            return unchecked((int)h);
        }

        /// <summary>울타리 줄 i를 몇 조각(약 1타일)으로 나누는지. 새 그림은 줄마다 조각 그림이 하나씩 있다.</summary>
        public static int FencePieces(int run)
        {
            float dx = VillageLayout.FenceRuns[run * 4 + 2] - VillageLayout.FenceRuns[run * 4];
            float dy = VillageLayout.FenceRuns[run * 4 + 3] - VillageLayout.FenceRuns[run * 4 + 1];
            int n = (int)System.Math.Round(System.Math.Sqrt(dx * dx + dy * dy));
            return n < 1 ? 1 : n;
        }

        private static void Mix(ref uint h, float[] values)
        {
            foreach (float v in values) Mix(ref h, v);
        }

        private static void Mix(ref uint h, TileRect r)
        {
            Mix(ref h, r.X); Mix(ref h, r.Y); Mix(ref h, r.W); Mix(ref h, r.H);
        }

        private static void Mix(ref uint h, DecorItem d)
        {
            Mix(ref h, (float)(int)d.Kind); Mix(ref h, d.X); Mix(ref h, d.Y);
        }

        private static void Mix(ref uint h, float v)
        {
            // FNV-1a: 반올림한 정수 하나씩 섞는다.
            unchecked { h = (h ^ (uint)(int)System.Math.Round(v * 100.0)) * 16777619u; }
        }
    }
}
