// 역할: 마을 시험용 키(VillageDevKeys)가 저장에 주는 것: 구매 확인용 재화, 공연곡 모두 열기, 하루 한 번 하는 일 되돌리기.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). VillageDevKeys가 테스터 버전(TesterMode)에서만 부른다. 검사: TesterRulesTests.
// 왜 따로: 퀘스트 진행·옷·테두리까지 열어 버리면 구매와 보상을 확인할 수 없으므로, 무엇을 건드리는지 한곳에 적고 테스트로 지킨다.
#if UNITY_EDITOR || LABI_TESTER
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class TesterRules
    {
        /// <summary>F5 한 번에 주는 양. 실타래는 옷장 색을 모두 살 수 있는 만큼(색 12개 × 2 + 의상 한 벌).</summary>
        public const int Coins = 300, Materials = 10, Threads = 24 + OutfitSetRules.Price, Parts = 10;
        // 부품이 목장 창고 한도(RanchWorkRules.PartStockCap)에 닿으면 작업대가 "가득 참"으로 멈춘다. 시험용 부품 때문에 멈추지 않게 이만큼만 채운다.
        public const int PartsUpTo = 20;

        /// <summary>사고 짓고 만드는 데 쓰는 것을 모두 조금씩 준다.</summary>
        public static void GiveSupplies(SaveData save)
        {
            save.Coins += Coins;
            save.Threads += Threads;
            for (int i = 0; i < CraftMaterials.Count; i++) save.AddMaterial((CraftMaterial)i, Materials);
            foreach (RanchPart p in System.Enum.GetValues(typeof(RanchPart)))
            {
                int room = PartsUpTo - RanchWorkRules.PartCount(save, p);
                if (room > 0) RanchWorkRules.AddPart(save, p, System.Math.Min(room, Parts));
            }
        }

        /// <summary>
        /// 공연곡을 모두 연다. 퀘스트 진행 칸(편지·나래·폭풍매)은 그대로라 이야기는 처음부터 볼 수 있고,
        /// 테두리와 옷은 열지 않아 구매도 확인할 수 있다. 이미 다 열려 있으면 false.
        /// </summary>
        public static bool OpenAllSongs(SaveData save)
        {
            bool any = false;
            foreach (var id in BandSongBook.Order) if (!BandSongBook.IsUnlocked(save, id)) any = true;
            foreach (var id in BandSongBook.Order)
            {
                var need = BandSongBook.Get(id).NeedsSong;
                if (need.HasValue && !save.KnownSongs.Contains((int)need.Value)) save.KnownSongs.Add((int)need.Value);
            }
            if (save.FoundCombos == null) save.FoundCombos = new List<int>();
            BandSongUnlocks.OpenAllForTest(save);
            return any;
        }

        /// <summary>하루(또는 한 주)에 한 번 받는 것을 다시 할 수 있게 한다: 공연, 목장 저녁 연주, 이번 주 공연 의뢰, 떠돌이 상인 물건, 의뢰 바꾸기.</summary>
        public static void ResetDaily(SaveData save)
        {
            save.ConcertDay = 0;
            save.SerenadeDay = 0;
            save.RequestSwapDay = 0;
            save.PeddlerSoldDay = 0;
            save.PeddlerVisitDay = 0;
            if (save.BandWeekly != null) save.BandWeekly.Done = false;
        }
    }
}
#endif
