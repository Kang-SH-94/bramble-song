// 역할: 떠돌이 상인 규칙. 사흘마다 마을 장터에 와서 재료 꾸러미와 알을 판다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 장터 창(PeddlerPanel)과 마을 화면이 부른다.
// 왜: "오늘은 상인이 오는 날"이라는 작은 기다림과 변화를 준다. 알은 아직 친해지지 못한 괴물을 먼저 팔아 수집을 돕는다.
// 참고: Animal Crossing 떠돌이 상인(정해진 날 와서 그날만 파는 물건), Stardew Valley 떠돌이 수레(주 2회, 날마다 다른 물건).
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>상인 물건 종류. 숫자를 직접 적고 끝에만 추가한다.</summary>
    public enum PeddlerOfferKind
    {
        MaterialBundle = 0,
        Egg = 1,
    }

    public enum PeddlerBuyResult
    {
        Bought = 0,
        NotHere = 1,
        SoldOut = 2,
        NotEnoughCoins = 3,
        RanchFull = 4,
        NestsFull = 5, // 품은 알이 이미 둥지 수만큼 있다
    }

    public struct PeddlerOffer
    {
        public PeddlerOfferKind Kind;
        public CraftMaterial Material;
        public int Amount;
        public string SpeciesId;
        public int Price;
    }

    public static class PeddlerRules
    {
        /// <summary>상인이 오는 간격(일). 3일째, 6일째, 9일째…</summary>
        public const int VisitEvery = 3;

        public const int OfferCount = 3;

        // ---- 상인이 서는 자리(온 날만). 장터 좌판 오른쪽 옆, 남쪽 길가. 길을 막지 않는지는 PeddlerStandTests가 본다. ----
        public const float StandX = -13.5f, StandY = -8.25f;

        /// <summary>몸이 막는 것(이웃과 같은 크기). 온 날에만 막힘 목록에 넣는다: 없는 날 보이지 않는 벽이 되지 않게.</summary>
        public static readonly DecorItem Body = new DecorItem { Kind = DecorKind.Peddler, X = StandX, Y = StandY };

        /// <summary>오늘 상인이 서 있는지. 새 이웃 그림을 끄면 상인 그림이 없으므로 서지 않는다(좌판만).</summary>
        public static bool StandsBesideStall(int day)
        {
            return NewArtRules.NeighborsEnabled && IsHere(day);
        }

        public static bool IsHere(int day)
        {
            return day >= VisitEvery && day % VisitEvery == 0;
        }

        /// <summary>오늘 온 상인을 이미 만났는지(장터 창을 열어 봤는지).</summary>
        public static bool VisitedToday(SaveData save)
        {
            return IsHere(save.Day) && save.PeddlerVisitDay == save.Day;
        }

        /// <summary>
        /// "상인이 왔어요"라고 알릴지(장터 이름표, 우체부 소소의 귀띔). 온 날이고 아직 안 만났을 때만.
        /// 왜: 이미 들러 본 뒤에도 이름표가 하루 내내 남아 있다는 지적(12-26). 날짜로 적어 다음에 오면 저절로 다시 뜬다.
        /// </summary>
        public static bool ShouldAnnounce(SaveData save)
        {
            return IsHere(save.Day) && !VisitedToday(save);
        }

        /// <summary>장터 창을 열었을 때 부른다. 새로 적었으면 true(저장할 때). 상인이 없는 날은 적지 않는다.</summary>
        public static bool MarkVisited(SaveData save)
        {
            if (!ShouldAnnounce(save)) return false;
            save.PeddlerVisitDay = save.Day;
            return true;
        }

        /// <summary>다음에 오는 날(오늘 와 있으면 오늘).</summary>
        public static int NextVisit(int day)
        {
            if (IsHere(day)) return day;
            int next = (day / VisitEvery + 1) * VisitEvery;
            return Math.Max(VisitEvery, next);
        }

        /// <summary>재료 하나 값(멜). 덤불에서 흔한 것일수록 싸고, 사나운 괴물에게서만 나오는 송곳니는 비싸다.</summary>
        public static int UnitPrice(CraftMaterial m)
        {
            switch (m)
            {
                case CraftMaterial.Wood:
                case CraftMaterial.Reed: return 3;
                case CraftMaterial.Fang: return 10;
                default: return 4;
            }
        }

        /// <summary>
        /// 그날 파는 물건 3개: 재료 꾸러미 2개(서로 다른 재료) + 알 1개. 날짜 씨앗이라 같은 날이면 늘 같다.
        /// 알은 도감에서 아직 친해지지 않은 순한 괴물을 먼저 고른다.
        /// </summary>
        public static PeddlerOffer[] Offers(SaveData save, int day)
        {
            var random = new SeededRandom(day * 6151 + 29);
            var offers = new PeddlerOffer[OfferCount];
            var first = (CraftMaterial)(int)(random.NextDouble() * 5);
            var second = (CraftMaterial)(((int)first + 1 + (int)(random.NextDouble() * 4)) % 5);
            offers[0] = Bundle(first);
            offers[1] = Bundle(second);
            string egg = PickEgg(save, random);
            var spec = MonsterCatalog.Get(egg);
            offers[2] = new PeddlerOffer { Kind = PeddlerOfferKind.Egg, SpeciesId = egg, Amount = 1, Price = 60 + spec.RanchValue * 8 }; // 12-17 재화 개편: 40+값×6에서 올림
            return offers;
        }

        private static PeddlerOffer Bundle(CraftMaterial m)
        {
            int amount = m == CraftMaterial.Fang ? 2 : 4;
            return new PeddlerOffer { Kind = PeddlerOfferKind.MaterialBundle, Material = m, Amount = amount, Price = UnitPrice(m) * amount };
        }

        private static string PickEgg(SaveData save, IRandom random)
        {
            var notMet = new List<string>();
            var all = new List<string>();
            foreach (var s in MonsterCatalog.All.Values)
            {
                // 사나운 괴물과 드문 괴물(전설 포함)의 알은 팔지 않는다: 만나는 조건을 돈으로 건너뛰지 않게.
                if (s.IsFierce || s.IsRare) continue;
                // 아직 안 열린 지역의 라비 알도 팔지 않는다: 목장 산물(RanchProduceRules)로 그 지역 재료를 먼저 얻지 않게(사용자 12-17).
                if (!LivesInOpenHabitat(save, s)) continue;
                all.Add(s.Id);
                bool caught = false;
                foreach (var e in save.Dex) if (e.SpeciesId == s.Id && e.Caught) { caught = true; break; }
                if (!caught) notMet.Add(s.Id);
            }
            var pool = notMet.Count > 0 ? notMet : all;
            if (pool.Count == 0) return "mouse"; // 빈터는 늘 열려 있어 안 오지만, 표가 바뀌어도 0으로 나누지 않게
            // Dictionary 순서에 기대지 않게 이름순으로 맞춘 뒤 뽑는다.
            pool.Sort(string.CompareOrdinal);
            return pool[(int)(random.NextDouble() * pool.Count) % pool.Count];
        }

        /// <summary>그 라비가 사는 서식지 중 하나라도 열려 있는지(HabitatUnlockRules.IsOpen).</summary>
        public static bool LivesInOpenHabitat(SaveData save, MonsterSpec spec)
        {
            foreach (var h in spec.Habitats) if (HabitatUnlockRules.IsOpen(save, h)) return true;
            return false;
        }

        public static bool IsSold(SaveData save, int index)
        {
            return save.PeddlerSoldDay == save.Day && save.PeddlerSold.Contains(index);
        }

        public static PeddlerBuyResult Check(SaveData save, PeddlerOffer offer, int index)
        {
            if (!IsHere(save.Day)) return PeddlerBuyResult.NotHere;
            if (IsSold(save, index)) return PeddlerBuyResult.SoldOut;
            if (save.Coins < offer.Price) return PeddlerBuyResult.NotEnoughCoins;
            if (offer.Kind == PeddlerOfferKind.Egg && !VillageRules.HasRanchRoom(save)) return PeddlerBuyResult.RanchFull;
            if (offer.Kind == PeddlerOfferKind.Egg && !LabiGrowthRules.HasEggRoom(save)) return PeddlerBuyResult.NestsFull;
            return PeddlerBuyResult.Bought;
        }

        /// <summary>
        /// 산다. 재료는 바로 창고로, 알은 품은 알 목록으로 간다(다음 아침에 깬다, 부모 없는 알이라 그 종의 기본 능력치).
        /// 같은 물건은 그날 한 번만 판다.
        /// </summary>
        public static PeddlerBuyResult Buy(SaveData save, int index)
        {
            var offers = Offers(save, save.Day);
            if (index < 0 || index >= offers.Length) return PeddlerBuyResult.SoldOut;
            var offer = offers[index];
            var check = Check(save, offer, index);
            if (check != PeddlerBuyResult.Bought) return check;
            if (save.PeddlerSoldDay != save.Day)
            {
                save.PeddlerSoldDay = save.Day;
                save.PeddlerSold.Clear();
            }
            save.PeddlerSold.Add(index);
            save.Coins -= offer.Price;
            if (offer.Kind == PeddlerOfferKind.MaterialBundle)
            {
                save.AddMaterial(offer.Material, offer.Amount);
            }
            else
            {
                var spec = MonsterCatalog.Get(offer.SpeciesId);
                save.Eggs.Add(new EggData { SpeciesId = spec.Id, Hp = spec.BaseHp, Attack = spec.BaseAttack, Speed = spec.BaseSpeed });
            }
            return PeddlerBuyResult.Bought;
        }
    }
}
