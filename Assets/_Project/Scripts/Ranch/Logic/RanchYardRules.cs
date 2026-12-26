// 역할: 목장 작업 마당의 자리 표. 작업대마다 어디에 서고, 맡은 라비가 어디서 일하고, 짐 나르는 라비가 어느 길로 다니는지 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 그림은 RanchYard, 라비 움직임은 RanchWorker, 일 규칙은 RanchWorkRules.
// 왜 종류마다 자리를 정해 두나: 같은 작업대는 한 대뿐이라 늘 같은 자리에 있어야 목장이 눈에 익는다. 저장 형식도 안 바뀐다.
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>작업대 하나의 자리(타일). X·Y = 그림 밑동 가운데.</summary>
    public struct YardStation
    {
        public StationKind Kind;
        public float X, Y;
        /// <summary>막히는 반폭. 0이면 밟고 지나간다(먹이밭).</summary>
        public float HalfWidth;
        /// <summary>맡은 라비가 서는 자리와 보는 쪽.</summary>
        public float WorkX, WorkY;
        public bool FaceLeft;
        /// <summary>나르는 라비가 짐을 싣는 자리(가운데 통로 쪽).</summary>
        public float PickX, PickY;
    }

    /// <summary>작업대 위 표시: 왜 쉬는지 그림 하나로 알린다.</summary>
    public enum YardSign { None = 0, Progress = 1, NeedLabi = 2, NeedEnergy = 3, NeedFood = 4, NeedInput = 5, Full = 6 }

    [NoAutoStaticsCleanup] // 정적 칸은 바뀌지 않는 자리 표뿐이라 빠른 Play에서 남아도 된다
    public static class RanchYardRules
    {
        /// <summary>기능 스위치(작업 규칙 9번): 끄면 마당에 작업대가 없고, 맡은 라비도 풀밭에서 논다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>작업대 가장자리에서 이 거리(타일) 안이면 "일 맡기기"가 뜬다. 옆에 선 라비 바깥쪽에서도 닿게 라비 폭만큼 넉넉하다(여럿이면 가장 가까운 것).</summary>
        public const float Reach = 1.6f;

        /// <summary>뒤 줄과 앞줄 사이 통로 높이. 나르는 라비와 목동이 이 줄로 다닌다.</summary>
        public const float LaneY = -9.25f;

        private static readonly YardStation[] Stations =
        {
            S(StationKind.Saw, 13.0f, -8.1f, 1.15f, 14.75f, -8.25f, true, 14.75f, LaneY),
            S(StationKind.Garden, 21.8f, -4.5f, 0f, 20.6f, -3.9f, false, 19.5f, -4.9f),
            S(StationKind.Weaver, 13.1f, -10.9f, 1.0f, 11.6f, -11.0f, false, 11.6f, LaneY),
            S(StationKind.StoneBench, 21.0f, -8.0f, 0.95f, 19.55f, -8.15f, false, 19.55f, LaneY),
            S(StationKind.Spinner, 16.8f, -10.9f, 0.95f, 15.3f, -11.0f, false, 15.3f, LaneY),
            S(StationKind.Tuner, 20.2f, -10.9f, 0.95f, 18.7f, -11.0f, false, 18.7f, LaneY),
            S(StationKind.CarryPost, 23.4f, -8.1f, 0.8f, 22.6f, -8.95f, true, 22.6f, LaneY),
            S(StationKind.SongPerch, 23.0f, -11.0f, 0.7f, 22.9f, -10.55f, false, 22.9f, LaneY),
        };

        private static YardStation S(StationKind k, float x, float y, float half, float wx, float wy, bool left, float px, float py)
        {
            return new YardStation { Kind = k, X = x, Y = y, HalfWidth = half, WorkX = wx, WorkY = wy, FaceLeft = left, PickX = px, PickY = py };
        }

        public static IReadOnlyList<YardStation> All { get { return Stations; } }

        public static YardStation Of(StationKind k)
        {
            foreach (var s in Stations) if (s.Kind == k) return s;
            return Stations[0];
        }

        /// <summary>먹이밭에 심은 것: (x, y)는 밭 밑동 가운데에서 떨어진 만큼.</summary>
        public static readonly DecorItem[] Crops =
        {
            Crop(DecorKind.CropLettuce, -0.35f, 1.45f), Crop(DecorKind.CropLettuce, 0.35f, 1.5f), Crop(DecorKind.CropLettuce, 1.05f, 1.45f),
            Crop(DecorKind.CropCabbage, -0.35f, 0.9f), Crop(DecorKind.CropCabbage, 0.35f, 0.85f), Crop(DecorKind.CropCabbage, 1.05f, 0.9f),
            Crop(DecorKind.CropLeaf, -1.05f, 0.35f), Crop(DecorKind.CropLeaf, -0.35f, 0.3f), Crop(DecorKind.CropLeaf, 0.35f, 0.35f), Crop(DecorKind.CropLeaf, 1.05f, 0.3f),
        };

        private static DecorItem Crop(DecorKind k, float x, float y) { return new DecorItem { Kind = k, X = x, Y = y }; }

        /// <summary>톱질대 곁 통나무 더미 자리(톱질대에서 떨어진 만큼).</summary>
        public const float LogsX = -1.75f, LogsY = 0.1f;
        /// <summary>노래 자리 곁 마이크 자리.</summary>
        public const float MicX = 0.95f, MicY = -0.05f;

        /// <summary>몸이 막히는 자리(둥근 것들)를 더한다. 막히는 폭에 맞춰 둥근 것을 나란히 놓는다.</summary>
        public static void AddSolids(SaveData s, List<DecorItem> into)
        {
            if (!Enabled || s.RanchStations == null) return;
            float r = VillageDecor.TrunkRadius(DecorKind.WorkStation);
            foreach (var st in s.RanchStations)
            {
                var at = Of((StationKind)st.Kind);
                if (at.HalfWidth <= 0f) continue;
                float reach = at.HalfWidth - r;
                int n = 1 + (int)System.Math.Ceiling(2 * reach / r);
                for (int i = 0; i < n; i++)
                    into.Add(new DecorItem { Kind = DecorKind.WorkStation, X = at.X - reach + 2 * reach * i / System.Math.Max(1, n - 1), Y = at.Y + r * 0.7f });
                if (at.Kind == StationKind.Saw) into.Add(new DecorItem { Kind = DecorKind.WorkStation, X = at.X + LogsX, Y = at.Y + LogsY + r * 0.7f });
            }
        }

        /// <summary>(x, y)에서 손이 닿는 가장 가까운 지어 둔 작업대. 없으면 null. 매 프레임 불리므로 새 메모리를 만들지 않는다.</summary>
        public static RanchStation Nearest(SaveData s, float x, float y)
        {
            if (!Enabled || s.RanchStations == null || s.LevelOf(BuildingId.Ranch) <= 0) return null;
            RanchStation best = null;
            float bestD = Reach * Reach;
            for (int i = 0; i < s.RanchStations.Count; i++)
            {
                var at = Of((StationKind)s.RanchStations[i].Kind);
                float half = at.HalfWidth > 0f ? at.HalfWidth : 1.5f; // 먹이밭은 밟고 들어가므로 밭 폭으로 잰다
                float dx = System.Math.Max(0f, System.Math.Abs(x - at.X) - half);
                float top = at.HalfWidth > 0f ? at.Y + 0.5f : at.Y + 1.7f;
                float dy = y < at.Y ? at.Y - y : y > top ? y - top : 0f;
                float d = dx * dx + dy * dy;
                if (d < bestD) { bestD = d; best = s.RanchStations[i]; }
            }
            return best;
        }

        /// <summary>앞줄 작업대는 표시를 발밑에 둔다. 위에 두면 통로를 걷는 목동과 짐 나르는 라비를 가린다.</summary>
        public static bool SignBelow(StationKind k) { return Of(k).HalfWidth > 0f && Of(k).Y < LaneY; }

        /// <summary>그 작업대 위에 띄울 표시. 까닭은 일 규칙이 실제로 본 상태에서 가져온다.</summary>
        public static YardSign SignOf(SaveData s, RanchStation st)
        {
            switch (RanchWorkRules.StateOf(s, st))
            {
                case RanchWorkRules.StationState.Working: return s.SongEnergy > 0 ? YardSign.Progress : YardSign.NeedEnergy;
                case RanchWorkRules.StationState.Hungry: return YardSign.NeedFood;
                case RanchWorkRules.StationState.NoInput: return YardSign.NeedInput;
                case RanchWorkRules.StationState.Full: return YardSign.Full;
                case RanchWorkRules.StationState.Helper: return YardSign.None;
                default: return YardSign.NeedLabi;
            }
        }

        /// <summary>
        /// 맡은 라비가 지금 일하는 몸짓을 할지. 재료가 다 떨어졌거나 먹이가 없으면 서서 쉰다.
        /// 노래 기운은 연주한 순간 바로 쓰여 보통 0이라, 기운만 기다리는 라비는 일손을 놀리지 않는 것으로 본다.
        /// </summary>
        public static bool LooksBusy(SaveData s, RanchStation st)
        {
            var state = RanchWorkRules.StateOf(s, st);
            return state == RanchWorkRules.StationState.Working || state == RanchWorkRules.StationState.Helper;
        }

        // ---- 길: 통로 → 마당 입구 → 헛간 / 풀밭 ----
        private const float GateX = 17.5f, GateY = -6.5f, ForkX = 16.3f, ForkY = -4.5f;
        public const float BarnX = 11.4f, BarnY = -3.1f;

        /// <summary>작업대 짐 싣는 자리 → 헛간 문. (x, y)를 이어 담는다.</summary>
        public static void RouteToBarn(StationKind from, List<float> path)
        {
            path.Clear();
            ToFork(from, path);
            Add(path, 12.6f, -3.75f);
            Add(path, BarnX, BarnY);
        }

        /// <summary>헛간 문 → 작업대 짐 싣는 자리.</summary>
        public static void RouteFromBarn(StationKind to, List<float> path)
        {
            RouteToBarn(to, path);
            Reverse(path);
        }

        /// <summary>일자리 → 풀밭 아래 끝(목장 합주에 갈 때).</summary>
        public static void RouteToPen(StationKind from, List<float> path)
        {
            path.Clear();
            var at = Of(from);
            Add(path, at.WorkX, at.WorkY);
            ToFork(from, path);
            Add(path, 16.4f, -1.2f);
            Add(path, 15.6f, 2.8f);
            Add(path, 15.6f, 8.6f);
        }

        /// <summary>풀밭 → 일자리(합주가 끝난 뒤).</summary>
        public static void RouteFromPen(StationKind to, List<float> path)
        {
            RouteToPen(to, path);
            Reverse(path);
        }

        private static void ToFork(StationKind from, List<float> path)
        {
            var at = Of(from);
            Add(path, at.PickX, at.PickY);
            // 먹이밭은 마당 밖 풀밭이라 통로를 거치지 않는다
            if (at.PickY == LaneY) { Add(path, GateX, LaneY); Add(path, GateX, GateY); }
            Add(path, ForkX, ForkY);
        }

        private static void Add(List<float> path, float x, float y) { path.Add(x); path.Add(y); }

        private static void Reverse(List<float> path)
        {
            int n = path.Count / 2;
            for (int i = 0; i < n / 2; i++)
            {
                int j = n - 1 - i;
                float x = path[i * 2], y = path[i * 2 + 1];
                path[i * 2] = path[j * 2]; path[i * 2 + 1] = path[j * 2 + 1];
                path[j * 2] = x; path[j * 2 + 1] = y;
            }
        }
    }
}
