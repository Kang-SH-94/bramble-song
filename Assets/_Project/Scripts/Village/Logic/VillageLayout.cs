// 역할: 마을 화면의 배치 표(건물 자리, 문, 굽은 길, 돌 광장, 개울·다리, 방목지, 소품, 출구)와 막힘 검사.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 마을 화면(VillageScreen)이 이 표대로 그림을 놓고, 플레이어 이동도 IsBlocked로 막는다.
// 단위는 타일(1타일 = 16픽셀 = 1유닛), 원점은 화면 가운데. 화면은 가로 30타일, 세로 약 16.9타일(480×270).
// 그림과 막힘을 같은 표에서 꺼내 써서, 보이는 벽과 막히는 곳이 어긋나지 않게 한다 (작업 규칙 10번).
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>타일 단위 사각형. X, Y는 왼쪽 아래.</summary>
    public struct TileRect
    {
        public float X, Y, W, H;

        public TileRect(float x, float y, float w, float h)
        {
            X = x; Y = y; W = w; H = h;
        }

        public float XMax { get { return X + W; } }
        public float YMax { get { return Y + H; } }
        public float CenterX { get { return X + W / 2; } }

        public bool Contains(float px, float py)
        {
            return px >= X && px <= XMax && py >= Y && py <= YMax;
        }

        /// <summary>둘레를 margin만큼 넓힌 사각형 안에 점이 있는지(몸 반지름만큼 미리 막을 때 쓴다).</summary>
        public bool ContainsWithMargin(float px, float py, float margin)
        {
            return px >= X - margin && px <= XMax + margin && py >= Y - margin && py <= YMax + margin;
        }
    }

    /// <summary>마을에서 E로 들어가는 곳. 건물 셋 + 오두막.</summary>
    /// <summary>문(상호작용 자리)이 있는 곳. 끝에만 추가한다.</summary>
    public enum VillageSpot { Ranch = 0, Workshop = 1, Nursery = 2, Cabin = 3, Board = 4, Stall = 5, Stage = 6 }

    public static class VillageLayout
    {
        /// <summary>VillageSpot 개수. 문을 도는 반복은 이 값을 쓴다(새 자리를 더해도 빠지지 않게).</summary>
        public const int SpotCount = 7;

        public const float HalfWidth = 15f;
        public const float HalfHeight = 8.4f;

        /// <summary>문 앞에서 이 거리 안이면 [E] 안내가 뜬다.</summary>
        public const float InteractRadius = 1.4f;

        /// <summary>플레이어 몸 반지름(발밑 기준).</summary>
        public const float BodyRadius = 0.35f;

        public const float SpawnX = -4.2f, SpawnY = -3.0f;

        // 마을 4판 배치(12-18 사용자 승인 "합친 시안"): 왼쪽은 우물 돌 광장을 무대·게시판·장터가 둘러싸고,
        // 굽은 흙길이 광장에서 공방·부화장, 오두막, 아래 출구로 나간다. 오른쪽에는 개울이 흐르고 나무다리를 건너면 목장이다.
        // 목장 헛간 밑변이 곧 방목지 울타리 윗변이라 헛간과 방목지가 한 덩어리로 붙어 있다(길 건너 떨어져 이상하다는 지적).
        // 헛간 앞문은 방목지로 열리고(라비가 드나듦), 목동은 헛간 왼쪽 옆문으로 들어간다.

        /// <summary>아래쪽 출구 길 끝: 여기로 걸어가면 서식지 지도로 간다.</summary>
        public static readonly TileRect Exit = new TileRect(-6.0f, -HalfHeight, 2f, 0.8f);

        /// <summary>라비가 노는 방목지(헛간 바로 아래, 개울가). 윗변이 헛간 밑변. 플레이어는 들어가지 않는다.</summary>
        // 왼쪽 변은 개울과 사이에 넉넉한 걷는 길이 남도록, 오른쪽·아래 변은 맵 끝 숲에 붙여 좁은 뒷골목이 생기지 않게 둔다(RoomyRadius 검사).
        public static readonly TileRect Pen = new TileRect(6.8f, -6.9f, 7.6f, 8.7f);

        // 건물 밑동(막히는 곳)은 그림의 벽 폭에 맞춘다(지붕 처마·사일로 옆 팻말은 막지 않는다). 그림은 밑동 가운데를 기준점으로 놓는다.
        private static readonly TileRect NurseryFoot = new TileRect(-14.6f, 2.7f, 2.8f, 1.6f);
        private static readonly TileRect WorkshopFoot = new TileRect(-11.5f, 2.5f, 4.6f, 1.8f);
        // 무대: 광장 북쪽에서 광장을 바라본다(공연 때 광장이 객석).
        private static readonly TileRect StageFoot = new TileRect(-5.0f, 2.7f, 4f, 1.6f);
        // 의뢰 게시판: 광장 북동쪽, 다리로 가는 길가. 기둥 두 개라 밑동은 얇게.
        private static readonly TileRect BoardFoot = new TileRect(-0.35f, 1.7f, 1.5f, 0.5f);
        private static readonly TileRect RanchFoot = new TileRect(7.0f, 1.8f, 3.2f, 1.8f);
        private static readonly TileRect CabinFoot = new TileRect(-12.1f, -3.6f, 3.4f, 1.6f);
        // 장터(떠돌이 상인 좌판): 광장 남동쪽.
        private static readonly TileRect StallFoot = new TileRect(-1.05f, -2.6f, 2.5f, 1.2f);

        /// <summary>목동이 목장에 들어가는 옆문 자리(헛간 왼쪽, 다리에서 오는 길 끝). 앞문은 방목지 안이라 쓰지 않는다.</summary>
        public const float RanchSideDoorX = 6.2f, RanchSideDoorY = 2.4f;

        // ---- 광장·길·개울 모양 ----
        // 길은 반듯한 네모가 아니라 굽은 띠다. (x, y, 반폭)을 잇는 매끈한 곡선(Catmull-Rom)을 촘촘한 원으로 찍어 만든다.
        // 그림(VillageGroundPainter)과 막힘·발소리 판정이 아래 같은 표본(StrokeSamples)을 써서 보이는 길과 판정이 어긋나지 않는다.

        /// <summary>우물 돌 광장(타원). 반지름에 각도마다 작은 흔들림을 줘 반듯한 타원으로 안 보이게 한다.</summary>
        public const float PlazaX = -3.2f, PlazaY = 0.4f, PlazaRX = 3.1f, PlazaRY = 2.0f;

        /// <summary>흙길 조절점: 길마다 (x, y, 반폭)×n.</summary>
        private static readonly float[][] PathControls =
        {
            new[] { -3.8f, -1.2f, 0.7f,  -4.2f, -3.6f, 0.75f,  -5.2f, -6.0f, 0.75f,  -5.0f, -9.2f, 0.75f }, // 광장 → 아래 출구
            new[] { -5.8f, 0.9f, 0.6f,  -7.6f, 1.5f, 0.6f,  -10.0f, 1.6f, 0.55f,  -13.2f, 1.9f, 0.55f },   // 광장 → 공방·부화장
            new[] { -4.4f, -4.0f, 0.5f,  -6.8f, -4.4f, 0.55f,  -9.6f, -4.2f, 0.55f,  -10.4f, -4.1f, 0.5f }, // 출구 길 → 오두막
            new[] { -0.4f, 0.4f, 0.6f,  1.0f, 0.8f, 0.7f,  2.6f, 0.5f, 0.7f },                             // 광장 → 다리
            new[] { 4.4f, 0.5f, 0.7f,  5.8f, 1.2f, 0.6f,  6.2f, 2.6f, 0.55f },                              // 다리 → 헛간 옆문
            new[] { -3.9f, -2.9f, 0.5f,  -1.8f, -3.3f, 0.55f,  0.6f, -3.2f, 0.5f },                           // 출구 길 → 장터 앞
        };

        /// <summary>개울 조절점(위에서 아래로, 화면 밖까지).</summary>
        private static readonly float[] StreamControls =
        {
            3.0f, 9.4f, 0.8f,  2.4f, 5.2f, 0.85f,  3.4f, 2.0f, 0.9f,  3.6f, -1.6f, 0.9f,  2.6f, -5.4f, 0.85f,  3.4f, -9.4f, 0.8f,
        };

        /// <summary>나무다리 바닥(지나갈 수 있는 곳). 이 안에서는 물이 막지 않는다. 그림은 이 사각형 가운데 아래를 기준점으로 놓는다.</summary>
        public static readonly TileRect Bridge = new TileRect(2.3f, -0.1f, 2.4f, 1.3f);

        /// <summary>길 표본: (x, y, 반지름)이 이어진 배열. 이 원들의 합이 길이다.</summary>
        public static readonly float[] PathSamples;
        /// <summary>개울 표본: 길과 같은 방식.</summary>
        public static readonly float[] StreamSamples;

        /// <summary>조절점 사이를 몇 토막으로 나눌지. 토막이 촘촘해야 원 사이에 틈이 없다(반폭 0.5에 토막 약 0.15타일).</summary>
        private const int StepsPerSegment = 20;

        static VillageLayout()
        {
            var path = new List<float>();
            for (int i = 0; i < PathControls.Length; i++) AppendStroke(path, PathControls[i], i);
            PathSamples = path.ToArray();
            var water = new List<float>();
            AppendStroke(water, StreamControls, 9);
            StreamSamples = water.ToArray();
        }

        /// <summary>조절점을 매끈한 곡선으로 이어 (x, y, r) 표본을 붙인다. 반지름은 조금씩 흔들어 손으로 밟아 낸 길처럼 보이게 한다.</summary>
        private static void AppendStroke(List<float> outList, float[] c, int salt)
        {
            int n = c.Length / 3;
            int k = 0;
            for (int i = 0; i < n - 1; i++)
            {
                int i0 = i > 0 ? i - 1 : 0, i3 = i + 2 < n ? i + 2 : n - 1;
                for (int s = 0; s < StepsPerSegment; s++, k++)
                {
                    float t = s / (float)StepsPerSegment;
                    float x = CatmullRom(c[i0 * 3], c[i * 3], c[(i + 1) * 3], c[i3 * 3], t);
                    float y = CatmullRom(c[i0 * 3 + 1], c[i * 3 + 1], c[(i + 1) * 3 + 1], c[i3 * 3 + 1], t);
                    float r = c[i * 3 + 2] + (c[(i + 1) * 3 + 2] - c[i * 3 + 2]) * t;
                    // 흔들림: 사인 두 개를 겹쳐 반폭의 ±8%. 같은 표면 같은 결과(난수 없음).
                    r *= 1f + 0.06f * (float)System.Math.Sin(k * 0.37 + salt) + 0.02f * (float)System.Math.Sin(k * 1.31 + salt * 2);
                    outList.Add(x); outList.Add(y); outList.Add(r);
                }
            }
            outList.Add(c[(n - 1) * 3]); outList.Add(c[(n - 1) * 3 + 1]); outList.Add(c[(n - 1) * 3 + 2]);
        }

        private static float CatmullRom(float p0, float p1, float p2, float p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3);
        }

        /// <summary>표본 원들 중 하나에 (margin만큼 넓혀) 들어가면 true.</summary>
        public static bool InSamples(float[] samples, float x, float y, float margin)
        {
            for (int i = 0; i < samples.Length; i += 3)
            {
                float r = samples[i + 2] + margin;
                float dx = x - samples[i], dy = y - samples[i + 1];
                if (dx > r || dx < -r || dy > r || dy < -r) continue;   // 먼 원은 곱셈 없이 건너뛴다(매 프레임 불림)
                if (dx * dx + dy * dy <= r * r) return true;
            }
            return false;
        }

        /// <summary>광장 가장자리 흔들림: 각도마다 반지름 배율(0.95~1.05).</summary>
        public static float PlazaWobble(float angle)
        {
            return 1f + 0.05f * (float)System.Math.Sin(angle * 3 + 2) + 0.015f * (float)System.Math.Sin(angle * 7);
        }

        /// <summary>돌 광장 안인지. margin은 타일 단위로 둘레를 넓힌다.</summary>
        public static bool InPlaza(float x, float y, float margin)
        {
            float dx = x - PlazaX, dy = y - PlazaY;
            float k = PlazaWobble((float)System.Math.Atan2(dy / PlazaRY, dx / PlazaRX));
            float nx = dx / (PlazaRX * k + margin), ny = dy / (PlazaRY * k + margin);
            return nx * nx + ny * ny <= 1f;
        }

        /// <summary>개울 물 위인지(다리 바닥은 물로 치지 않는다).</summary>
        public static bool InWater(float x, float y, float margin)
        {
            if (OnBridgeOrLanding(x, y)) return false;
            return InSamples(StreamSamples, x, y, margin);
        }

        /// <summary>
        /// 다리 바닥이나 다리 양 끝 디딤 자리(다리 높이 그대로, 끝에서 BridgeLanding만큼 바깥)인지.
        /// 다리 끝은 물가 둑 위라 물 막힘을 받지 않는다. 안 그러면 다리를 나서는 순간 몸 가장자리가 둑의 물 원에 닿아
        /// 다리 끝에서 자주 걸렸다(사용자 지적).
        /// </summary>
        public static bool OnBridgeOrLanding(float x, float y)
        {
            return x >= Bridge.X - BridgeLanding && x <= Bridge.XMax + BridgeLanding && y >= Bridge.Y && y <= Bridge.YMax;
        }

        /// <summary>다리 양 끝에서 물 막힘을 받지 않는 디딤 자리 길이(타일).</summary>
        public const float BridgeLanding = 0.6f;

        /// <summary>길 위인지(흙길·돌 광장·다리). 발소리를 자갈 소리로 바꿀 때와 장식 금지 구역에 쓴다.</summary>
        public static bool IsOnPath(float x, float y)
        {
            return InPlaza(x, y, 0f) || Bridge.Contains(x, y) || InSamples(PathSamples, x, y, 0f);
        }

        // ---- 고정 소품(우물·가로등·꽃밭) ----

        /// <summary>마을에 늘 서 있는 소품. 장식(VillageDecor)과 달리 씨앗과 상관없이 같은 자리다.</summary>
        public static readonly DecorItem[] Props =
        {
            new DecorItem { Kind = DecorKind.Well, X = -3.2f, Y = -0.1f },
            new DecorItem { Kind = DecorKind.Lamp, X = -6.2f, Y = -1.2f },
            new DecorItem { Kind = DecorKind.Lamp, X = 1.75f, Y = 2.35f },
            new DecorItem { Kind = DecorKind.Lamp, X = -7.2f, Y = 2.15f },
            new DecorItem { Kind = DecorKind.Lamp, X = 6.55f, Y = -0.6f },
            new DecorItem { Kind = DecorKind.FlowerBed, X = -12.4f, Y = -4.6f },
        };

        public static TileRect Footprint(VillageSpot spot)
        {
            switch (spot)
            {
                case VillageSpot.Ranch: return RanchFoot;
                case VillageSpot.Workshop: return WorkshopFoot;
                case VillageSpot.Nursery: return NurseryFoot;
                case VillageSpot.Board: return BoardFoot;
                case VillageSpot.Stall: return StallFoot;
                case VillageSpot.Stage: return StageFoot;
                default: return CabinFoot;
            }
        }

        /// <summary>문 자리: 밑동 가운데 바로 아래(길 위). 목장만 헛간 왼쪽 옆문(앞은 방목지라서).</summary>
        public static void DoorOf(VillageSpot spot, out float x, out float y)
        {
            if (spot == VillageSpot.Ranch)
            {
                x = RanchSideDoorX;
                y = RanchSideDoorY;
                return;
            }
            var f = Footprint(spot);
            x = f.CenterX;
            y = f.Y - 0.5f;
        }

        public static VillageSpot SpotOf(BuildingId b)
        {
            if (b == BuildingId.Stage) return VillageSpot.Stage;
            return b == BuildingId.Ranch ? VillageSpot.Ranch : b == BuildingId.Workshop ? VillageSpot.Workshop : VillageSpot.Nursery;
        }

        /// <summary>
        /// 이 점에 몸(반지름 radius)이 설 수 없으면 true: 화면 밖, 건물 밑동, 방목지, 개울(다리 빼고), 소품, 이웃, 막히는 장식(나무·바위).
        /// 매 프레임 불리므로 메모리를 새로 만들지 않는다.
        /// </summary>
        public static bool IsBlocked(float x, float y, float radius, List<DecorItem> decor)
        {
            if (x < -HalfWidth + radius || x > HalfWidth - radius || y < -HalfHeight + radius || y > HalfHeight - radius) return true;
            for (int i = 0; i < SpotCount; i++)
                if (Footprint((VillageSpot)i).ContainsWithMargin(x, y, radius)) return true;
            if (Pen.ContainsWithMargin(x, y, radius)) return true;
            if (InWater(x, y, radius * 0.5f)) return true;   // 물가에서 발끝이 살짝 물에 닿는 정도까지는 선다
            for (int i = 0; i < Props.Length; i++)
                if (BlocksAt(Props[i], x, y, radius)) return true;
            // 이웃(사람)은 지나갈 수 없다. 작은 원으로 막아 좁은 길은 막지 않는다.
            for (int i = 0; i < NeighborRules.Count; i++)
            {
                float nx, ny;
                NeighborRules.PositionOf((NeighborId)i, out nx, out ny);
                float dx = x - nx, dy = y - ny, r = radius + NeighborRules.BodyRadius;
                if (dx * dx + dy * dy < r * r) return true;
            }
            if (decor != null)
                for (int i = 0; i < decor.Count; i++)
                    if (BlocksAt(decor[i], x, y, radius)) return true;
            return false;
        }

        private static bool BlocksAt(DecorItem d, float x, float y, float radius)
        {
            if (!VillageDecor.Blocks(d.Kind)) return false;
            float dx = x - d.X, dy = y - d.Y, r = radius + VillageDecor.TrunkRadius(d.Kind);
            return dx * dx + dy * dy < r * r;
        }

        /// <summary>장식을 놓으면 안 되는 곳: 길·광장·다리, 개울과 물가, 건물 밑동과 그 둘레 1타일, 문 앞, 방목지 둘레, 소품, 출구, 시작 자리.</summary>
        public static bool IsProtected(float x, float y)
        {
            return IsProtected(x, y, 1f);
        }

        /// <summary>
        /// buildingMargin: 건물 밑동 둘레를 몇 타일까지 비울지. 보통 장식은 1(건물 둘레를 비워 둔다),
        /// 좁은 구석을 메우는 나무(VillageRoominess)는 건물 뒤 틈도 메워야 해서 더 작게 쓴다.
        /// </summary>
        public static bool IsProtected(float x, float y, float buildingMargin)
        {
            if (InSamples(PathSamples, x, y, 0.6f) || InPlaza(x, y, 0.6f) || Bridge.ContainsWithMargin(x, y, 0.8f)) return true;
            if (InSamples(StreamSamples, x, y, 0.5f)) return true;   // 물 위·물가에는 장식을 두지 않는다(작업 규칙 10번)
            for (int i = 0; i < SpotCount; i++)
            {
                if (Footprint((VillageSpot)i).ContainsWithMargin(x, y, buildingMargin)) return true;
                float dx, dy;
                DoorOf((VillageSpot)i, out dx, out dy);
                if ((x - dx) * (x - dx) + (y - dy) * (y - dy) < 4f) return true;
            }
            if (Pen.ContainsWithMargin(x, y, 0.8f)) return true;
            for (int i = 0; i < Props.Length; i++)
                if ((x - Props[i].X) * (x - Props[i].X) + (y - Props[i].Y) * (y - Props[i].Y) < 1.2f) return true;
            // 이웃이 서는 자리와 그 앞(말 거는 곳)에는 장식을 두지 않는다.
            for (int i = 0; i < NeighborRules.Count; i++)
            {
                float nx, ny;
                NeighborRules.PositionOf((NeighborId)i, out nx, out ny);
                if ((x - nx) * (x - nx) + (y - ny) * (y - ny) < 2.25f) return true;
            }
            if (Exit.ContainsWithMargin(x, y, 1.5f)) return true;
            if ((x - SpawnX) * (x - SpawnX) + (y - SpawnY) * (y - SpawnY) < 4f) return true;
            return false;
        }
    }
}
