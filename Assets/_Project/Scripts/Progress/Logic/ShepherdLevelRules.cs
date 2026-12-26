// 역할: 목동 레벨(플레이어 레벨) 규칙. 경험치를 얼마나 주는지, 레벨마다 무엇이 열리는지(서식지·악기 키 수·동료 칸)를 한곳에 적는다. 악기 자체는 공방 단계로 연다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 테이밍(HabitatController)·공연(BandRules)·의뢰(RequestRules)가 Gain을 부르고,
//           지도·마을 위 레벨 칸(ShepherdLevelHud)과 레벨 창이 표를 읽는다.
// 왜: 라비 수는 날씨·운에 따라 달라 진행 기준으로 흔들렸다. 무엇을 해도 조금씩 오르는 레벨 하나로 서식지·악기를 연다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>
    /// 레벨로 열리는 것. 표 순서(레벨 오름차순)로 적는다. 저장에 들어가지 않는다.
    /// Drum·Harp는 12-17부터 공방 단계로 연다(BuildingRules.WorkshopLevelFor). 숫자는 그대로 두고 표에서만 뺐다.
    /// </summary>
    public enum LevelUnlock
    {
        Glade = 0, Drum = 1, Harp = 2, Spring = 3, CompanionSlot2 = 4, Swamp = 5, Grade2 = 6, Cave = 7, CompanionSlot3 = 8, Grade3 = 9,
    }

    /// <summary>경험치를 얻은 까닭 (레벨 칸의 "+30 사나운 라비 달래기" 글).</summary>
    public enum ExpSource { Tame = 0, FierceCalm = 1, Concert = 2, Request = 3, Stone = 4 }

    public struct LevelRow
    {
        public int Level;
        public LevelUnlock Unlock;
        public LevelRow(int level, LevelUnlock unlock) { Level = level; Unlock = unlock; }
    }

    public static class ShepherdLevelRules
    {
        // 12-17 재화 개편: 라비 100종 이상·지역 8곳(Lv1·3·5·7·9·11·13·15)에 맞춰 최고 레벨 20.
        // Lv16~20은 ★6·우두머리 같은 끝 콘텐츠와 앞으로 넣을 지역 업그레이드 자리로 비워 둔다.
        public const int MaxLevel = 20;
        /// <summary>처음 친구가 된 종은 테이밍 경험치 2배(도감을 채울 이유).</summary>
        public const int FirstFriendMultiplier = 2;
        /// <summary>
        /// 등급별 테이밍 경험치(첫 친구 배율 전). ★가 오를수록 곡이 어려워지니 경험치도 가파르게 는다.
        /// 104종(★1 22, ★2 24, ★3 22, ★4 16, ★5 12, ★6 8)을 처음 친구로 만들면 약 8,500이라 Lv20 누적(약 13,800)의 60%쯤이 도감에서 온다.
        /// </summary>
        private static readonly int[] TameExpByGrade = { 10, 20, 35, 55, 80, 120 };
        public const int MaxGrade = 6;
        public const int FierceCalmExp = 30;
        public const int ConcertExp = 20;
        public const int RequestExp = 15;
        public const int StoneExp = 5;

        /// <summary>레벨별로 열리는 것 (레벨 창 표와 같은 순서).</summary>
        public static readonly LevelRow[] Table =
        {
            new LevelRow(1, LevelUnlock.Glade),
            new LevelRow(3, LevelUnlock.Spring),
            new LevelRow(4, LevelUnlock.CompanionSlot2),
            new LevelRow(5, LevelUnlock.Swamp),
            new LevelRow(5, LevelUnlock.Grade2),
            new LevelRow(7, LevelUnlock.Cave),
            new LevelRow(8, LevelUnlock.CompanionSlot3),
            new LevelRow(9, LevelUnlock.Grade3),
        };

        public static int LevelFor(LevelUnlock u)
        {
            for (int i = 0; i < Table.Length; i++) if (Table[i].Unlock == u) return Table[i].Level;
            return 1;
        }

        /// <summary>악기를 그 단계로 올릴 수 있는 목동 레벨.</summary>
        public static int LevelForGrade(int grade)
        {
            return grade >= 3 ? LevelFor(LevelUnlock.Grade3) : grade == 2 ? LevelFor(LevelUnlock.Grade2) : 1;
        }

        /// <summary>동료 칸을 그 개수까지 늘릴 수 있는 목동 레벨 (1칸은 처음부터).</summary>
        public static int LevelForCompanionSlots(int slots)
        {
            return slots >= 3 ? LevelFor(LevelUnlock.CompanionSlot3) : slots == 2 ? LevelFor(LevelUnlock.CompanionSlot2) : 1;
        }

        public static bool Has(SaveData save, LevelUnlock u) { return Level(save) >= LevelFor(u); }

        /// <summary>
        /// 그 레벨에서 다음 레벨까지 필요한 경험치. Lv1→2만 40(튜토리얼에서 첫 테이밍 두 번쯤이면 오름),
        /// 그 뒤로 100 + 70×(레벨-1): 170, 240, 310 … (12-17 일지: 실제 플레이 17분에 Lv3이라 3~4배 빨랐다).
        /// 공식이라 최고 레벨을 올려도 그대로 이어진다. 목표: Lv3 45분, Lv5 2시간, Lv9 5시간 반, Lv15 14시간, Lv20 약 25시간.
        /// </summary>
        public static int ExpToNext(int level)
        {
            if (level <= 1) return FirstLevelExp;
            return 100 + 70 * (level - 1);
        }
        public const int FirstLevelExp = 40;

        /// <summary>그 레벨이 되는 데 필요한 누적 경험치.</summary>
        public static int TotalFor(int level)
        {
            int t = 0;
            for (int l = 1; l < level; l++) t += ExpToNext(l);
            return t;
        }

        public static int LevelOfExp(int totalExp)
        {
            int level = 1;
            while (level < MaxLevel && totalExp >= TotalFor(level + 1)) level++;
            return level;
        }

        public static int Level(SaveData save) { return LevelOfExp(save.ShepherdExp); }

        /// <summary>지금 레벨 안에서 모은 경험치와 다음 레벨까지 필요한 양 (최고 레벨이면 need = 0).</summary>
        public static void Progress(int totalExp, out int inLevel, out int need)
        {
            int level = LevelOfExp(totalExp);
            if (level >= MaxLevel) { inLevel = 0; need = 0; return; }
            inLevel = totalExp - TotalFor(level);
            need = ExpToNext(level);
        }

        /// <summary>등급(★)의 테이밍 경험치(첫 친구 배율 전). 표 밖 등급은 가까운 끝값.</summary>
        public static int TameExpOfGrade(int grade)
        {
            int g = grade < 1 ? 1 : grade > MaxGrade ? MaxGrade : grade;
            return TameExpByGrade[g - 1];
        }

        /// <summary>라비 테이밍 경험치: 등급 표 값, 처음 친구가 된 종은 2배.</summary>
        public static int TameExp(int grade, bool firstFriend)
        {
            return TameExpOfGrade(grade) * (firstFriend ? FirstFriendMultiplier : 1);
        }

        /// <summary>
        /// 그 등급 라비를 만나기 알맞은 목동 레벨(★1~2 Lv1, ★3 Lv3, ★4 Lv5, ★5 Lv7, ★6 Lv11).
        /// 지역이 열리는 레벨(1·3·5·7·9·11·13·15)에 맞췄다. 우두머리 출현 레벨도 이 값을 읽는다.
        /// </summary>
        public static int RecommendedLevel(int grade)
        {
            if (grade <= 2) return 1;
            if (grade == 3) return 3;
            if (grade == 4) return 5;
            if (grade == 5) return 7;
            return 11;
        }

        /// <summary>
        /// 지역(지도의 서식지)이 열리는 목동 레벨. 0번부터 빈터·샘가·늪·동굴, 4~7번은 앞으로 넣을 지역 자리.
        /// 지금 있는 네 곳은 Table(LevelUnlock)과 같은 값이어야 한다(테스트 RegionLevelsMatchTable).
        /// </summary>
        public static readonly int[] RegionLevels = { 1, 3, 5, 7, 9, 11, 13, 15 };

        /// <summary>레벨마다 느는 마을 벌이(%). 레벨 창도 이 값을 읽는다.</summary>
        public const int IncomePercentPerLevel = 10;

        /// <summary>
        /// 마을 벌이(의뢰·공연·이웃 선물) 멜 배율: 레벨마다 +10% (Lv1 1배, Lv11 2배, Lv20 2.9배).
        /// 뒤 단계 값이 단계마다 약 2배로 오르는데 벌이가 그대로면 지루해지므로 함께 오르게 한다(12-17 재화 개편).
        /// </summary>
        public static int ScaleIncome(int coins, int level)
        {
            if (coins <= 0) return coins;
            int l = level < 1 ? 1 : level;
            return (int)System.Math.Round(coins * (1.0 + IncomePercentPerLevel / 100.0 * (l - 1)));
        }

        /// <summary>경험치를 더한다. 오른 레벨 수를 돌려준다 (0이면 그대로).</summary>
        public static int Gain(SaveData save, int amount)
        {
            if (amount <= 0) return 0;
            int before = Level(save);
            save.ShepherdExp += amount;
            int cap = TotalFor(MaxLevel);
            if (save.ShepherdExp > cap) save.ShepherdExp = cap;
            return Level(save) - before;
        }

        /// <summary>레벨 창·레벨업 알림에 적어도 되는지. 다듬기가 닫혀 있으면 악기 단계는 열려도 할 수 있는 일이 없다.</summary>
        public static bool IsShown(LevelUnlock u)
        {
            return (u != LevelUnlock.Grade2 && u != LevelUnlock.Grade3) || BuildingRules.RefineOpen;
        }

        /// <summary>from 초과 ~ to 이하 레벨에서 새로 열린 것들 (레벨업 알림 글).</summary>
        public static void UnlocksBetween(int from, int to, List<LevelUnlock> result)
        {
            result.Clear();
            for (int i = 0; i < Table.Length; i++)
                if (Table[i].Level > from && Table[i].Level <= to && IsShown(Table[i].Unlock)) result.Add(Table[i].Unlock);
        }

        /// <summary>
        /// 레벨이 생기기 전 저장: 이미 한 일로 경험치를 어림해 채운다(가진 것을 빼앗지 않고, 진행만큼 레벨을 준다).
        /// 친구가 된 종(처음 친구 2배), 공연·의뢰 횟수, 들은 가락으로 센다. 한 번만 돈다(ShepherdVersion).
        /// </summary>
        public static void InitFromProgress(SaveData save)
        {
            if (save.ShepherdVersion >= 1) return;
            save.ShepherdVersion = 1;
            int exp = 0;
            foreach (var d in save.Dex)
            {
                if (!d.Caught) continue;
                MonsterSpec spec;
                int grade = MonsterCatalog.All.TryGetValue(d.SpeciesId, out spec) ? spec.Grade : 1;
                exp += TameExp(grade, true);
            }
            exp += save.ConcertsDone * ConcertExp + save.RequestsDone * RequestExp + save.HeardSongs.Count * StoneExp;
            save.ShepherdExp = 0;
            Gain(save, exp);
        }
    }
}
