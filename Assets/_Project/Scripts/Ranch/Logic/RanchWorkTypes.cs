// 역할: 목장 일(라비가 작업대에서 부품을 만드는 것)에 쓰는 이름표(enum)와 저장 칸.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 규칙은 RanchWorkRules, 적성 표는 WorkAptitudeRules.
// 왜: 사용자 결정(12-21) — 팰월드처럼 "필요 → 건축 → 목장 라비 조합". 저장에 들어가는 enum이라 끝에만 더하고 숫자를 직접 적는다(작업 규칙 9번).
using System;

namespace BrambleSong.Logic
{
    /// <summary>라비가 잘하는 일. 종마다 1~2가지, ★1~3으로 고정(자라지 않음).</summary>
    public enum WorkKind { None = 0, Wood = 1, Weave = 2, Stone = 3, Farm = 4, Carry = 5, Song = 6 }

    /// <summary>
    /// 목장 작업대. 앞 여섯은 재료를 부품으로 바꾸고, 나르기 자리·노래 자리는 둘레를 돕는다.
    /// 부품 칸은 재료(CraftMaterial)와 따로 둔다: 재료 목록을 도는 화면(마을 위 줄·나들이 결과 등)이 많아 섞으면 모두 고쳐야 한다.
    /// </summary>
    public enum StationKind { Saw = 0, Garden = 1, Weaver = 2, StoneBench = 3, Spinner = 4, Tuner = 5, CarryPost = 6, SongPerch = 7 }

    /// <summary>작업대가 만드는 부품. 건물 2단계부터·악기·라비 먹이에 쓴다.</summary>
    public enum RanchPart { Plank = 0, ReedCord = 1, ResoStone = 2, LabiFood = 3, Yarn = 4, TunedCrystal = 5 }

    /// <summary>지어 둔 작업대 하나(저장 칸). Slot = 목장 안 정해진 자리 번호.</summary>
    [Serializable]
    public sealed class RanchStation
    {
        public int Kind;
        public int Slot;
        /// <summary>맡은 라비 Id. 0이면 빈 작업대.</summary>
        public int WorkerId;
        /// <summary>일한 점수(RanchWorkRules.PointsPerCraft가 모이면 한 번 만든다).</summary>
        public int Progress;
        /// <summary>작업대 옆에 쌓인 부품(나르기 라비가 없으면 여기 쌓이고, 가득 차면 멈춘다).</summary>
        public int Stock;
    }
}
