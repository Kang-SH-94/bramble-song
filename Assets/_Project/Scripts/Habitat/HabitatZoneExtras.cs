// 역할: 구역의 지형 재료 자리(조약돌·수액·수정·이끼)그림을 놓고, 주운 자리를 흐리게 보여 준다.
// 붙이는 곳: 없음 (HabitatController.Begin이 만든다). 판단(하루 한 번, 양)은 Logic/ZoneGatherRules.
// 왜: 덤불만 살피면 구역에서 할 일이 적다는 지적. 구역마다 지형에서 나는 재료를 둬서 한 구역 안에서도 들를 곳을 늘린다.
using System.Collections.Generic;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class HabitatZoneExtras
    {
        /// <summary>재료 자리에서 이 거리(타일) 안이면 [E]로 줍는다.</summary>
        public const float UseRange = 1.6f;

        public sealed class Node
        {
            public int Index;
            public TerrainNode Kind;
            public Vector2 Pos;
            public SpriteRenderer Renderer;
            public bool Taken;
        }

        public readonly List<Node> Nodes = new List<Node>();
        private Transform root;

        private HabitatZoneExtras() { }

        public static HabitatZoneExtras Create(Transform parent, HabitatSpec habitat, SaveData save)
        {
            var r = new HabitatZoneExtras();
            // 전용 부모 아래에만 그림을 둔다(다른 오브젝트의 자식을 건드리지 않게).
            var root = new GameObject("ZoneExtras").transform;
            root.SetParent(parent, false);
            r.root = root;
            for (int i = 0; i < habitat.Nodes.Length; i++)
            {
                var c = habitat.Nodes[i];
                var kind = habitat.NodeKinds[i % habitat.NodeKinds.Length];
                var n = new Node { Index = i, Kind = kind, Pos = new Vector2(c.X + 0.5f, c.Y + 0.3f) };
                n.Renderer = HabitatWorld.PlaceOr(root, ZoneGatherRules.SpriteKey(kind), HabitatWorld.Key(habitat.Id, "rock"), n.Pos);
                n.Taken = ZoneGatherRules.NodeTakenToday(save, habitat.Id, habitat.Zone, i);
                if (n.Taken) n.Renderer.color = TakenTint;
                r.Nodes.Add(n);
            }
            return r;
        }

        /// <summary>구역 자리 말고 따로 놓는 재료 자리(늪 작은 섬). index는 그 구역 재료 기록 번호.</summary>
        public void Add(SaveData save, HabitatId habitat, int zone, int index, TerrainNode kind, GridPoint cell, string sprite)
        {
            var n = new Node { Index = index, Kind = kind, Pos = new Vector2(cell.X + 0.5f, cell.Y + 0.3f) };
            n.Renderer = HabitatWorld.Place(root, sprite, n.Pos);
            n.Taken = ZoneGatherRules.NodeTakenToday(save, habitat, zone, index);
            if (n.Taken) n.Renderer.color = TakenTint;
            Nodes.Add(n);
        }

        /// <summary>주운 자리는 흐리게(오늘은 더 없다는 표시).</summary>
        private static readonly Color TakenTint = new Color(0.7f, 0.7f, 0.7f);

        /// <summary>곁에 있는, 아직 안 주운 재료 자리. 없으면 null.</summary>
        public Node NearNode(Vector2 p)
        {
            foreach (var n in Nodes)
                if (!n.Taken && Vector2.Distance(p, n.Pos) < UseRange) return n;
            return null;
        }

        public void MarkTaken(Node n)
        {
            n.Taken = true;
            n.Renderer.color = TakenTint;
        }
    }
}
