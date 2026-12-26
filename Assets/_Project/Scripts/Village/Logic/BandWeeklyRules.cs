// 역할: 주간 공연 의뢰. 7일마다 정해진 곡·난이도·조건(예: "베이스 없이 S 이상")을 내고, 깨면 특별 보상(멜·송곳니·금빛 기운 알).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 공연이 끝나면 BandConcert가 TryComplete를 부르고, 무대 창 기록 탭이 의뢰 카드를 보여 준다.
// 왜: 고수에게 "이번 주 숙제"를 준다. 조건이 편성(파트 빼기·궁합)과 도전(수식어)을 섞어서, 평소 안 쓰는 조합을 써 보게 한다.
// 같은 주에는 같은 의뢰(주 번호 씨앗). 처음 볼 때 저장에 적어 두어, 주 중간에 곡이 새로 열려도 의뢰가 바뀌지 않는다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>주간 의뢰 조건. 저장에 숫자로 들어가므로 끝에만 추가한다.</summary>
    public enum BandWeeklyCondition
    {
        RankAtLeast = 0,   // Param 랭크 이상
        WithoutPart = 1,   // Param 파트 없이 A 이상
        WithCombo = 2,     // Param 궁합을 이루고 A 이상
        WithModifier = 3,  // Param 도전을 켜고 A 이상
        FullCombo = 4,     // 풀 콤보
    }

    [Serializable]
    public sealed class BandWeeklyData
    {
        /// <summary>몇째 주인지((Day - 1) / 7). -1이면 아직 없음.</summary>
        public int Week = -1;
        public int Song;
        public int Difficulty;
        public int Condition;
        public int Param;
        public bool Done;
    }

    public static class BandWeeklyRules
    {
        public const int DaysPerWeek = 7;
        public const int FangReward = 1;

        public static int WeekOf(int day)
        {
            return Math.Max(0, day - 1) / DaysPerWeek;
        }

        /// <summary>이번 주 의뢰. 주가 바뀌었으면 새로 정해 저장에 적는다(바뀌었으면 true를 changed로).</summary>
        public static BandWeeklyData Current(SaveData save, out bool changed)
        {
            changed = false;
            int week = WeekOf(save.Day);
            if (save.BandWeekly != null && save.BandWeekly.Week == week) return save.BandWeekly;
            var r = new SeededRandom(week * 9973 + 17);
            var open = new List<BandSongId>();
            foreach (var id in BandSongBook.Order) if (BandSongBook.IsUnlocked(save, id)) open.Add(id);
            var w = new BandWeeklyData { Week = week };
            w.Song = (int)open[(int)(r.NextDouble() * open.Count) % open.Count];
            w.Difficulty = 1 + (int)(r.NextDouble() * 3) % 3; // 보통·어려움·마스터
            w.Condition = (int)(r.NextDouble() * 5) % 5;
            switch ((BandWeeklyCondition)w.Condition)
            {
                case BandWeeklyCondition.RankAtLeast: w.Param = (int)BandRank.S + (int)(r.NextDouble() * 2) % 2; break; // S 또는 SS
                case BandWeeklyCondition.WithoutPart: w.Param = (int)(r.NextDouble() * BandRules.PartCount) % BandRules.PartCount; break;
                case BandWeeklyCondition.WithCombo:
                    // 곡과 어울림·고향 친구·그루브처럼 누구나 손쉽게 맞출 수 있는 궁합 가운데서
                    BandCombo[] easy = { BandCombo.Groove, BandCombo.Duet, BandCombo.BigBeat, BandCombo.SongMatch, BandCombo.Hometown };
                    w.Param = (int)easy[(int)(r.NextDouble() * easy.Length) % easy.Length];
                    break;
                case BandWeeklyCondition.WithModifier: w.Param = (int)BandModifiers.All[(int)(r.NextDouble() * BandModifiers.All.Length) % BandModifiers.All.Length]; break;
                default: w.Param = 0; break;
            }
            save.BandWeekly = w;
            changed = true;
            return w;
        }

        /// <summary>옛 저장의 이번 주 의뢰가 없앤 도전("빠르게")을 요구하면 깰 수 없으므로 "노트 숨김"으로 바꾼다.</summary>
        public static void ReplaceRemovedModifier(BandWeeklyData w)
        {
            if (w == null || (BandWeeklyCondition)w.Condition != BandWeeklyCondition.WithModifier) return;
            if (BandModifiers.KeepAvailable(w.Param) == 0) w.Param = (int)BandModifier.Hidden;
        }

        /// <summary>이 결과가 이번 주 의뢰를 만족하는지(곡·난이도·조건). 실패한 판(놓치면 끝)은 아니다.</summary>
        public static bool Satisfies(BandWeeklyData w, BandResult result, IList<MonsterInstance> members, IList<BandCombo> combos)
        {
            if (w == null || result.Failed) return false;
            if ((int)BandSongVersions.BaseOf(result.Song) != w.Song || // 의뢰는 바탕 곡으로 나온다: 어느 언어 버전으로 깨도 된다
                 (int)result.Difficulty != w.Difficulty) return false;
            switch ((BandWeeklyCondition)w.Condition)
            {
                case BandWeeklyCondition.RankAtLeast: return (int)result.Rank >= w.Param;
                case BandWeeklyCondition.WithoutPart:
                    foreach (var m in members)
                        if ((int)BandRules.VoiceOf(MonsterCatalog.Get(m.SpeciesId)).Part == w.Param) return false;
                    return result.Rank >= BandRank.A;
                case BandWeeklyCondition.WithCombo:
                    for (int i = 0; i < combos.Count; i++) if ((int)combos[i] == w.Param) return result.Rank >= BandRank.A;
                    return false;
                case BandWeeklyCondition.WithModifier: return BandModifiers.Has(result.Modifiers, (BandModifier)w.Param) && result.Rank >= BandRank.A;
                default: return result.FullCombo;
            }
        }

        /// <summary>보상 멜(레벨 배율 전): 보통 40, 어려움 60, 마스터 80. 12-17 재화 개편으로 60/90/120에서 줄였다.</summary>
        public static int RewardCoins(BandWeeklyData w)
        {
            return 20 + 20 * Math.Max(1, w.Difficulty);
        }

        /// <summary>이 저장에서 실제로 받는 멜: 목동 레벨 배율(ShepherdLevelRules.ScaleIncome)을 곱한 값. 무대 창도 이 값을 보인다.</summary>
        public static int RewardCoins(BandWeeklyData w, SaveData save)
        {
            return ShepherdLevelRules.ScaleIncome(RewardCoins(w), ShepherdLevelRules.Level(save));
        }

        /// <summary>
        /// 결과로 이번 주 의뢰를 깼으면 보상을 준다(주에 한 번): 멜, 송곳니, 무대 라비 한 종의 금빛 기운 알(목장 자리가 없으면 멜 +30).
        /// 깼으면 true, eggSpecies에 받은 알 종(없으면 null).
        /// </summary>
        public static bool TryComplete(SaveData save, BandResult result, IList<MonsterInstance> members, IList<BandCombo> combos, IRandom random,
            out int coins, out string eggSpecies)
        {
            coins = 0;
            eggSpecies = null;
            bool changed;
            var w = Current(save, out changed);
            if (w.Done || !Satisfies(w, result, members, combos)) return false;
            w.Done = true;
            coins = RewardCoins(w, save);
            save.AddMaterial(CraftMaterial.Fang, FangReward);
            if (members.Count > 0 && LabiGrowthRules.HasEggRoom(save))
            {
                var spec = MonsterCatalog.Get(members[(int)(random.NextDouble() * members.Count) % members.Count].SpeciesId);
                if (spec != null)
                {
                    save.Eggs.Add(new EggData { SpeciesId = spec.Id, Hp = spec.BaseHp, Attack = spec.BaseAttack, Speed = spec.BaseSpeed, ParentVariant = true });
                    eggSpecies = spec.Id;
                }
            }
            if (eggSpecies == null) coins += 30;
            save.Coins += coins;
            return true;
        }

        /// <summary>다음 주 의뢰까지 남은 날.</summary>
        public static int DaysLeft(int day)
        {
            return DaysPerWeek - Math.Max(0, day - 1) % DaysPerWeek;
        }
    }
}
