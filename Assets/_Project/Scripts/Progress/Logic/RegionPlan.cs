// 역할: 지역 8곳(지금 넷 + 새 지역 바람·전기·바다·별) 진행 계획 표. 지역마다 열리는 레벨, 등급별 라비 수(모두 104종),
//       구역별 추천 레벨, 이른 지역에 사는 높은 등급 라비가 나오기 시작하는 레벨, 지역별 채집 덤, 건물 4·5단계 값을 한곳에 적는다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 새 지역·새 종·건물 4·5단계를 넣을 때 이 표를 읽어 숫자를 맞춘다.
// 왜: 라비 100종·지역 8곳·넓은 맵으로 커지면서 숫자가 여러 스레드에 흩어지면 진행 속도가 또 어긋난다(12-17 재화 개편).
//     레벨 곡선·테이밍 경험치·벌이 배율은 ShepherdLevelRules, 지금 건물 1~3단계 값은 BuildingRules에 있다.
// 지금 게임 코드가 읽는 값: 없음(계획 표). 표를 실제 규칙에 잇는 것은 지역·종을 넣는 작업에서 한다. 테스트가 표끼리 맞는지 지킨다.
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>지역 하나의 계획.</summary>
    public struct RegionPlanRow
    {
        /// <summary>지역 번호(0~7). 0~3은 지금 HabitatId(빈터·샘가·늪·동굴)와 같은 숫자.</summary>
        public int Index;
        /// <summary>속성(기획서 속성 표의 키): grass·water·moss·earth·wind·electric·sea·star.</summary>
        public string Element;
        /// <summary>등급 ★1~★6별 라비 수 (길이 6). 다른 지역에 손님으로 나오는 종은 사는 지역 한 곳에만 센다.</summary>
        public int[] GradeCounts;

        public RegionPlanRow(int index, string element, params int[] gradeCounts)
        {
            Index = index; Element = element; GradeCounts = gradeCounts;
        }

        public int Total
        {
            get { int t = 0; for (int i = 0; i < GradeCounts.Length; i++) t += GradeCounts[i]; return t; }
        }
    }

    /// <summary>건물 4·5단계 값(계획). 재료는 지역 새 재료 키(아직 CraftMaterial에 없음)와 양.</summary>
    public struct TierPlan
    {
        public int Coins;
        public string RegionMaterial;
        public int RegionMaterialAmount;
        /// <summary>노래 결정(목장 재료) 양.</summary>
        public int Crystals;
        public TierPlan(int coins, string regionMaterial, int amount, int crystals)
        {
            Coins = coins; RegionMaterial = regionMaterial; RegionMaterialAmount = amount; Crystals = crystals;
        }
    }

    public static class RegionPlan
    {
        public const int RegionCount = 8;
        public const int ZonesPerRegion = 3;
        public const int GradeCount = 6;

        /// <summary>
        /// 등급별 종 수 목표(초기 출시 104종): ★1 22, ★2 24, ★3 22, ★4 16, ★5 12, ★6 8.
        /// 우두머리(보스) 라비는 따로 센다.
        /// </summary>
        public static readonly int[] GradeTargets = { 22, 24, 22, 16, 12, 8 };

        /// <summary>
        /// 지역별 등급 수. 앞 네 곳은 지금 31종(★4·★5 드문 라비·사나운 라비 포함)을 그대로 두고 ★1~3을 채운다.
        /// 뒤 네 곳은 지역마다 13종, 뒤로 갈수록 높은 등급이 많고 ★6은 6번째 지역부터(★6 추천 레벨 11).
        /// 뒤 지역에도 ★1·2를 조금 두어 새 지역에 가자마자 막히지 않게 한다.
        /// </summary>
        [NoAutoStaticsCleanup] // 한 번 만들면 바뀌지 않는 표라 빠른 Play(도메인 다시 읽기 끔)에서 남아도 된다
        public static readonly RegionPlanRow[] Regions =
        {
            //                                   ★1 ★2 ★3 ★4 ★5 ★6
            new RegionPlanRow(0, "grass",     6, 3, 2, 1, 2, 0), // 숲속 빈터 Lv1 (14)
            new RegionPlanRow(1, "water",     5, 4, 2, 1, 1, 0), // 샘가 Lv3 (13)
            new RegionPlanRow(2, "moss",      4, 4, 3, 1, 2, 0), // 늪 Lv5 (14) ★3 하나는 지지직(12-29, 전기)으로 송신탑 고원에서 옮겨 왔다
            new RegionPlanRow(3, "earth",     3, 3, 3, 3, 1, 0), // 동굴 Lv7 (13) ★4 하나는 메아리꼬마(12-28)로 바람 언덕에서 옮겨 왔다
            new RegionPlanRow(4, "wind",      2, 3, 4, 2, 1, 0), // 바람 언덕 풍차밭 Lv9 (12)
            new RegionPlanRow(5, "electric",  1, 3, 2, 3, 1, 2), // 눈 덮인 송신탑 고원 Lv11 (12)
            new RegionPlanRow(6, "sea",       1, 2, 3, 3, 2, 2), // 노을 해안 등대 Lv13 (13)
            new RegionPlanRow(7, "star",      0, 2, 3, 2, 2, 4), // 별빛 천문대 숲 Lv15 (13)
        };

        /// <summary>지역이 열리는 목동 레벨(ShepherdLevelRules.RegionLevels와 같다).</summary>
        public static int UnlockLevel(int region)
        {
            return ShepherdLevelRules.RegionLevels[Clamp(region, 0, RegionCount - 1)];
        }

        /// <summary>
        /// 구역(0·1·2)의 추천 레벨: 1구역 = 지역 열림 레벨, 2구역 +1, 3구역 +2(= 다음 지역 열림 레벨).
        /// 3구역은 다음 지역과 겹치게 해서, 앞 지역 깊은 곳과 새 지역 입구가 비슷한 어려움이 된다.
        /// </summary>
        public static int ZoneLevel(int region, int zone)
        {
            int l = UnlockLevel(region) + Clamp(zone, 0, ZonesPerRegion - 1);
            return l > ShepherdLevelRules.MaxLevel ? ShepherdLevelRules.MaxLevel : l;
        }

        /// <summary>
        /// 그 구역에 주로 나오는 등급 범위. 지역의 등급들을 낮은 것부터 셋으로 나눠 1구역 낮은 등급, 3구역 높은 등급.
        /// (예: 빈터 1구역 ★1~2, 3구역 ★3~5) 숨은 라비·흔적 라비 고르기의 가중치 기준이 된다.
        /// </summary>
        public static void ZoneGrades(int region, int zone, out int minGrade, out int maxGrade)
        {
            var counts = Regions[Clamp(region, 0, RegionCount - 1)].GradeCounts;
            int total = 0;
            for (int i = 0; i < GradeCount; i++) total += counts[i];
            int z = Clamp(zone, 0, ZonesPerRegion - 1);
            // 구역마다 종 수의 1/3씩 (앞 구역부터) 낮은 등급부터 채운다.
            int from = total * z / ZonesPerRegion, to = total * (z + 1) / ZonesPerRegion - 1;
            minGrade = GradeAt(counts, from);
            maxGrade = GradeAt(counts, to < from ? from : to);
        }

        /// <summary>
        /// 이른 지역에 사는 높은 등급 라비(빈터 ★4 달빛토끼·★5 노래새 같은 것)가 나오기 시작하는 목동 레벨.
        /// 지역 열림 레벨과 그 등급 추천 레벨(ShepherdLevelRules.RecommendedLevel) 중 높은 것. 다시 찾아갈 이유가 된다.
        /// (지금 사나운 라비는 FierceGateRules가 빈터·샘가 Lv5로 따로 막는다. 이 규칙을 실제로 쓸지는 사용자 확인 뒤.)
        /// </summary>
        public static int AppearLevel(int region, int grade)
        {
            int r = UnlockLevel(region);
            int g = ShepherdLevelRules.RecommendedLevel(grade);
            return r > g ? r : g;
        }

        /// <summary>
        /// 지역마다 덤불 재료 덤(개). 뒤 지역은 건물 4·5단계 재료를 모아야 해서 덤불 하나에 1개를 더 준다.
        /// 맵을 넓히면 BuildingRules.BushDoubleChance와 함께 덤불 수에 맞춰 내린다.
        /// </summary>
        public static readonly int[] BushBonus = { 0, 0, 0, 0, 1, 1, 1, 1 };

        /// <summary>
        /// 지역 새 재료 키(뒤 네 지역). 건물 4·5단계·악기 속성 조율에 쓴다. CraftMaterial에 넣을 때는 끝에만 더한다(작업 규칙 9번).
        /// </summary>
        public static readonly string[] RegionMaterials = { null, null, null, null, "wind_feather", "copper_wire", "sea_shell", "stardust" };

        /// <summary>
        /// 건물 4·5단계 값(계획). 3단계 값의 약 2배·4배 멜. 4단계는 바람·전기 지역 재료, 5단계는 바다·별 지역 재료.
        /// 4단계는 Lv11 무렵, 5단계는 Lv15~17 무렵 짓는 것을 목표로 한다(벌이 배율 1.1~2.6배 기준).
        /// </summary>
        public static TierPlan Tier(BuildingId b, int level)
        {
            bool five = level >= 5;
            switch (b)
            {
                case BuildingId.Ranch: return five ? new TierPlan(720, "sea_shell", 12, 8) : new TierPlan(360, "wind_feather", 10, 5);
                case BuildingId.Workshop: return five ? new TierPlan(600, "stardust", 12, 8) : new TierPlan(300, "copper_wire", 10, 5);
                case BuildingId.Nursery: return five ? new TierPlan(720, "stardust", 12, 8) : new TierPlan(360, "wind_feather", 10, 5);
                case BuildingId.Stage: return five ? new TierPlan(880, "sea_shell", 14, 10) : new TierPlan(440, "copper_wire", 12, 6);
                default: return five ? new TierPlan(480, "sea_shell", 8, 6) : new TierPlan(240, "wind_feather", 8, 4);
            }
        }

        // ---------- 내부 ----------
        private static int GradeAt(int[] counts, int index)
        {
            int seen = 0;
            for (int g = 0; g < counts.Length; g++)
            {
                seen += counts[g];
                if (index < seen) return g + 1;
            }
            return counts.Length;
        }

        private static int Clamp(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }
    }
}
