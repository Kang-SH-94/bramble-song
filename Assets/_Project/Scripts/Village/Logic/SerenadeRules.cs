// 역할: 목장 저녁 연주 규칙. 하루 한 번 가진 악기 하나로 목장 괴물들에게 연주해 준다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). RanchPanel이 부르고, 목장 수입·아침 선물·의뢰가 "기분 좋음"을 물을 때 쓴다.
// 왜: 이 게임의 중심은 음악이다. 서식지에서만 연주하던 악기를 마을 돌보기에도 쓰게 해서,
//     어떤 악기를 고를지(그 악기를 좋아하는 괴물이 듣는다)가 목장에서도 작은 선택이 된다.
// 참고: Harvest Moon·Story of Seasons(동물을 매일 돌보면 기분과 산물이 좋아짐), Ooblets(춤·음악으로 생물과 어울림).
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public enum SerenadeResult { Played = 0, AlreadyPlayed = 1, NoInstrument = 2, NoMonsters = 3 }

    public static class SerenadeRules
    {
        /// <summary>연주를 들은 괴물(그 악기를 좋아하는 괴물)이 받는 경험치.</summary>
        public const int ListenExp = 8;

        /// <summary>오늘 이미 연주했는지.</summary>
        public static bool PlayedToday(SaveData save)
        {
            return save.SerenadeDay == save.Day && save.Day > 0;
        }

        /// <summary>지금 연주할 수 있는지(악기를 가졌는지, 목장에 괴물이 있는지, 오늘 안 했는지).</summary>
        public static SerenadeResult Check(SaveData save, Instrument instrument)
        {
            if (PlayedToday(save)) return SerenadeResult.AlreadyPlayed;
            if (!save.OwnedInstruments.Contains(instrument)) return SerenadeResult.NoInstrument;
            if (save.Ranch.Count == 0) return SerenadeResult.NoMonsters;
            return SerenadeResult.Played;
        }

        /// <summary>이 악기로 연주하면 들을 괴물 수(그 악기를 좋아하는 목장 괴물). 버튼 옆에 미리 보여 준다.</summary>
        public static int ListenerCount(SaveData save, Instrument instrument)
        {
            int n = 0;
            foreach (var m in save.Ranch)
            {
                var spec = MonsterCatalog.Get(m.SpeciesId);
                if (spec != null && spec.LikedInstrument == instrument) n++;
            }
            return n;
        }

        /// <summary>
        /// 연주한다. 그 악기를 좋아하는 괴물은 경험치를 받고 오늘 하루 기분이 좋다(수입 25%↑, 먹이를 먹으면 아침 선물 확정).
        /// levelUps에 레벨이 오른 괴물 수를 돌려준다.
        /// </summary>
        /// <param name="grown">주면 들은 라비마다 얼마나 자랐는지 적는다(목장 창의 경험치 막대·레벨 업 알림).</param>
        public static SerenadeResult Play(SaveData save, Instrument instrument, IRandom random, out int listeners, out int levelUps, List<MonsterGrowth> grown = null)
        {
            listeners = 0;
            levelUps = 0;
            var check = Check(save, instrument);
            if (check != SerenadeResult.Played) return check;
            save.SerenadeDay = save.Day;
            save.SerenadesDone++;
            save.SerenadeInstrument = instrument;
            // 목장 일: 저녁 연주는 노래 기운을 채우고, 목장 라비가 바로 그 힘으로 일한다.
            RanchWorkRules.GainEnergy(save, RanchWorkRules.EnergyFromSerenade);
            RanchWorkRules.Run(save);
            foreach (var m in save.Ranch)
            {
                var spec = MonsterCatalog.Get(m.SpeciesId);
                if (spec == null || spec.LikedInstrument != instrument) continue;
                listeners++;
                var g = MonsterGrowth.Give(m, ListenExp, random);
                if (g.LevelUps > 0) levelUps++;
                if (grown != null) grown.Add(g);
            }
            return SerenadeResult.Played;
        }

        /// <summary>이 괴물이 오늘 저녁 연주를 들었는지.</summary>
        public static bool Heard(SaveData save, MonsterSpec spec)
        {
            return spec != null && PlayedToday(save) && spec.LikedInstrument == save.SerenadeInstrument;
        }

        /// <summary>
        /// 목장 괴물이 오늘 기분 좋은지: 좋아하는 구역이 열렸거나, 오늘 좋아하는 악기 연주를 들었다.
        /// 목장 산물(RanchProduceRules), 의뢰(RequestRules), 목장 창이 모두 이 한 곳으로 판단한다.
        /// </summary>
        public static bool IsHappy(SaveData save, MonsterSpec spec, HashSet<RanchArea> openAreas)
        {
            if (spec == null) return false;
            if (spec.FavoriteArea != RanchArea.None && openAreas.Contains(spec.FavoriteArea)) return true;
            return Heard(save, spec);
        }
    }
}
