// 역할: 공연 결과 창 왼쪽 칸에 악단이 서는 자리. 세 단 계단에 나누어 세워 라비가 많아도 칸 밖으로 나가거나 서로 겹치지 않게 한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandResultWindow가 부른다. 테스트 BandResultRulesTests.
// 왜: 한 줄로 세우니 여섯이면 끝의 라비가 칸 밖으로 나가고 서로 많이 겹쳤다(공연 소감).
using System;

namespace BrambleSong.Logic
{
    public static class BandResultStage
    {
        /// <summary>맨 앞(아래) 단의 발 높이(칸 높이의 비율).</summary>
        public const float FrontFloor = 0.9f;
        /// <summary>라비 그림과 목동 그림의 가로/세로.</summary>
        public const float LabiAspect = 320f / 256f, ShepherdAspect = 400f / 520f;
        /// <summary>뛰어도 윗단에 닿지 않게 단 높이에서 비우는 몫.</summary>
        private const float HeadRoom = 0.94f;
        private const float Margin = 0.02f;

        /// <summary>단 수. 뒤에서부터: 목동 + 라비 둘 / 라비 둘 / 나머지.</summary>
        public static int Rows(int labis) { return labis <= 2 ? 1 : labis <= 4 ? 2 : 3; }

        /// <summary>단 사이 높이이자 한 명이 쓸 수 있는 높이. 라비가 적으면 크게 세운다.</summary>
        public static float RiseOf(int labis) { int rows = Rows(labis); return rows == 1 ? 0.42f : rows == 2 ? 0.37f : 0.285f; }

        /// <summary>뒤에서 row번째 단의 발 높이(칸 높이의 비율).</summary>
        public static float FloorOf(int row, int labis) { return FrontFloor - (Rows(labis) - 1 - row) * RiseOf(labis); }

        /// <summary>
        /// 자리. figure 0 = 목동(맨 뒤 가운데), 1부터 라비. aspect = 칸의 가로/세로.
        /// x = 가운데(칸 너비의 비율), floor = 발 높이, width·height = 그림 크기(칸 너비·높이의 비율).
        /// </summary>
        public static void Place(int figure, int labis, float aspect, out int row, out float x, out float width, out float height)
        {
            // 첫 라비(1번)를 맨 앞에: 뒷단부터 차례로 채우되 번호는 뒤에서부터 센다.
            int rows = Rows(labis), order = figure == 0 ? 0 : labis - figure; // 0 = 가장 뒤
            float shepherd = RiseOf(labis) * HeadRoom / aspect * ShepherdAspect;
            height = RiseOf(labis) * HeadRoom;
            if (figure == 0)
            {
                row = 0;
                x = 0.5f;
                width = shepherd;
                return;
            }
            row = Math.Min(rows - 1, order / 2);
            int inRow = row == rows - 1 ? labis - row * 2 : 2, slot = order - row * 2;
            float room = row == 0 ? (1 - 2 * Margin - shepherd) / 2 : (1 - 2 * Margin) / inRow;
            width = Math.Min(room, height / aspect * LabiAspect);
            height = width * aspect / LabiAspect;
            if (row == 0) x = inRow == 1 ? 0.5f - (shepherd + width) / 2 : 0.5f + (slot == 0 ? -1 : 1) * (shepherd + room) / 2;
            else x = 0.5f + (slot - (inRow - 1) / 2f) * Math.Min(room, width * 1.05f);
        }
    }
}
