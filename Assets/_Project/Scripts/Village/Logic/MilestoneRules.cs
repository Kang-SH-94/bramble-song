// 역할: 수집 기록(오래 가는 목표) 규칙. 괴물을 여러 종 친구로 만들거나 의뢰를 많이 마치면 한 번씩 보상(멜 + 실타래)을 받는다.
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
        // 라비 100종 기준 종 수 기록(재화 개편). 저장에 숫자가 들어가므로 끝에만 더한다.
        Species10 = 12,
        Species20 = 13,
        Species30 = 14,
        Species50 = 15,
        Species75 = 16,
        Species100 = 17,
    }

    public struct MilestoneDef
    {
        public MilestoneId Id;
        public int Target;
        public int RewardCoins;
        public CraftMaterial RewardMaterial;
        /// <summary>0이면 재료 보상 없음. 지금 표는 모두 0이다(아래 All 설명).</summary>
        public int RewardAmount;
        /// <summary>실타래(옷장 꾸밈 재화, WardrobeRules) 보상.</summary>
        public int RewardThreads;

        public MilestoneDef(MilestoneId id, int target, int coins, CraftMaterial material, int amount)
        {
            Id = id; Target = target; RewardCoins = coins; RewardMaterial = material; RewardAmount = amount; RewardThreads = 0;
        }

        /// <summary>멜 + 실타래 보상(재료 없음).</summary>
        public MilestoneDef(MilestoneId id, int target, int coins, int threads)
        {
            Id = id; Target = target; RewardCoins = coins; RewardMaterial = CraftMaterial.Wood; RewardAmount = 0; RewardThreads = threads;
        }
    }

    public static class MilestoneRules
    {
        /// <summary>
        /// 보여 주는 순서대로. 멜은 그 무렵 건물 한 단계 값보다 작게, 재료는 주지 않고 실타래(꾸밈 재화)를 준다.
        /// 왜: 예전 보상(30~150멜 + 재료)이 건물 1단계 값(12~25멜)보다 컸고, 아직 안 연 지역에서만 나는 이끼·송곳니까지 줘서
        ///     목동 레벨·지역 순서(HabitatUnlockRules)를 건너뛰게 했다(사용자 지적). 실타래 합은 36개(색 하나 2개).
        /// </summary>
        public static readonly MilestoneDef[] All =
        {
            new MilestoneDef(MilestoneId.Species3, 3, 15, 1),
            new MilestoneDef(MilestoneId.Species5, 5, 25, 1),
            new MilestoneDef(MilestoneId.Species7, 7, 40, 2),
            // 라비가 100종까지 늘어날 것을 보고 긴 목표를 둔다. 늦게 이루는 만큼 멜이 크지만 그때 건물·장비 값(재화 개편)보다는 작다.
            new MilestoneDef(MilestoneId.Species10, 10, 45, 1),
            new MilestoneDef(MilestoneId.Species20, 20, 60, 2),
            new MilestoneDef(MilestoneId.Species30, 30, 80, 2),
            new MilestoneDef(MilestoneId.Species50, 50, 110, 3),
            new MilestoneDef(MilestoneId.Species75, 75, 150, 3),
            new MilestoneDef(MilestoneId.Species100, 100, 200, 5),
            new MilestoneDef(MilestoneId.SpeciesAll, 0, 75, 3),
            new MilestoneDef(MilestoneId.FirstFierce, 1, 30, 2),
            new MilestoneDef(MilestoneId.FirstVariant, 1, 20, 1),
            new MilestoneDef(MilestoneId.Requests5, 5, 20, 1),
            new MilestoneDef(MilestoneId.Requests15, 15, 50, 2),
            // 음악·마을 기록: 악기 셋 모두, 저녁 연주 10번, 이웃 넷 모두 ♥3, 한 이웃과 ♥9.
            new MilestoneDef(MilestoneId.AllInstruments, 3, 40, 2),
            new MilestoneDef(MilestoneId.Serenades10, 10, 30, 1),
            new MilestoneDef(MilestoneId.FriendsAll, 4, 40, 2),
            new MilestoneDef(MilestoneId.BestFriend, FriendshipRules.MaxHearts, 50, 2),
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
                case MilestoneId.Species10:
                case MilestoneId.Species20:
                case MilestoneId.Species30:
                case MilestoneId.Species50:
                case MilestoneId.Species75:
                case MilestoneId.Species100:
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
            // 옷장 전 저장이면 먼저 지난 기록의 실타래를 채운다(이번 기록이 두 번 세지지 않게 목록에 넣기 전에).
            WardrobeRules.InitFromProgress(save);
            save.ClaimedMilestones.Add((int)id);
            save.Coins += d.RewardCoins;
            if (d.RewardAmount > 0) save.AddMaterial(d.RewardMaterial, d.RewardAmount);
            save.Threads += d.RewardThreads;
            return true;
        }

        /// <summary>
        /// 창에 보일 차례(All의 번호)를 order에 채운다: 받을 수 있는 것 → 아직 진행 중 → 받은 것. 같은 묶음 안은 표 차례.
        /// 왜: 다 채운 기록이 목록 아래에 묻혀 받기를 놓쳤다(사용자 테스트 12-20). order는 화면이 미리 만든 배열을 다시 써서 매번 새로 만들지 않는다.
        /// </summary>
        public static void DisplayOrder(SaveData save, int[] order)
        {
            int k = 0;
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < All.Length; i++)
                {
                    var d = All[i];
                    int group = CanClaim(save, d) ? 0 : IsClaimed(save, d.Id) ? 2 : 1;
                    if (group == pass) order[k++] = i;
                }
        }

        /// <summary>받을 수 있는 기록을 모두 받는다. 받은 수와 합친 멜·실타래를 돌려준다.</summary>
        public static int ClaimAll(SaveData save, out int coins, out int threads)
        {
            int n = 0;
            coins = 0;
            threads = 0;
            foreach (var d in All)
            {
                if (!Claim(save, d.Id)) continue;
                n++;
                coins += d.RewardCoins;
                threads += d.RewardThreads;
            }
            return n;
        }
    }
}
