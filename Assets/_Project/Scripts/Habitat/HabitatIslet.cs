// 역할: 늪 작은 섬의 그림. 섬 바닥, 물가 말뚝, 놓은 판자 다리, 떠내려온 상자를 놓고 바꾼다.
// 붙이는 곳: 없음. HabitatController가 Begin에서 만든다(평범한 클래스). 자리와 규칙은 Logic/IsletRules.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class HabitatIslet
    {
        // 구운 바닥 위, 막힌 자리 바닥 그림(-55)과 사람 발밑 아래. 다리는 섬 가장자리를 덮는다.
        private const int GroundOrder = -60, BridgeOrder = -58;
        private const float BoxRange = 1.6f;

        public readonly Islet Spec;
        public bool Laid { get; private set; }
        public bool BoxOpened { get; private set; }
        public readonly Vector2 Shore, BoxPos;
        private readonly Transform root;
        private readonly SpriteRenderer box;

        private static string Key(string part) { return IsletAtlasTable.Prefix + part; }

        /// <summary>이 구역에 섬이 없으면 null.</summary>
        public static HabitatIslet Create(Transform parent, HabitatSpec habitat, HabitatLayout layout, SaveData save, HabitatZoneExtras extras)
        {
            var spec = IsletRules.For(habitat);
            return spec == null ? null : new HabitatIslet(parent, spec, layout, save, extras);
        }

        private HabitatIslet(Transform parent, Islet spec, HabitatLayout layout, SaveData save, HabitatZoneExtras extras)
        {
            Spec = spec;
            root = new GameObject("Islet").transform;
            root.SetParent(parent, false);
            Shore = new Vector2(spec.ShoreX, spec.ShoreY);
            // 섬 그림은 걷는 칸보다 사방으로 한 칸 넓다(물가 테)
            HabitatWorld.Place(root, Key("ground" + spec.Zone), new Vector2(spec.At.X + IsletRules.Width * 0.5f, spec.At.Y - 1)).sortingOrder = GroundOrder;
            Post(0, false);
            Post(0, true);
            BoxPos = new Vector2(spec.Box.X + 0.5f, spec.Box.Y + 0.2f);
            BoxOpened = IsletRules.BoxOpened(save, spec.Zone);
            box = HabitatWorld.Place(root, Key(BoxOpened ? "boxopen" : "box"), BoxPos);
            extras.Add(save, HabitatId.Swamp, spec.Zone, IsletRules.MossNode, TerrainNode.Moss, spec.Moss, Key("moss"));
            extras.Add(save, HabitatId.Swamp, spec.Zone, IsletRules.ReedNode, TerrainNode.Reed, spec.Reed, Key("reed"));
            if (IsletRules.Laid(save, spec.Zone)) Lay(layout);
        }

        /// <summary>다리 양 끝 말뚝. along = 물가에서 다리를 따라간 칸 수, far = 다리 폭의 반대쪽.</summary>
        private void Post(float along, bool far)
        {
            float side = far ? IsletRules.BridgeWide + 0.08f : -0.08f;
            var at = Spec.Vertical
                ? new Vector2(Spec.Bridge.X + side, Spec.Bridge.Y - 0.45f + along)
                : new Vector2(Spec.Bridge.X - 0.45f + along, Spec.Bridge.Y + side - 0.05f);
            HabitatWorld.Place(root, Key("post"), at);
        }

        /// <summary>다리를 놓아 보이고, 섬까지 걸을 수 있게 연다.</summary>
        public void Lay(HabitatLayout layout)
        {
            if (Laid) return;
            Laid = true;
            IsletRules.OpenWay(layout, Spec);
            var sprite = SpriteRegistry.Get(Key(Spec.Vertical ? "bridge_v" : "bridge_h"));
            var mid = new Vector2(Spec.Bridge.X + Spec.BridgeW * 0.5f, Spec.Bridge.Y + Spec.BridgeH * 0.5f);
            float tall = sprite != null ? sprite.bounds.size.y : Spec.BridgeH;
            HabitatWorld.Place(root, Key(Spec.Vertical ? "bridge_v" : "bridge_h"), new Vector2(mid.x, mid.y - tall * 0.5f)).sortingOrder = BridgeOrder;
            float end = IsletRules.BridgeLong + 0.9f;
            Post(end, false);
            Post(end, true);
        }

        public bool NearShore(Vector2 p) { return !Laid && Vector2.Distance(p, Shore) < IsletRules.ShoreRange; }
        public bool NearBox(Vector2 p) { return Laid && !BoxOpened && Vector2.Distance(p, BoxPos) < BoxRange; }

        public void OpenBox()
        {
            BoxOpened = true;
            box.sprite = SpriteRegistry.Get(Key("boxopen"));
        }

        /// <summary>물가 말뚝 위 말풍선 자리.</summary>
        public Vector2 ShoreTop { get { return Shore + new Vector2(0, 1.1f); } }
    }
}
