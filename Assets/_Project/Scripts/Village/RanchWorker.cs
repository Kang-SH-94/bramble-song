// 역할: 작업대를 맡은 라비의 움직임. 작업대 앞에서 몸을 까딱이며 일하고, 나르는 라비는 작업대와 헛간 사이를 오가며, 노래하는 라비는 그루터기 위에서 노래한다.
// 붙이는 곳: RanchYard가 맡은 라비(PenMonster) 오브젝트에 붙인다. 걷기·서기 그림은 PenMonster가 맡고, 여기서는 무엇을 할지만 정한다.
// 실제 부품은 노래 기운으로 만든다(RanchWorkRules.Run). 이 움직임은 보여 주기만 하고 수를 바꾸지 않는다.
using System.Collections.Generic;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class RanchWorker : MonoBehaviour
    {
        [SerializeField, Tooltip("일하는 라비가 몸을 까딱이는 간격(초)")] private float beatSeconds = 0.9f;
        [SerializeField, Tooltip("나르는 라비가 짐을 싣고 내릴 때 멈추는 초")] private float loadSeconds = 0.9f;
        [SerializeField, Tooltip("등에 진 부품 그림 크기(타일)")] private float loadSize = 0.6f;
        [SerializeField, Tooltip("합주하러 오갈 때 걷는 빠르기 배수")] private float jamHurry = 2f;

        // 짐은 등에 얹혀 있어 늘 몸 앞에 그린다.
        private const int LoadOrder = 1;

        private PenMonster labi;
        private VillageContext ctx;
        private YardStation spot;
        private StationKind kind;
        private RanchStation station;
        private readonly List<float> path = new List<float>();
        private int step;
        private float wait, beat;
        private bool busy, toBarn, jamWalk;
        private StationKind hauling;
        private SpriteRenderer load;
        private float loadHeight;

        public void Setup(VillageContext context, PenMonster who, RanchStation at)
        {
            ctx = context;
            labi = who;
            station = at;
            kind = (StationKind)at.Kind;
            spot = RanchYardRules.Of(kind);
            who.SetWorker(this);
            transform.position = new Vector3(spot.WorkX, spot.WorkY, 0);
            Refresh();
            if (kind == StationKind.CarryPost) MakeLoad();
        }

        /// <summary>저장이 바뀌었을 때만 일하는지 다시 본다(매 프레임 표를 훑지 않게).</summary>
        public void Refresh() { busy = RanchYardRules.LooksBusy(ctx.Save, station); }

        private void MakeLoad()
        {
            var go = new GameObject("Load");
            go.transform.SetParent(transform, false);
            load = go.AddComponent<SpriteRenderer>();
            load.sortingOrder = LoadOrder;
            load.enabled = false;
            var body = GetComponent<SpriteRenderer>();
            loadHeight = body != null && body.sprite != null ? body.sprite.bounds.size.y * 0.62f : 0.6f;
        }

        /// <summary>PenMonster가 매 프레임 부른다(합주 중이 아닐 때).</summary>
        public void Tick()
        {
            if (step * 2 < path.Count)
            {
                if (labi.StepTo(new Vector2(path[step * 2], path[step * 2 + 1]), jamWalk ? jamHurry : 1f)) step++;
                if (step * 2 >= path.Count) Arrived();
                return;
            }
            if (kind == StationKind.CarryPost && busy)
            {
                wait -= Time.deltaTime;
                labi.StandAt(false, false);
                if (wait <= 0f) NextHaul();
                return;
            }
            beat -= Time.deltaTime;
            bool now = busy && beat <= 0f;
            if (now) beat = beatSeconds;
            labi.StandAt(spot.FaceLeft, now);
        }

        // ---- 나르기: 일하는 작업대 → 헛간 → 다음 작업대 ----

        private void NextHaul()
        {
            if (toBarn)
            {
                load.sprite = SpriteRegistry.Get(VillageGui.PartIcon(RanchWorkRules.RecipeOf(hauling).Out));
                if (load.sprite != null)
                {
                    float k = loadSize / Mathf.Max(0.01f, load.sprite.bounds.size.y);
                    load.transform.localScale = new Vector3(k, k, 1f);
                    // 그림 기준점이 가운데든 아래든 등 위에 얹히게 밑을 맞춘다
                    load.transform.localPosition = new Vector3(0, loadHeight - load.sprite.bounds.min.y * k, 0);
                }
                load.enabled = true;
                RanchYardRules.RouteToBarn(hauling, path);
                step = 0;
                return;
            }
            load.enabled = false;
            if (!PickNext()) { wait = 2f; return; }
            if (InYard()) GoAlongLane();
            else RanchYardRules.RouteFromBarn(hauling, path);
            step = 0;
        }

        private bool InYard() { return transform.position.y < RanchYardRules.LaneY + 1.2f; }

        // 처음 나설 때는 마당 안이라 헛간을 거치지 않고 통로로 바로 간다.
        private void GoAlongLane()
        {
            path.Clear();
            var at = RanchYardRules.Of(hauling);
            path.Add(transform.position.x); path.Add(RanchYardRules.LaneY);
            if (at.PickY != RanchYardRules.LaneY) { path.Add(17.5f); path.Add(RanchYardRules.LaneY); path.Add(17.5f); path.Add(-6f); }
            path.Add(at.PickX); path.Add(at.PickY);
        }

        /// <summary>부품을 만들고 있는 다음 작업대. 하나도 없으면 false.</summary>
        private bool PickNext()
        {
            var all = ctx.Save.RanchStations;
            int from = 0;
            for (int i = 0; i < all.Count; i++) if (all[i].Kind == (int)hauling) from = i + 1;
            for (int i = 0; i < all.Count; i++)
            {
                var st = all[(from + i) % all.Count];
                if (!RanchWorkRules.RecipeOf((StationKind)st.Kind).Makes || !RanchYardRules.LooksBusy(ctx.Save, st)) continue;
                hauling = (StationKind)st.Kind;
                return true;
            }
            return false;
        }

        private void Arrived()
        {
            path.Clear();
            step = 0;
            if (jamWalk) { jamWalk = false; return; }
            toBarn = !toBarn;
            wait = loadSeconds;
        }

        // ---- 목장 합주 ----

        /// <summary>합주에 불려 간다. 화면 밖 길은 건너뛰어 노래가 끝나기 전에 닿게 한다.</summary>
        public void LeaveForJam()
        {
            if (load != null) load.enabled = false;
            toBarn = false;
            RanchYardRules.RouteToPen(kind, path);
            jamWalk = true;
            step = 0;
            SkipHidden();
        }

        /// <summary>합주 자리로 걷는 중이면 한 걸음 걷고 true. 풀밭에 닿으면 false(이제 PenMonster가 자리로 데려간다).</summary>
        public bool WalkingToJam()
        {
            if (!jamWalk) return false;
            if (labi.StepTo(new Vector2(path[step * 2], path[step * 2 + 1]), jamHurry)) step++;
            if (step * 2 < path.Count) return true;
            Arrived();
            return false;
        }

        public void BackFromJam()
        {
            RanchYardRules.RouteFromPen(kind, path);
            jamWalk = true;
            step = 0;
        }

        // 화면에 안 보이는 길 끝까지 바로 옮긴다: 화면 가장자리 바로 밖에서 걸어 들어오는 것처럼 보인다.
        private void SkipHidden()
        {
            var cam = GameRoot.Instance != null ? GameRoot.Instance.WorldCamera : null;
            if (cam == null) return;
            while (step * 2 + 2 < path.Count && Hidden(cam, transform.position) && Hidden(cam, new Vector2(path[step * 2], path[step * 2 + 1])))
            {
                transform.position = new Vector3(path[step * 2], path[step * 2 + 1], 0);
                step++;
            }
        }

        private static bool Hidden(Camera cam, Vector2 at)
        {
            var v = cam.WorldToViewportPoint(at);
            return v.x < -0.05f || v.x > 1.05f || v.y < -0.1f || v.y > 1.05f;
        }
    }
}
