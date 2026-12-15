// 역할: 이야기 장면(새로 시작할 때의 도입, 전설의 라비와 친구가 된 뒤의 엔딩)에 보일 글 순서와, 엔딩을 보일 때를 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 타이틀이 도입을, 마을 화면이 엔딩을 StoryScreen으로 띄운다.
// 왜: 줄거리(docs/story.md)가 게임 안에 보여야 "첫 자장가를 잇는다"는 큰 목표가 생긴다.
//     규칙(덤불노래새 등장 조건 등)은 바꾸지 않고, 이미 있는 진행(도감, 악보 곡)을 이야기로 읽어 준다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class StoryRules
    {
        /// <summary>도입 장면 글(번역표 키) 순서: 첫 자장가 → 라비 → 노래가 흩어진 해 → 마을에 닿은 음악가.</summary>
        public static readonly string[] IntroPages = { "story.intro.0", "story.intro.1", "story.intro.2", "story.intro.3" };

        /// <summary>엔딩 장면 기본 글 순서. 노래 조각을 다 모았으면 EndingPages가 한 장을 더 끼운다.</summary>
        public static readonly string[] EndingBase = { "story.ending.0", "story.ending.1", "story.ending.2", "story.ending.3" };

        /// <summary>노래 조각을 모두 악보로 만들었을 때만 끼우는 장(공방 벽에 첫 자장가 악보가 걸린다).</summary>
        public const string EndingAllFragmentsPage = "story.ending.fragments";

        /// <summary>노래 조각 = 악보 곡(SongRules.All). 모은 조각은 악보로 만든 곡 수.</summary>
        public static int FragmentTotal { get { return SongRules.All.Length; } }

        public static int FragmentCount(SaveData save)
        {
            int n = 0;
            foreach (var id in SongRules.All) if (SongRules.Known(save, id)) n++;
            return n;
        }

        /// <summary>전설의 라비(IsLegend)와 친구가 되었는지. 도감에 친구로 적혀 있으면 목장이 가득해 돌려보냈어도 친 것으로 본다.</summary>
        public static bool LegendBefriended(SaveData save)
        {
            foreach (var d in save.Dex)
            {
                if (!d.Caught) continue;
                MonsterSpec spec;
                if (MonsterCatalog.All.TryGetValue(d.SpeciesId, out spec) && spec.IsLegend) return true;
            }
            return false;
        }

        /// <summary>엔딩을 보일 때인지: 전설의 라비와 친구가 됐고 아직 엔딩을 보지 않았다. 본 뒤에는 다시 뜨지 않는다.</summary>
        public static bool EndingDue(SaveData save)
        {
            return !save.StoryEndingSeen && LegendBefriended(save);
        }

        /// <summary>엔딩 글 순서. 노래 조각을 모두 모았으면 마지막 장 앞에 조각 장을 끼운다.</summary>
        public static List<string> EndingPages(SaveData save)
        {
            var pages = new List<string>(EndingBase.Length + 1);
            for (int i = 0; i < EndingBase.Length; i++)
            {
                if (i == EndingBase.Length - 1 && FragmentCount(save) >= FragmentTotal) pages.Add(EndingAllFragmentsPage);
                pages.Add(EndingBase[i]);
            }
            return pages;
        }
    }
}
