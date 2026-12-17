// 역할: 구역의 나가는 길(마을로, 더 깊은 구역으로, 샛길) 표시 그림(이정표·가로등)을 놓고, 플레이어 곁의 나가는 길을 찾는다.
// 붙이는 곳: 없음 (HabitatController.Begin이 만든다). 길 자체는 땅 그림(HabitatTerrain)이 흙길로 그린다.
// 왜: 예전 출구는 잔디 위 표지판 하나라 "어디로 나가는 길"인지 어색했다. 이제 길이 숲 틈으로 이어지고,
//     갈림목에 이정표(마을은 가로등도)를 세워 멀리서도 알아보게 한다(작업 규칙 10번: 눈에 띄는 입구).
using System.Collections.Generic;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class HabitatExits
    {
        /// <summary>나가는 길 끝에서 이 거리(타일) 안이면 [E]로 나간다.</summary>
        public const float UseRange = 2.4f;

        public readonly List<ZoneExit> Exits = new List<ZoneExit>();
        /// <summary>샛길 곁에서 아는 악보 곡을 불어 이번 방문에 연 샛길.</summary>
        public bool SideOpened;

        // 막힌 길(바위·진흙 등) 앞에 놓은 막힘 그림. 동료로 열 수 있으면 열린 그림으로 바꾼다(RefreshLocks).
        private readonly List<SpriteRenderer> lockRenderers = new List<SpriteRenderer>();
        private readonly List<ZoneExit> lockExits = new List<ZoneExit>();

        public static HabitatExits Create(Transform parent, HabitatSpec habitat)
        {
            var r = new HabitatExits();
            var root = new GameObject("Exits").transform;
            root.SetParent(parent, false);
            if (habitat.Map == null)
            {
                // 옛 한 판(구역 끔): 아래 가운데 출구 하나.
                r.Exits.Add(new ZoneExit { Kind = ZoneExitKind.Village, At = new GridPoint(HabitatCatalog.Entrance.X, 0), Side = 0, ToHabitat = habitat.Id, ToZone = -1 });
                var old = HabitatWorld.Place(root, HabitatWorld.Key(habitat.Id, "exit"), new Vector2(HabitatCatalog.Entrance.X + 0.5f, HabitatCatalog.Entrance.Y - 0.6f));
                old.sortingOrder = -50;
                return r;
            }
            foreach (var e in habitat.Exits)
            {
                r.Exits.Add(e);
                // 이정표는 길 옆(길 폭 바깥 한 칸), 가장자리에서 세 칸 안쪽에 선다.
                Vector2 at = SignSpot(e);
                switch (e.Kind)
                {
                    case ZoneExitKind.Village:
                        HabitatWorld.PlaceOr(root, "habitat.sign.home", "village.sign", at);
                        HabitatWorld.PlaceOr(root, "habitat.lamp", "village.sign", at + new Vector2(-4f, 0.4f));
                        break;
                    case ZoneExitKind.Next:
                    case ZoneExitKind.Back: // 앞 구역으로 돌아가는 길도 구역 이정표(이름표가 어디로 가는지 알려 준다)
                        HabitatWorld.PlaceOr(root, "habitat.sign.next", "village.sign", at);
                        break;
                    default:
                        HabitatWorld.PlaceOr(root, e.Side == 2 ? "habitat.sign.side.left" : "habitat.sign.side", "village.sign", at);
                        break;
                }
                if (e.Locked)
                {
                    // 막힌 길에는 막은 물건(무거운 바위 등)을 길 끝에 실제로 그린다. 예전엔 그림 없이
                    // "무거운 바위예요" 글만 떠서 무엇이 막는지 보이지 않았다(사용자 지적, 작업 규칙 10번: 막는 물체는 보여야 한다).
                    var sr = HabitatWorld.Place(root, GateRules.SpriteKey(e.LockKind, e.At.X, e.At.Y), LockSpot(e));
                    if (GateRules.Footprint(e.LockKind) == 0 || e.LockKind == GateKind.DeepMud) sr.sortingOrder = -55; // 바닥에 붙은 그림
                    r.lockRenderers.Add(sr);
                    r.lockExits.Add(e);
                }
            }
            return r;
        }

        /// <summary>막힌 길의 막힘 그림 자리: 길(폭 2칸) 가운데, 가장자리에서 한 칸 안쪽. 목동은 그 앞에서 [E]로 살핀다.</summary>
        public static Vector2 LockSpot(ZoneExit e)
        {
            switch (e.Side)
            {
                case 0: return new Vector2(e.At.X + 1f, e.At.Y + 0.4f);
                case 1: return new Vector2(e.At.X + 1f, e.At.Y - 0.9f);
                case 2: return new Vector2(e.At.X + 0.9f, e.At.Y + 0.6f);
                default: return new Vector2(e.At.X + 0.1f, e.At.Y + 0.6f);
            }
        }

        /// <summary>동료로 열 수 있는 막힌 길은 열린(밀려난) 그림으로 바꾼다. 동료가 정해진 뒤 한 번 부른다.</summary>
        public void RefreshLocks(PartyInfo party)
        {
            for (int i = 0; i < lockExits.Count; i++)
            {
                var e = lockExits[i];
                if (!GateRules.CanOpen(e.LockKind, party)) continue;
                var open = SpriteRegistry.Get(GateRules.SpriteKey(e.LockKind, e.At.X, e.At.Y) + ".open.0");
                if (open != null) lockRenderers[i].sprite = open;
            }
        }

        public static Vector2 SignSpot(ZoneExit e)
        {
            var c = ZoneRules.SignCell(e);
            return new Vector2(c.X + 0.5f, c.Y + 0.2f);
        }

        /// <summary>플레이어 곁의 나가는 길(없으면 null). 길 끝 칸 가운데와의 거리로 잰다.</summary>
        public ZoneExit Near(Vector2 p)
        {
            ZoneExit best = null;
            float bd = UseRange;
            for (int i = 0; i < Exits.Count; i++)
            {
                var e = Exits[i];
                float d = Vector2.Distance(p, new Vector2(e.At.X + 0.5f, e.At.Y + 0.5f));
                if (d < bd) { bd = d; best = e; }
            }
            return best;
        }

        /// <summary>샛길 이정표 곁(악보 곡을 불면 열리는 거리)인 샛길. 없으면 null.</summary>
        public ZoneExit SideNear(Vector2 p, float range)
        {
            for (int i = 0; i < Exits.Count; i++)
            {
                var e = Exits[i];
                if (e.Kind != ZoneExitKind.Side) continue;
                if (Vector2.Distance(p, new Vector2(e.At.X + 0.5f, e.At.Y + 0.5f)) < range) return e;
            }
            return null;
        }
    }
}
