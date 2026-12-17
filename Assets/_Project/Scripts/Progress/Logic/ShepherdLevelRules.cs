// 역할: 목동 레벨(플레이어 레벨) 규칙. 경험치를 얼마나 주는지, 레벨마다 무엇이 열리는지(서식지·악기·악기 단계·동료 칸)를 한곳에 적는다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 테이밍(HabitatController)·공연(BandRules)·의뢰(RequestRules)가 Gain을 부르고,
//           지도·마을 위 레벨 칸(ShepherdLevelHud)과 레벨 창이 표를 읽는다.
// 왜: 라비 수는 날씨·운에 따라 달라 진행 기준으로 흔들렸다. 무엇을 해도 조금씩 오르는 레벨 하나로 서식지·악기를 연다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>레벨로 열리는 것. 표 순서(레벨 오름차순)로 적는다. 저장에 들어가지 않는다.</summary>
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
        public const int MaxLevel = 10;

        // 경험치 양. 초반 ★1~2 라비 두세 마리(처음 친구 2배)면 Lv2, 빈터를 하루이틀 돌면 Lv3(샘가)가 되게 맞췄다.
        public const int ExpPerStar = 10;
        public const int FirstFriendMultiplier = 2;
        public const int FierceCalmExp = 30;
        public const int ConcertExp = 20;
        public const int RequestExp = 15;
        public const int StoneExp = 5;

        /// <summary>레벨별로 열리는 것 (레벨 창 표와 같은 순서).</summary>
        public static readonly LevelRow[] Table =
        {
            new LevelRow(1, LevelUnlock.Glade),
            new LevelRow(2, LevelUnlock.Drum),
            new LevelRow(3, LevelUnlock.Harp),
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

        /// <summary>그 악기를 만들 수 있는 목동 레벨 (피리는 처음부터).</summary>
        public static int LevelForInstrument(Instrument i)
        {
            return i == Instrument.Drum ? LevelFor(LevelUnlock.Drum) : i == Instrument.Harp ? LevelFor(LevelUnlock.Harp) : 1;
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

        /// <summary>그 레벨에서 다음 레벨까지 필요한 경험치. 레벨마다 30씩 늘어난다(40, 70, 100 …).</summary>
        public static int ExpToNext(int level) { return 40 + 30 * (level - 1); }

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

        /// <summary>라비 테이밍 경험치: ★ × 10, 처음 친구가 된 종은 2배.</summary>
        public static int TameExp(int grade, bool firstFriend)
        {
            int g = grade < 1 ? 1 : grade;
            return g * ExpPerStar * (firstFriend ? FirstFriendMultiplier : 1);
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

        /// <summary>from 초과 ~ to 이하 레벨에서 새로 열린 것들 (레벨업 알림 글).</summary>
        public static void UnlocksBetween(int from, int to, List<LevelUnlock> result)
        {
            result.Clear();
            for (int i = 0; i < Table.Length; i++)
                if (Table[i].Level > from && Table[i].Level <= to) result.Add(Table[i].Unlock);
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
