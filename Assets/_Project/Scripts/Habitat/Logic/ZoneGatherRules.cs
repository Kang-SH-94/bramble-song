// 역할: 구역마다 있는 지형 재료 자리(조약돌·나무 수액·수정·이끼)와 구역 노래 자리(확성기 기둥) 규칙.
//       하루 한 번 줍기/연주, 저장 번호, 보상 양. 엔진 없는 규칙 코드라 EditMode 테스트로 지킨다.
// 붙이는 곳: 없음(정적 함수). HabitatController·HabitatZoneExtras가 부른다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>지형 재료 자리 종류. 저장·그림 키에 쓰므로 끝에만 더한다.</summary>
    public enum TerrainNode
    {
        Pebbles = 0, // 개울 조약돌 → 돌
        Sap = 1,     // 나무 수액 → 나무
        Crystal = 2, // 굴 수정 → 돌(많이)
        Moss = 3,    // 늪 이끼 → 이끼
    }

    public static class ZoneGatherRules
    {
        /// <summary>기능 스위치: 끄면 재료 자리·노래 자리를 만들지 않는다(작업 규칙 9번).</summary>
        public static readonly bool Enabled = true;

        public const int NodesPerZone = 2;
        /// <summary>오늘 주운 자리 기록 번호: 덤불(0~47)·막힌 자리(50~58)와 겹치지 않게 60부터 구역마다 4칸.</summary>
        public const int NodeIndexBase = 60;
        public const int NodeStride = 4;
        /// <summary>노래 자리 기록 번호: 80 + 구역.</summary>
        public const int SongSpotIndexBase = 80;
        /// <summary>노래 자리 곁에서 연주해야 하는 거리(칸).</summary>
        public const float SongRange = 3.5f;
        /// <summary>노래 자리가 숨은 자리를 흔들어 보여 주는 시간(초).</summary>
        public const float RevealSeconds = 25f;

        /// <summary>
        /// 노래 자리 노래가 흔들어 보여 줄 덤불인지: 숨은 라비가 있거나, 아직 안 읽은 라비 흔적이 있는 덤불만.
        /// 왜: 재료만 남은 보통 덤불까지 모두 흔들려 숨은 자리를 찾는 뜻이 없었다(사용자 지적). 재료는 E로 살피면 된다.
        /// </summary>
        public static bool PoleReveals(bool hasActiveTarget, bool hasTrace, bool examined)
        {
            return hasActiveTarget || (hasTrace && !examined);
        }
        /// <summary>노래 자리 노래가 덤불을 보여 주는 방식.</summary>
        public enum PoleReveal { None = 0, Labi = 1, Trace = 2 }

        /// <summary>
        /// 숨은 라비 덤불은 흔들림(라비가 있을 때와 같은 표현), 흔적만 있는 덤불은 흔들지 않고 초록빛만 돈다.
        /// 왜: 흔적 덤불까지 똑같이 흔들려 라비가 숨은 줄 알았다(사용자 테스트 12-20, 확성기 노래 뒤 덤불이 다 흔들림).
        /// </summary>
        public static PoleReveal PoleRevealOf(bool hasActiveTarget, bool hasTrace, bool examined)
        {
            if (hasActiveTarget) return PoleReveal.Labi;
            return hasTrace && !examined ? PoleReveal.Trace : PoleReveal.None;
        }

        /// <summary>노래 자리 연주 보상 멜(구역이 깊을수록 조금 더).</summary>
        public const int SongCoins = 3;

        /// <summary>서식지 구역의 재료 자리 두 곳 종류: 첫째는 그 서식지 대표, 둘째는 이웃 지형.</summary>
        public static TerrainNode[] NodesOf(HabitatId h)
        {
            switch (h)
            {
                case HabitatId.Glade: return new[] { TerrainNode.Sap, TerrainNode.Pebbles };
                case HabitatId.Spring: return new[] { TerrainNode.Pebbles, TerrainNode.Moss };
                case HabitatId.Swamp: return new[] { TerrainNode.Moss, TerrainNode.Sap };
                default: return new[] { TerrainNode.Crystal, TerrainNode.Pebbles };
            }
        }

        public static CraftMaterial MaterialOf(TerrainNode n)
        {
            switch (n)
            {
                case TerrainNode.Sap: return CraftMaterial.Wood;
                case TerrainNode.Moss: return CraftMaterial.Moss;
                default: return CraftMaterial.Stone;
            }
        }

        /// <summary>
        /// 한 번 줍는 양: 기본 1, 수정은 2, 구역이 깊을수록 1씩 더(깊이 들어갈 이유).
        /// 12-17 재화 개편으로 1씩 줄였다(덤불 재료와 함께 너무 빨리 쌓였다).
        /// </summary>
        public static int AmountOf(TerrainNode n, int zone)
        {
            // 12-21 목장 일: 깊이 덤을 두 구역마다 1로 줄였다(재료가 크게 남았다, 가상 테스트). 깊이 갈 이유는 남긴다.
            return (n == TerrainNode.Crystal ? 2 : 1) + (System.Math.Max(0, zone) + 1) / 2;
        }

        public static string SpriteKey(TerrainNode n)
        {
            return "habitat.node." + n.ToString().ToLowerInvariant();
        }

        public static int NodeIndex(int zone, int n) { return NodeIndexBase + zone * NodeStride + n; }
        public static int SongIndex(int zone) { return SongSpotIndexBase + zone; }

        public static bool NodeTakenToday(SaveData save, HabitatId h, int zone, int n)
        {
            return VillageRules.IsSpotGathered(save, h, NodeIndex(zone, n));
        }

        /// <summary>재료 자리를 줍는다. 창고에 넣고 양을 돌려준다. 오늘 이미 주웠으면 0.</summary>
        public static int Gather(SaveData save, HabitatId h, int zone, int n, TerrainNode kind)
        {
            if (!VillageRules.MarkSpot(save, h, NodeIndex(zone, n))) return 0;
            int amount = AmountOf(kind, zone);
            save.AddMaterial(MaterialOf(kind), amount);
            return amount;
        }

        /// <summary>
        /// 노래 자리에서 "R 악기 꺼내 곡 부르기" 말풍선을 띄울지. 노래 자리는 악보 곡을 불어야 퍼지는데,
        /// 아는 곡이 없을 때도 말풍선이 떠서 무엇을 하는 자리인지 헷갈렸다(사용자 질문). 곡이 없으면 이름표로만 알린다.
        /// </summary>
        public static bool ShowPolePrompt(int knownSongCount, bool playedToday)
        {
            return knownSongCount > 0 && !playedToday;
        }

        public static bool SongPlayedToday(SaveData save, HabitatId h, int zone)
        {
            return VillageRules.IsSpotGathered(save, h, SongIndex(zone));
        }

        /// <summary>노래 자리에서 곡을 불었다: 오늘 처음이면 멜을 주고 그 값을, 이미 불었으면 0.</summary>
        public static int PlaySong(SaveData save, HabitatId h, int zone)
        {
            if (!VillageRules.MarkSpot(save, h, SongIndex(zone))) return 0;
            int coins = SongCoins + System.Math.Max(0, zone);
            save.Coins += coins;
            return coins;
        }

        /// <summary>
        /// 재료 자리 두 곳과 노래 자리 한 곳을 고른다. 덤불·막힌 자리 다음에 골라서 그 자리들은 예전과 같다.
        /// 노래 자리는 기둥이라 막힌다(작업 규칙 10번). 재료 자리는 땅 위 작은 것이라 지나간다.
        /// </summary>
        public static void Place(ZoneMap map, List<ZoneExit> exits, List<GridPoint> taken, out GridPoint[] nodes, out GridPoint song, out bool hasSong)
        {
            var avoid = new List<GridPoint>(taken);
            var pick = ZoneRules.PickSpotsLoosening(map, exits, avoid, NodesPerZone + 1, 4);
            int nodeCount = System.Math.Min(NodesPerZone, pick.Count);
            nodes = new GridPoint[nodeCount];
            for (int i = 0; i < nodeCount; i++) nodes[i] = pick[i];
            hasSong = pick.Count > NodesPerZone;
            song = hasSong ? pick[NodesPerZone] : new GridPoint(0, 0);
        }
    }
}
