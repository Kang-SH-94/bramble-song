// 역할: 마을 의뢰 게시판 규칙. 아침마다 의뢰를 붙이고, 다 했는지 보고, 보상을 준다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 마을 게시판 창(RequestPanel)이 부른다.
// 참고: Stardew Valley 의뢰판(하루 한 장, 물건 가져다주기·잡기), Ooblets(기한 없이 느긋하게 하는 작은 할 일).
// 평화로운 분위기를 지키려고 기한과 실패는 없다. 하기 싫은 의뢰는 내려놓으면 다음 아침에 새 의뢰가 붙는다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>의뢰 종류. 저장에 숫자로 들어가므로 끝에만 추가한다(작업 규칙 9번).</summary>
    public enum RequestKind
    {
        DeliverMaterial = 0,
        ShowMonster = 1,
        HappyMonsters = 2,
        FeedMonsters = 3,
    }

    [Serializable]
    public sealed class RequestData
    {
        public RequestKind Kind;
        /// <summary>의뢰를 붙인 마을 사람 번호(번역표 request.giver.N).</summary>
        public int Giver;
        /// <summary>가져다줄 재료(DeliverMaterial).</summary>
        public CraftMaterial Material;
        /// <summary>재료 개수, 기분 좋은 괴물 수, 먹이 줄 괴물 수.</summary>
        public int Amount;
        /// <summary>목장에 데려올 괴물 종(ShowMonster). 다른 종류는 빈 글.</summary>
        public string SpeciesId = "";
        public int RewardCoins;
        public CraftMaterial RewardMaterial;
        /// <summary>0이면 재료 보상 없음.</summary>
        public int RewardMaterialAmount;
    }

    public static class RequestRules
    {
        /// <summary>게시판에 붙는 의뢰 수.</summary>
        public const int MaxOpen = 3;

        /// <summary>
        /// "라비 데려오기" 의뢰는 한 번에 이만큼만 붙는다. 못 만난 라비 의뢰가 게시판 세 칸을 다 차지하면
        /// 끝낼 의뢰가 없어 7일째쯤부터 멜 벌이가 뚝 떨어졌다(12-27 가상 플레이).
        /// </summary>
        public const int MaxShowMonster = 1;

        /// <summary>마을 사람 수(번역표 request.giver.0 ~ 3).</summary>
        public const int GiverCount = 4;

        /// <summary>
        /// 아침이면 빈 자리에 새 의뢰를 붙인다. 같은 날 여러 번 불러도 한 번만 붙는다.
        /// 같은 날짜면 같은 의뢰가 나온다(날짜 씨앗, 버그 재현용).
        /// </summary>
        public static bool Refill(SaveData save)
        {
            if (save.RequestBoardDay == save.Day) return false;
            save.RequestBoardDay = save.Day;
            var random = new SeededRandom(save.Day * 7349 + 101);
            bool added = false;
            int guard = 0;
            while (save.Requests.Count < MaxOpen && guard++ < 40)
            {
                var r = Make(save, random);
                if (r == null) continue;
                save.Requests.Add(r);
                added = true;
            }
            return added;
        }

        /// <summary>새 의뢰 하나. 지금 만들 수 없는 종류가 나오면 null(다시 뽑는다).</summary>
        public static RequestData Make(SaveData save, IRandom random)
        {
            double roll = random.NextDouble();
            var kind = roll < 0.4 ? RequestKind.DeliverMaterial : roll < 0.65 ? RequestKind.ShowMonster : roll < 0.82 ? RequestKind.FeedMonsters : RequestKind.HappyMonsters;
            var r = new RequestData { Kind = kind, Giver = (int)(random.NextDouble() * GiverCount) };
            int day = Math.Max(1, save.Day);
            switch (kind)
            {
                case RequestKind.DeliverMaterial:
                {
                    // 덤불에서 나오는 네 가지만 (송곳니는 사나운 괴물에게서만 나와 첫날부터 부탁하면 막힌다).
                    r.Material = (CraftMaterial)(int)(random.NextDouble() * 4);
                    if (HasSame(save, kind, r.Material, null)) return null;
                    // 12-17 재화 개편: 재료가 흔해 3~5개에 개당 5멜은 너무 컸다 → 4~6개, 개당 3멜.
                    r.Amount = Math.Min(12, 4 + (int)(random.NextDouble() * 3) + day / 5);
                    r.RewardCoins = r.Amount * 3 + 4;
                    break;
                }
                case RequestKind.ShowMonster:
                {
                    if (CountOf(save, kind) >= MaxShowMonster) return null;
                    string id = PickSpecies(save, random);
                    if (id == null || HasSame(save, kind, 0, id)) return null;
                    r.SpeciesId = id;
                    r.Amount = 1;
                    r.RewardCoins = 8 + MonsterCatalog.Get(id).RanchValue * 3;
                    break;
                }
                case RequestKind.FeedMonsters:
                {
                    if (save.Ranch.Count < 2 || HasSame(save, kind, 0, null)) return null;
                    r.Amount = Math.Min(save.Ranch.Count, 2 + (int)(random.NextDouble() * 2));
                    r.RewardCoins = 6 + r.Amount * 3;
                    break;
                }
                default:
                {
                    // 기분 좋은 괴물은 목장 구역이 열려야 생긴다.
                    if (save.LevelOf(BuildingId.Ranch) <= 0 || HasSame(save, kind, 0, null)) return null;
                    r.Amount = Math.Min(4, 2 + day / 8);
                    r.RewardCoins = 12 + r.Amount * 6;
                    break;
                }
            }
            // 열에 셋은 재료도 덤으로 준다(돌처럼 모자라기 쉬운 재료를 다른 길로도 얻게).
            if (random.NextDouble() < 0.3)
            {
                r.RewardMaterial = (CraftMaterial)(int)(random.NextDouble() * 4);
                r.RewardMaterialAmount = 1 + (int)(random.NextDouble() * 2);
                if (kind == RequestKind.DeliverMaterial && r.RewardMaterial == r.Material) r.RewardMaterialAmount = 0;
            }
            // 뒤로 갈수록 값이 오르니 벌이도 목동 레벨에 맞춰 오른다(만들 때 정해 게시판에 보이는 값 그대로 준다).
            r.RewardCoins = ShepherdLevelRules.ScaleIncome(r.RewardCoins, ShepherdLevelRules.Level(save));
            return r;
        }

        /// <summary>지금 얼마나 했는지(재료 수, 기분 좋은 괴물 수 등). 다 하면 Amount 이상.</summary>
        public static int Progress(SaveData save, RequestData r)
        {
            switch (r.Kind)
            {
                case RequestKind.DeliverMaterial: return save.MaterialCount(r.Material);
                case RequestKind.ShowMonster:
                    foreach (var m in save.Ranch) if (m.SpeciesId == r.SpeciesId) return 1;
                    return 0;
                case RequestKind.FeedMonsters:
                {
                    int n = 0;
                    foreach (var m in save.Ranch) if (m.LastFedDay == save.Day) n++;
                    return n;
                }
                default: return HappyCount(save);
            }
        }

        public static bool CanComplete(SaveData save, RequestData r)
        {
            return Progress(save, r) >= r.Amount;
        }

        /// <summary>다 했으면 보상을 주고 게시판에서 뗀다. 재료 의뢰는 재료를 가져간다. 의뢰인 이웃의 마음도 오른다.</summary>
        public static bool Complete(SaveData save, RequestData r)
        {
            int tier;
            FriendGift gift;
            return Complete(save, r, out tier, out gift);
        }

        /// <summary>Complete와 같고, 이웃 선물을 받았으면 단계(1~3)와 선물을 알려 준다(화면 알림용). 없으면 tier 0.</summary>
        public static bool Complete(SaveData save, RequestData r, out int giftTier, out FriendGift gift)
        {
            giftTier = 0;
            gift = default(FriendGift);
            if (!save.Requests.Contains(r) || !CanComplete(save, r)) return false;
            if (r.Kind == RequestKind.DeliverMaterial) save.AddMaterial(r.Material, -r.Amount);
            save.Coins += r.RewardCoins;
            if (r.RewardMaterialAmount > 0) save.AddMaterial(r.RewardMaterial, r.RewardMaterialAmount);
            save.Requests.Remove(r);
            save.RequestsDone++;
            ShepherdLevelRules.Gain(save, ShepherdLevelRules.RequestExp); // 게시판은 하루 한 번 바뀌어 되풀이로 올릴 수 없다
            giftTier = FriendshipRules.AddHeart(save, (NeighborId)r.Giver, out gift);
            return true;
        }

        /// <summary>오늘 이미 다른 의뢰로 바꿨는지(하루 한 번).</summary>
        public static bool SwappedToday(SaveData save)
        {
            return save.RequestSwapDay == save.Day && save.Day > 0;
        }

        /// <summary>
        /// 의뢰 하나를 바로 다른 의뢰로 바꾼다. 하루 한 번(게시판 전체). 같은 자리에 새 의뢰가 붙고,
        /// 바꾼 의뢰와 같은 종류·같은 대상은 다시 나오지 않는다. 바꿨으면 true.
        /// 왜 하루 한 번: 마음대로 바꾸면 쉬운 의뢰만 골라 받게 되어 의뢰가 목표 노릇을 못 한다.
        /// </summary>
        public static bool Swap(SaveData save, RequestData r)
        {
            if (SwappedToday(save)) return false;
            int index = save.Requests.IndexOf(r);
            if (index < 0) return false;
            save.Requests.RemoveAt(index);
            var random = new SeededRandom(save.Day * 9157 + 37 + save.RequestsDone);
            RequestData next = null;
            for (int guard = 0; guard < 40 && next == null; guard++)
            {
                var c = Make(save, random);
                if (c == null) continue;
                bool same = c.Kind == r.Kind && c.Material == r.Material && c.SpeciesId == r.SpeciesId;
                if (!same) next = c;
            }
            if (next == null)
            {
                // 바꿀 의뢰를 못 만들면 되돌린다(의뢰가 사라지지 않게).
                save.Requests.Insert(index, r);
                return false;
            }
            save.Requests.Insert(index, next);
            save.RequestSwapDay = save.Day;
            return true;
        }

        /// <summary>의뢰를 내려놓는다. 다음 아침에 빈 자리에 새 의뢰가 붙는다.</summary>
        public static bool Drop(SaveData save, RequestData r)
        {
            return save.Requests.Remove(r);
        }

        /// <summary>기분 좋은 목장 괴물 수(좋아하는 구역 또는 오늘 저녁 연주, 목장 수입 규칙과 같은 판단).</summary>
        public static int HappyCount(SaveData save)
        {
            var areas = BuildingRules.OpenAreas(save.LevelOf(BuildingId.Ranch));
            int n = 0;
            foreach (var m in save.Ranch)
            {
                var spec = MonsterCatalog.Get(m.SpeciesId);
                if (SerenadeRules.IsHappy(save, spec, areas)) n++;
            }
            return n;
        }

        /// <summary>
        /// 데려올 괴물 고르기. 아직 목장에 없는 종을 먼저 고른다(노리는 괴물을 찾아가는 핵심 재미를 돕는다).
        /// 사나운 괴물은 빼고, 첫 사흘은 처음 가진 피리로 달랠 수 있는 괴물만 고른다.
        /// </summary>
        private static string PickSpecies(SaveData save, IRandom random)
        {
            var pool = new List<string>();
            foreach (var spec in MonsterCatalog.All.Values)
            {
                // 사나운 괴물과 드문 괴물(전설 포함)은 부탁하지 않는다: 조건이 까다로워 오래 못 끝내는 의뢰가 된다.
                if (spec.IsFierce || spec.IsRare) continue;
                if (save.Day <= 3 && spec.LikedInstrument != Instrument.Flute) continue;
                if (!ReachableNow(save, spec)) continue;
                bool have = false;
                foreach (var m in save.Ranch) if (m.SpeciesId == spec.Id) { have = true; break; }
                if (!have) pool.Add(spec.Id);
            }
            // 모든 종이 이미 목장에 있으면 이 종류는 쉬어 간다(가만히 있어도 끝나는 의뢰는 재미가 없다).
            if (pool.Count == 0) return null;
            // Dictionary 순서에 기대지 않게 이름순으로 맞춘 뒤 뽑는다(같은 씨앗이면 같은 의뢰).
            pool.Sort(string.CompareOrdinal);
            return pool[(int)(random.NextDouble() * pool.Count)];
        }

        /// <summary>
        /// 지금 만나러 갈 수 있는 종인가: 사는 서식지 중 하나가 열려 있고, 목동 레벨이 그곳에 그 등급이 나올 레벨(RegionPlan.AppearLevel) 이상.
        /// 예전에는 잠긴 서식지(동굴 등)에만 사는 종이나 아직 안 나올 높은 등급을 부탁해, 며칠이고 끝낼 수 없는 의뢰가 붙었다.
        /// </summary>
        public static bool ReachableNow(SaveData save, MonsterSpec spec)
        {
            if (spec == null || spec.Habitats == null) return false;
            int level = ShepherdLevelRules.Level(save);
            foreach (var h in spec.Habitats)
                if (HabitatUnlockRules.IsOpen(save, h) && level >= RegionPlan.AppearLevel((int)h, spec.Grade)) return true;
            return false;
        }

        private static int CountOf(SaveData save, RequestKind kind)
        {
            int n = 0;
            foreach (var r in save.Requests) if (r.Kind == kind) n++;
            return n;
        }

        private static bool HasSame(SaveData save, RequestKind kind, CraftMaterial material, string speciesId)
        {
            foreach (var r in save.Requests)
            {
                if (r.Kind != kind) continue;
                if (kind == RequestKind.DeliverMaterial && r.Material != material) continue;
                if (kind == RequestKind.ShowMonster && r.SpeciesId != speciesId) continue;
                return true;
            }
            return false;
        }
    }
}
