// 역할: 구역마다 있는 지형 재료 자리(조약돌·나무 수액·수정·이끼) 규칙.
//       하루 한 번 줍기, 저장 번호, 보상 양. 엔진 없는 규칙 코드라 EditMode 테스트로 지킨다.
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
        Reed = 4,    // 늪 작은 섬의 갈대 → 갈대
    }

    public static class ZoneGatherRules
    {
        /// <summary>기능 스위치: 끄면 재료 자리를 만들지 않는다(작업 규칙 9번).</summary>
        public static readonly bool Enabled = true;

        public const int NodesPerZone = 2;
        /// <summary>오늘 주운 자리 기록 번호: 덤불(0~47)·막힌 자리(50~58)와 겹치지 않게 60부터 구역마다 4칸.</summary>
        public const int NodeIndexBase = 60;
        public const int NodeStride = 4;
        /// <summary>없앤 노래 자리(확성기)의 기록 번호: 80 + 구역. 옛 저장에 남아 있을 수 있어 다른 것에 다시 쓰지 않는다.</summary>
        public const int OldSongSpotIndexBase = 80;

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
                case TerrainNode.Reed: return CraftMaterial.Reed;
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

        public static bool NodeTakenToday(SaveData save, HabitatId h, int zone, int n)
        {
            return VillageRules.IsSpotGathered(save, h, NodeIndex(zone, n));
        }

        /// <summary>재료 자리를 줍는다. 창고에 넣고 양을 돌려준다. 오늘 이미 주웠으면 0.</summary>
        public static int Gather(SaveData save, HabitatId h, int zone, int n, TerrainNode kind)
        {
            if (!VillageRules.MarkSpot(save, h, NodeIndex(zone, n))) return 0;
            int amount = n >= NodesPerZone ? IsletRules.NodeAmount : AmountOf(kind, zone); // 다리를 놓고 건너간 섬의 자리는 양이 정해져 있다
            save.AddMaterial(MaterialOf(kind), amount);
            return amount;
        }

        /// <summary>
        /// 재료 자리 두 곳과 빈터 한 곳을 고른다. 덤불·막힌 자리 다음에 골라서 그 자리들은 예전과 같다. 재료 자리는 땅 위 작은 것이라 지나간다.
        /// 빈터는 확성기 기둥이 서 있던 자리다. 고르기를 빼면 그 둘레에 나무·장식이 들어차 모든 구역 그림이 바뀌므로, 비워 두는 자리로만 남긴다.
        /// </summary>
        public static void Place(ZoneMap map, List<ZoneExit> exits, List<GridPoint> taken, out GridPoint[] nodes, out GridPoint clear, out bool hasClear)
        {
            var avoid = new List<GridPoint>(taken);
            var pick = ZoneRules.PickSpotsLoosening(map, exits, avoid, NodesPerZone + 1, 4);
            int nodeCount = System.Math.Min(NodesPerZone, pick.Count);
            nodes = new GridPoint[nodeCount];
            for (int i = 0; i < nodeCount; i++) nodes[i] = pick[i];
            hasClear = pick.Count > NodesPerZone;
            clear = hasClear ? pick[NodesPerZone] : new GridPoint(0, 0);
        }
    }
}
