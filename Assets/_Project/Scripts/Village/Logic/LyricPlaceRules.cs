// 역할: 공연창에서 가사 자막이 놓이는 칸과, 그 칸을 비켜 주는 키 판 높이. 단위는 공연창 디자인 픽셀(1920×1080).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). StageLyricLine(자막)과 BandSceneHud(키 판)가 부른다. 테스트 LyricPlaceTests.
// 왜: 자막이 맨 위에 있으니 노트를 보는 동안 읽히지 않았다(공연 소감). 노트 가까이 두되 누르는 자리·키 판과는 겹치지 않아야 한다.
using System;

namespace BrambleSong.Logic
{
    public static class LyricPlaceRules
    {
        public const float DesignWidth = 1920;
        /// <summary>키 판 반 높이, 누르는 자리 반 높이.</summary>
        public const float KeyHalf = 29, PadHalf = RhythmRoad.NoteHeight / 2;
        /// <summary>한 줄(16px 글꼴)과 번역까지 두 줄 칸의 높이.</summary>
        public const float OneLine = 46, TwoLines = 80;
        /// <summary>길 옆 자막: 칸 아래 끝(멈추기 안내 위), 화면 끝 여백, 가장 넓은 너비.</summary>
        public const float SideBottom = 1010, SideEdge = 16, SideMaxWidth = 580;
        private const float BottomEdge = 4, BottomWidth = 840, PadsWidth = 744;

        /// <summary>키 판 가운데 높이. shown = 이 곡에서 자막을 보여 주는지, two = 번역까지 두 줄인지. 줄마다 들썩이지 않게 곡 전체로 정한다.</summary>
        public static float KeyY(LyricPlace place, bool shown, bool two)
        {
            if (!shown) return RhythmRoad.KeyY;
            if (place == LyricPlace.Bottom) return two ? 958 : 988;
            if (place == LyricPlace.UnderPads && two) return 1036;
            return RhythmRoad.KeyY;
        }

        /// <summary>맨 아래·누르는 자리 아래 자막 칸의 위 끝, 높이, 너비(가운데는 노트 길 가운데).</summary>
        public static void Strip(LyricPlace place, bool two, out float top, out float height, out float width)
        {
            height = two ? TwoLines : OneLine;
            bool bottom = place == LyricPlace.Bottom;
            width = bottom ? BottomWidth : PadsWidth;
            top = bottom ? RhythmRoad.DesignHeight - BottomEdge - height : (two ? 957 : 942) - height / 2;
        }

        /// <summary>노트 길 오른쪽 옆 칸의 왼쪽 끝과 너비. 높이는 글 줄 수에 따라 위로 늘어난다.</summary>
        public static void Side(int keys, out float left, out float width)
        {
            float edge = DesignWidth / 2 + RhythmRoad.ClearHalf(keys, SideBottom) + 8, right = DesignWidth - SideEdge;
            width = Math.Min(SideMaxWidth, right - edge);
            left = right - width;
        }
    }
}
