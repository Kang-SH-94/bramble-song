// 역할: 목장 아침 선물 규칙. 어제 먹이를 먹은 괴물이 밤사이 제 고향 서식지의 재료를 물어 온다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). DayFlow.EndDay가 하루를 넘기기 전에 부르고, 아침 소식에 보인다.
// 왜: 먹이 주기·목장 돌보기에 눈에 보이는 보답을 주고, 모자라기 쉬운 재료(돌·송곳니)를 다른 길로도 얻게 한다.
// 참고: Stardew Valley 동물(쓰다듬고 먹이면 다음 날 산물), Slime Rancher(돌본 생물이 자원을 낸다).
using System;

namespace BrambleSong.Logic
{
    public static class RanchGiftRules
    {
        /// <summary>한 아침에 받는 선물 상한. 괴물이 많아져도 재료 값이 무너지지 않게.</summary>
        public const int MaxGiftsPerMorning = 4;

        /// <summary>먹이를 먹은 괴물이 선물을 가져올 확률. 좋아하는 구역이 열려 기분이 좋으면 반드시 가져온다.</summary>
        public const double FedChance = 0.5;

        /// <summary>
        /// 오늘(save.Day) 먹이를 먹은 괴물마다 선물을 정해 창고에 넣는다. 날짜를 넘기기 전에 부른다.
        /// gifts[재료 번호]에 받은 개수를 더한다(아침 소식용). 받은 선물 수를 돌려준다.
        /// </summary>
        public static int Collect(SaveData save, IRandom random, int[] gifts)
        {
            var areas = BuildingRules.OpenAreas(save.LevelOf(BuildingId.Ranch));
            int given = 0;
            foreach (var m in save.Ranch)
            {
                if (given >= MaxGiftsPerMorning) break;
                if (m.LastFedDay != save.Day) continue;
                var spec = MonsterCatalog.Get(m.SpeciesId);
                if (spec == null) continue;
                bool happy = spec.FavoriteArea != RanchArea.None && areas.Contains(spec.FavoriteArea);
                // 확률은 늘 한 번 뽑는다: 기분이 좋은지에 따라 난수 순서가 달라지지 않게(같은 씨앗이면 같은 결과).
                double roll = random.NextDouble();
                if (!happy && roll >= FedChance) continue;
                var kind = GiftOf(spec, random);
                save.AddMaterial(kind, 1);
                if (gifts != null && (int)kind < gifts.Length) gifts[(int)kind]++;
                given++;
            }
            return given;
        }

        /// <summary>괴물이 가져오는 재료: 고향 서식지에서 나오는 재료 중 하나. 사나운 괴물(고향 없음)은 송곳니.</summary>
        public static CraftMaterial GiftOf(MonsterSpec spec, IRandom random)
        {
            if (spec.IsFierce || spec.Habitats.Length == 0) return CraftMaterial.Fang;
            var home = spec.Habitats[(int)(random.NextDouble() * spec.Habitats.Length) % spec.Habitats.Length];
            var list = BuildingRules.MaterialsOf(home);
            return list[(int)(random.NextDouble() * list.Length) % list.Length];
        }
    }
}
