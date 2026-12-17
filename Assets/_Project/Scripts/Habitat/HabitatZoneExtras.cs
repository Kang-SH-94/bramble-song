// 역할: 구역의 지형 재료 자리(조약돌·수액·수정·이끼)와 노래 자리(확성기 기둥) 그림을 놓고, 줍기·연주 결과를 보여 준다.
// 붙이는 곳: 없음 (HabitatController.Begin이 만든다). 판단(하루 한 번, 양)은 Logic/ZoneGatherRules.
// 왜: 덤불만 살피면 구역에서 할 일이 적다는 지적. 구역마다 지형에서 나는 재료와, 곡을 불면 숨은 자리를 알려 주는
//     노래 자리를 둬서 한 구역 안에서도 들를 곳을 늘린다.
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

        public readonly Node[] Nodes;
        private SpriteRenderer pole;
        private Vector2 polePos;
        private bool hasPole;
        private float ringUntil;
        private readonly Sprite[] ring = new Sprite[2];
        private Sprite poleIdle;

        private HabitatZoneExtras(int count) { Nodes = new Node[count]; }

        public static HabitatZoneExtras Create(Transform parent, HabitatSpec habitat, SaveData save)
        {
            var r = new HabitatZoneExtras(habitat.Nodes.Length);
            // 전용 부모 아래에만 그림을 둔다(다른 오브젝트의 자식을 건드리지 않게).
            var root = new GameObject("ZoneExtras").transform;
            root.SetParent(parent, false);
            for (int i = 0; i < habitat.Nodes.Length; i++)
            {
                var c = habitat.Nodes[i];
                var kind = habitat.NodeKinds[i % habitat.NodeKinds.Length];
                var n = new Node { Index = i, Kind = kind, Pos = new Vector2(c.X + 0.5f, c.Y + 0.3f) };
                n.Renderer = HabitatWorld.PlaceOr(root, ZoneGatherRules.SpriteKey(kind), HabitatWorld.Key(habitat.Id, "rock"), n.Pos);
                n.Taken = ZoneGatherRules.NodeTakenToday(save, habitat.Id, habitat.Zone, i);
                if (n.Taken) n.Renderer.color = TakenTint;
                r.Nodes[i] = n;
            }
            if (habitat.HasSongSpot)
            {
                r.hasPole = true;
                r.polePos = new Vector2(habitat.SongSpot.X + 0.5f, habitat.SongSpot.Y + 0.1f);
                r.pole = HabitatWorld.PlaceOr(root, "habitat.pole.speaker", "village.sign", r.polePos);
                r.poleIdle = r.pole.sprite;
                for (int i = 0; i < 2; i++) r.ring[i] = SpriteRegistry.Frame("habitat.pole.speaker", "ring", i);
            }
            return r;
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

        /// <summary>노래 자리(확성기 기둥)가 이 구역에 있는지와 그 자리. 이름표를 띄울 때 쓴다.</summary>
        public bool HasPole { get { return hasPole; } }
        public Vector2 PolePos { get { return polePos; } }

        public bool NearPole(Vector2 p)
        {
            return hasPole && Vector2.Distance(p, polePos) < ZoneGatherRules.SongRange;
        }

        public void Ring(float now)
        {
            ringUntil = now + 3f;
        }

        /// <summary>매 프레임: 노래가 울리는 동안 확성기 고리를 번갈아 보인다(할당 없음).</summary>
        public void UpdateVisuals(float now)
        {
            if (!hasPole) return;
            var sp = now < ringUntil ? ring[(int)(now * 4) % 2] : poleIdle;
            if (pole.sprite != sp) pole.sprite = sp;
        }
    }
}
