// 역할: 공연창 "누운 길"의 원근 계산. 노트가 멀리(위)에서 다가오는 자리·크기, 길과 난간의 폭, 양옆에 남는 자리를 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandRoadArt(길 그림 굽기), BandSceneHud(노트 그리기), 폭풍 공연·보스전 창이 부른다. 테스트 RhythmRoadTests.
// 단위: 화면 높이를 1080으로 본 설계 픽셀. 그리는 쪽이 (화면 높이 / 1080)을 곱한다.
// 왜 규칙 코드인가: 노트가 보이기 시작하는 때(카운트 중 노트 숨기기)와 판정선 자리가 여기서 정해져 테스트로 지켜야 한다.
//     판정은 시각만 보므로 이 파일은 판정에 영향을 주지 않는다.
using System;

namespace BrambleSong.Logic
{
    public static class RhythmRoad
    {
        public const float DesignHeight = 1080;
        /// <summary>길이 한 점으로 모이는 높이(소실점).</summary>
        public const float VanishY = 96;
        public const float JudgeY = 892;
        /// <summary>노트가 나타나는 길 위 끝. 진행 0일 때의 높이다(테스트가 확인).</summary>
        public const float TopY = VanishY + (JudgeY - VanishY) / (1 + Depth);
        /// <summary>멀어질수록 작아지는 정도. 클수록 더 누워 보인다.</summary>
        public const float Depth = 3.4f;
        /// <summary>키 판 가운데 높이.</summary>
        public const float KeyY = 1000;
        /// <summary>난간 폭(판정선 높이에서).</summary>
        public const float RailWidth = 71;
        /// <summary>노트 폭 = 길 한 칸의 이 비율. 누르는 자리도 같은 크기다.</summary>
        public const float NoteFill = 0.84f;
        public const float NoteHeight = 41;
        /// <summary>6·8키에서 두 손 사이 틈(한 칸 너비의 비율).</summary>
        private const float HandGap = 0.25f;

        /// <summary>판정선 높이에서 한 칸 너비. 키가 많으면 좁혀 화면 양옆 라비 자리를 남긴다.</summary>
        public static float LaneWidth(int keys) { return keys <= 4 ? 178 : keys <= 6 ? 136 : 112; }

        /// <summary>진행(0 = 나타남, 1 = 판정선)에서의 크기 비율. 판정선 = 1.</summary>
        public static float Scale(float progress) { return 1f / (1f + Depth * Math.Max(-0.2f, 1f - progress)); }

        public static float YAt(float progress) { return VanishY + (JudgeY - VanishY) * Scale(progress); }

        /// <summary>높이 y에서의 크기 비율(YAt의 반대 방향).</summary>
        public static float ScaleAtY(float y) { return (y - VanishY) / (JudgeY - VanishY); }

        public static float ProgressAtY(float y) { return 1f - (1f / ScaleAtY(y) - 1f) / Depth; }

        /// <summary>
        /// 노트 길 바탕의 진하기(투명도 RoadClearBase일 때). 먼 쪽은 무대가 비치고 가까운 쪽은 진하다.
        /// </summary>
        public static float FloorAlphaAtY(float y)
        {
            float t = (y - TopY) / (DesignHeight - TopY);
            return t < 0.35f ? 0.3f + 0.52f * t / 0.35f : 0.82f + 0.13f * (t - 0.35f) / 0.65f;
        }

        /// <summary>바탕 그림이 구운 그대로 나오는 투명도(%). 이보다 낮으면 어둡게 한 겹 더 깔고, 높으면 바탕을 옅게 한다.</summary>
        public const int RoadClearBase = 60;

        /// <summary>투명도 clear(0~100)에서 바탕 그림을 그리는 진하기(0~1).</summary>
        public static float FloorLayer(int clear)
        {
            return clear <= RoadClearBase ? 1f : Math.Max(0f, (100f - clear) / (100 - RoadClearBase));
        }

        /// <summary>투명도 clear(0~100)에서 바탕 위에 한 겹 더 까는 어두운 판의 진하기(0~1). 0%면 1이라 뒤가 전혀 안 비친다.</summary>
        public static float SolidLayer(int clear)
        {
            return clear >= RoadClearBase ? 0f : Math.Min(1f, 1f - clear / (float)RoadClearBase);
        }

        /// <summary>두 겹을 합친 바탕의 진하기(1 = 뒤가 안 비침).</summary>
        public static float FloorCover(float y, int clear)
        {
            return 1f - (1f - FloorAlphaAtY(y) * FloorLayer(clear)) * (1f - SolidLayer(clear));
        }

        /// <summary>노트 진행. 남은 시간이 다가오는 시간과 같으면 0, 판정 순간이면 1.</summary>
        public static float Progress(double noteTime, double now, double approachSeconds)
        {
            return (float)(1.0 - (noteTime - now) / approachSeconds);
        }

        private static float Gap(int keys) { return BandLaneLayout.TotalGap(keys) > 0 ? HandGap * LaneWidth(keys) : 0; }

        /// <summary>길 가운데에서 난간 안쪽까지(판정선 높이).</summary>
        public static float HalfWidth(int keys) { return (LaneWidth(keys) * keys + Gap(keys)) / 2; }

        /// <summary>길 가운데에서 난간 바깥까지(판정선 높이).</summary>
        public static float OuterHalf(int keys) { return HalfWidth(keys) + RailWidth; }

        /// <summary>칸 가운데가 길 가운데에서 떨어진 거리(판정선 높이, 왼쪽이 음수). 다른 높이에서는 Scale을 곱한다.</summary>
        public static float LaneOffset(int keys, int lane)
        {
            float gap = BandLaneLayout.GapBefore(keys, lane) > 0 ? Gap(keys) : 0;
            return (lane + 0.5f) * LaneWidth(keys) + gap - HalfWidth(keys);
        }

        /// <summary>
        /// 창 아래 끝이 bottomY일 때 길 가운데에서 이만큼 떨어지면 난간과 겹치지 않는다. 길은 아래로 갈수록 넓어지므로 아래 끝만 보면 된다.
        /// </summary>
        public static float ClearHalf(int keys, float bottomY)
        {
            return Math.Max(CrownHalf, OuterHalf(keys) * Math.Max(0, ScaleAtY(bottomY)));
        }

        /// <summary>분위기 조각(하모니 타임에 내리는 잎·별, 옆에서 솟는 꽃)이 길에 다가갈 때 흐려지기 시작하는 거리.</summary>
        public const float BitFade = 50;

        /// <summary>
        /// 분위기 조각의 진하기(0~1). 길과 난간 위에서는 0이라 노트를 가리지 않고, 난간 밖 BitFade 거리부터 온전히 보인다.
        /// fromCenter = 길 가운데에서 떨어진 거리, reach = 조각의 반지름(조각 끝도 길에 걸치지 않게).
        /// </summary>
        public static float SideBitAlpha(int keys, float fromCenter, float y, float reach)
        {
            float edge = OuterHalf(keys) * Math.Max(ScaleAtY(TopY), ScaleAtY(y)); // 길 위 끝보다 위는 위 끝 너비로 본다
            return Math.Max(0, Math.Min(1, (Math.Abs(fromCenter) - edge - reach) / BitFade));
        }

        /// <summary>하모니 타임에 조각이 내리기 시작하는 가로 자리(왼쪽 끝 = 0). 길이 가장 넓은 판정선에서도 난간 밖인 양옆만 쓴다. pick·along은 0~1 난수.</summary>
        public static float SideFallX(int keys, float halfView, float pick, float along)
        {
            float width = Math.Max(40, halfView - OuterHalf(keys) - BitFade); // 좁은 창에서도 끝자락에는 내린다
            return pick < 0.5f ? along * width : halfView * 2 - along * width;
        }

        /// <summary>위쪽 보석 장식의 반 너비와 아래 끝. 노트는 장식 뒤에서 나오므로 아래 끝을 길 위 끝 바로 밑에 둔다: 더 내리면 노트가 늦게 보여 치기 어렵다.</summary>
        public const float CrownHalf = 200;
        public const float CrownBottom = 278;
    }
}
