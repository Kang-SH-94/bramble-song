// 역할: 수집 기록(오래 가는 목표) 규칙. 괴물을 여러 종 친구로 만들거나 의뢰를 많이 마치면 한 번씩 보상을 받는다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 의뢰 게시판 창의 "수집 기록" 탭이 부른다.
// 왜: 핵심 재미(노리는 괴물을 찾아가 달래기)에 긴 목표를 준다. 참고: Pokémon 도감 보상, Stardew Valley 박물관 기증 보상.
using System;

namespace BrambleSong.Logic
{
    /// <summary>수집 기록 번호. 저장에 숫자로 들어가므로 끝에만 추가한다(작업 규칙 9번).</summary>
    public enum MilestoneId
    {
        Species3 = 0,
        Species5 = 1,
        Species7 = 2,
        SpeciesAll = 3,
        FirstFierce = 4,
        FirstVariant = 5,
        Requests5 = 6,
        Requests15 = 7,
        AllInstruments = 8,
        Serenades10 = 9,
        FriendsAll = 10,
        BestFriend = 11,
    }

    public struct MilestoneDef
    {
        public MilestoneId Id;
        public int Target;
        public int RewardCoins;
        public CraftMaterial RewardMaterial;
        /// <summary>0이면 재료 보상 없음.</summary>
        public int RewardAmount;

        public MilestoneDef(MilestoneId id, int target, int coins, CraftMaterial material, int amount)
        {
            Id = id; Target = target; RewardCoins = coins; RewardMaterial = material; RewardAmount = amount;
        }
    }

    public static class MilestoneRules
    {
        /// <summary>보여 주는 순서대로. 보상은 그 무렵 건물 한 단계 값쯤(너무 크면 성장이 빨라진다).</summary>
        public static readonly MilestoneDef[] All =
        {
            new MilestoneDef(MilestoneId.Species3, 3, 30, CraftMaterial.Stone, 3),
            new MilestoneDef(MilestoneId.Species5, 5, 50, CraftMaterial.Moss, 3),
            new MilestoneDef(MilestoneId.Species7, 7, 80, CraftMaterial.Fang, 2),
            new MilestoneDef(MilestoneId.SpeciesAll, 0, 150, CraftMaterial.Fang, 3),
            new MilestoneDef(MilestoneId.FirstFierce, 1, 60, CraftMaterial.Wood, 4),
            new MilestoneDef(MilestoneId.FirstVariant, 1, 40, CraftMaterial.Reed, 4),
            new MilestoneDef(MilestoneId.Requests5, 5, 40, CraftMaterial.Stone, 3),
            new MilestoneDef(MilestoneId.Requests15, 15, 100, CraftMaterial.Fang, 2),
            // 음악·마을 기록: 악기 셋 모두, 저녁 연주 10번, 이웃 넷 모두 ♥3, 한 이웃과 ♥9.
            new MilestoneDef(MilestoneId.AllInstruments, 3, 80, CraftMaterial.Moss, 3),
            new MilestoneDef(MilestoneId.Serenades10, 10, 60, CraftMaterial.Reed, 4),
            new MilestoneDef(MilestoneId.FriendsAll, 4, 80, CraftMaterial.Stone, 4),
            new MilestoneDef(MilestoneId.BestFriend, FriendshipRules.MaxHearts, 100, CraftMaterial.Fang, 2),
        };

        public static MilestoneDef Get(MilestoneId id)
        {
            foreach (var d in All) if (d.Id == id) return d;
            throw new ArgumentException("수집 기록 없음: " + id);
        }

        /// <summary>목표 수. "모든 종"은 사나운 괴물을 뺀 종 수(괴물이 늘면 따라 는다).</summary>
        public static int TargetOf(MilestoneDef d)
        {
            if (d.Id != MilestoneId.SpeciesAll) return d.Target;
            int n = 0;
            foreach (var s in MonsterCatalog.All.Values) if (!s.IsFierce) n++;
            return n;
        }

        public static int Progress(SaveData save, MilestoneDef d)
        {
            switch (d.Id)
            {
                case MilestoneId.Species3:
                case MilestoneId.Species5:
                case MilestoneId.Species7:
                case MilestoneId.SpeciesAll:
                {
                    // 친해진 적 있는 순한 괴물 종 수(도감의 Caught). 팔아도 기록은 남는다.
                    int n = 0;
                    foreach (var e in save.Dex)
                    {
                        if (!e.Caught) continue;
                        var spec = MonsterCatalog.Get(e.SpeciesId);
                        if (spec != null && !spec.IsFierce) n++;
                    }
                    return n;
                }
                case MilestoneId.FirstFierce:
                {
                    foreach (var e in save.Dex)
                    {
                        var spec = e.Caught ? MonsterCatalog.Get(e.SpeciesId) : null;
                        if (spec != null && spec.IsFierce) return 1;
                    }
                    return 0;
                }
                case MilestoneId.FirstVariant:
                    foreach (var m in save.Ranch) if (m.IsVariant) return 1;
                    return 0;
                case MilestoneId.AllInstruments: return save.OwnedInstruments.Count;
                case MilestoneId.Serenades10: return save.SerenadesDone;
                case MilestoneId.FriendsAll:
                {
                    int n = 0;
                    for (int i = 0; i < NeighborRules.Count; i++)
                        if (FriendshipRules.Hearts(save, (NeighborId)i) >= FriendshipRules.HeartsPerGift) n++;
                    return n;
                }
                case MilestoneId.BestFriend:
                {
                    int best = 0;
                    for (int i = 0; i < NeighborRules.Count; i++) best = Math.Max(best, FriendshipRules.Hearts(save, (NeighborId)i));
                    return best;
                }
                default:
                    return save.RequestsDone;
            }
        }

        public static bool IsClaimed(SaveData save, MilestoneId id)
        {
            return save.ClaimedMilestones.Contains((int)id);
        }

        public static bool CanClaim(SaveData save, MilestoneDef d)
        {
            return !IsClaimed(save, d.Id) && Progress(save, d) >= TargetOf(d);
        }

        /// <summary>받을 수 있는 기록 수(게시판 이름표용).</summary>
        public static int ClaimableCount(SaveData save)
        {
            int n = 0;
            foreach (var d in All) if (CanClaim(save, d)) n++;
            return n;
        }

        /// <summary>보상을 한 번만 준다.</summary>
        public static bool Claim(SaveData save, MilestoneId id)
        {
            var d = Get(id);
            if (!CanClaim(save, d)) return false;
            save.ClaimedMilestones.Add((int)id);
            save.Coins += d.RewardCoins;
            if (d.RewardAmount > 0) save.AddMaterial(d.RewardMaterial, d.RewardAmount);
            return true;
        }
    }
}
