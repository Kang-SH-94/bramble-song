// 역할: 공연 노트가 내려오는 속도(플레이어 취향 값). 노래의 빠르기·판정·악보와는 상관없고, 노트가 길 위에 보이는 시간만 바꾼다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 무대 창·공연 테스트 메뉴가 고르고, 공연(BandConcert)·화면(BandConcertHud)·악보(BandConcertChart)가 읽는다.
//       EditMode 테스트 BandNoteSpeedTests.
// 왜: 사용자 결정 — 노래의 빠르기는 어떤 곡도 바꾸지 않는다. 빠르기 조절은 노트가 내려오는 속도다(리듬 게임의 "노트 속도").
//     빠르게 하면 노트 사이가 벌어져 읽기 쉽고, 느리게 하면 미리 볼 시간이 길다. 치는 때는 그대로라 기록을 따로 나누지 않는다.
using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    public static class BandNoteSpeed
    {
        /// <summary>보통 속도(%). 노트가 BandCountIn.ApproachSeconds 동안 내려온다. 저장(SaveData.BandNoteSpeed) 기본값.</summary>
        public const int Normal = 100;

        /// <summary>고를 수 있는 속도(%), 느린 것부터.</summary>
        [NoAutoStaticsCleanup] // 바뀌지 않는 표
        public static readonly int[] Steps = { 85, 100, 115, 130, 150, 200, 250, 300 };

        /// <summary>표에 없는 값(잘못된 저장)은 보통으로.</summary>
        public static int Clamp(int percent)
        {
            return Array.IndexOf(Steps, percent) >= 0 ? percent : Normal;
        }

        /// <summary>한 단계 옆 속도. 끝이면 그대로.</summary>
        public static int Next(int percent, int direction)
        {
            int i = Array.IndexOf(Steps, Clamp(percent)) + direction;
            return Steps[Math.Max(0, Math.Min(Steps.Length - 1, i))];
        }

        /// <summary>노트가 길 맨 위에 나타나 판정선까지 내려오는 시간(초).</summary>
        public static double ApproachSeconds(int percent)
        {
            return BandCountIn.ApproachSeconds * 100.0 / Clamp(percent);
        }
    }
}
