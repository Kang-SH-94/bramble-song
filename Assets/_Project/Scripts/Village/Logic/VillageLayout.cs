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

        // 마을 5판(12-21 사용자: "목장에 비해 마을이 작고 길 구획이 마을 같지 않다, 울타리 필요, 가로로만 늘어놓지 말 것").
        // 세계는 가로 56 × 세로 33타일, 화면(가로 30 × 세로 약 16.9)보다 커서 카메라가 목동을 따라 가로·세로로 움직인다.
        // 왼쪽은 흰 울타리를 두른 마을(28×23): 돌 큰길 십자가 우물 광장에서 만나고, 흙 골목이 네 구획 + 윗마을·아랫띠로 나눈다.
        // 건물은 구획 안에만 놓고 문은 모두 길 쪽을 본다. 가운데 개울을 울타리 친 길과 다리로 건너면 오른쪽 목장(18×27)이다.
        // 울타리 밖(숲)은 걸어 들어갈 수 없다: 마을·목장·두 길(남쪽 출구 길, 다리 길)만 다닌다(끼이는 숲 가장자리 틈이 생기지 않게).

        /// <summary>세계 반폭·반높이(타일). 원점은 세계 가운데.</summary>
        public const float HalfWidth = 28f;
        public const float HalfHeight = 16.5f;

        /// <summary>화면에 보이는 반폭·반높이(타일): 480×270 설계 픽셀 / 16. 카메라는 세계 끝에서 이만큼 안쪽까지만 간다.</summary>
        public const float ViewHalfWidth = 15f;
        public const float ViewHalfHeight = 8.4375f;

        /// <summary>문 앞에서 이 거리 안이면 [E] 안내가 뜬다.</summary>
        public const float InteractRadius = 1.4f;

        /// <summary>플레이어 몸 반지름(발밑 기준).</summary>
        public const float BodyRadius = 0.35f;

        /// <summary>마을에 들어온 자리: 남쪽 마을 문 바로 안쪽 큰길 위.</summary>
        public const float SpawnX = -11.5f, SpawnY = -12.2f;

        // ---- 큰 틀(타일) ----
        /// <summary>마을 울타리 사각형(울타리 선 자리).</summary>
        public static readonly TileRect TownFence = new TileRect(-25.5f, -13.5f, 28f, 23f);
        /// <summary>목장 울타리 사각형. 안쪽 배치(작업 마당·쉼터)는 목장 일 규칙이 정한다.</summary>
        public static readonly TileRect RanchFence = new TileRect(8f, -12.5f, 18f, 27f);

        /// <summary>남북 큰길 가운데 x, 동서 큰길 가운데 y, 윗길·아랫길 y, 서쪽·동쪽 골목 x.</summary>
        public const float MainStreetX = -11.5f, MainStreetY = -4f, NorthStreetY = 2.5f, SouthStreetY = -10f, WestLaneX = -22.5f, EastLaneX = -0.5f;
        /// <summary>큰길(돌) 반폭과 골목(흙) 반폭. 큰길 2.4칸은 목동과 동료가 엇갈려도 넉넉하다(끼임 지적).</summary>
        public const float MainHalf = 1.2f, LaneHalf = 0.8f;
        /// <summary>문(울타리 틈) 반폭. 큰길보다 넓게 둔다.</summary>
        public const float GateHalf = 1.6f;

        /// <summary>남쪽 마을 문 밖 길 끝: 여기서 E를 누르면 서식지 지도로 간다.</summary>
        public static readonly TileRect Exit = new TileRect(-12.5f, -HalfHeight, 2f, 0.8f);

        /// <summary>
        /// 목장 라비가 노니는 풀밭(목장 북쪽, 연못·큰 나무 위). 그림만 걷고 막힘 검사는 안 하므로 안에 막히는 것이 없어야 한다.
        /// 목동도 걸어 들어갈 수 있다(울타리 안 목장).
        /// </summary>
        public static readonly TileRect Pen = new TileRect(9.2f, 8.2f, 15.6f, 5.6f);

        /// <summary>목장 쉼터 연못(타원). 물이라 막힌다.</summary>
        public const float PondX = 19.6f, PondY = 5.4f, PondRX = 2.6f, PondRY = 1.4f;

        // 건물 밑동(막히는 곳)은 그림의 벽 폭에 맞춘다(지붕 처마·사일로는 막지 않는다). 그림은 밑동 가운데를 기준점으로 놓는다.
        // 구획: 북서(공방·게시판), 북동(무대), 남서(내 집), 남동(장터·보리네), 윗마을(부화장·미루네·다온네).
        private static readonly TileRect WorkshopFoot = new TileRect(-21.2f, -2.4f, 4.6f, 1.8f);
        private static readonly TileRect BoardFoot = new TileRect(-15.0f, -1.1f, 1.5f, 0.5f);
        // 무대: 광장 동쪽 구획에서 큰길을 바라본다(공연 때 큰길·광장이 객석).
        private static readonly TileRect StageFoot = new TileRect(-6.6f, -2.4f, 4f, 1.6f);
        private static readonly TileRect CabinFoot = new TileRect(-19.3f, -8.8f, 3.4f, 1.6f);
        private static readonly TileRect StallFoot = new TileRect(-8.6f, -8.8f, 2.5f, 1.2f);
        private static readonly TileRect NurseryFoot = new TileRect(-20.8f, 3.7f, 2.8f, 1.6f);
        // 헛간: 목장 문 바로 안 북쪽, 앞문이 목장 길을 본다.
        private static readonly TileRect RanchFoot = new TileRect(9.8f, -2.4f, 3.2f, 1.8f);

        /// <summary>이웃 집(들어가지 않는 집, 막히기만 한다). 그림 기준점은 밑동 가운데.</summary>
        public static readonly TileRect[] Houses =
        {
            new TileRect(-5.6f, -8.8f, 3.4f, 1.6f),   // 보리네(남동)
            new TileRect(-14.3f, 4.0f, 3.4f, 1.6f),   // 미루네(윗마을)
            new TileRect(-5.1f, 4.0f, 3.4f, 1.6f),    // 다온네(윗마을)
        };

        // ---- 광장·길·개울 모양 ----
        // 길은 (x, y, 반폭)을 잇는 선을 촘촘한 원으로 찍어 만든다. 그림(VillageGround)과 막힘·발소리 판정이 같은 표본을 쓴다.

        /// <summary>우물 돌 광장(타원). 십자 큰길이 만나는 곳.</summary>
        public const float PlazaX = MainStreetX, PlazaY = MainStreetY, PlazaRX = 4.6f, PlazaRY = 3.1f;

        /// <summary>돌 깐 큰길 조절점(곧은 길, 흔들림 없음).</summary>
        private static readonly float[][] PavedControls =
        {
            new[] { MainStreetX, -13.7f, MainHalf,  MainStreetX, NorthStreetY, MainHalf },   // 남쪽 문 → 광장 → 윗길(끝 둥근 자리가 미루네 집에 닿지 않게 윗길 가운데까지)
            new[] { -23.3f, MainStreetY, MainHalf,  2.6f, MainStreetY, MainHalf },   // 서쪽 골목 → 광장 → 동쪽 문
        };

        /// <summary>흙길 조절점: 골목·문 밖 길·다리 길·목장 길.</summary>
        private static readonly float[][] PathControls =
        {
            new[] { -23.3f, NorthStreetY, LaneHalf,  0.3f, NorthStreetY, LaneHalf },    // 윗길
            new[] { -23.3f, SouthStreetY, LaneHalf,  0.3f, SouthStreetY, LaneHalf },    // 아랫길
            new[] { WestLaneX, -10.8f, LaneHalf,  WestLaneX, 3.3f, LaneHalf },          // 서쪽 골목
            new[] { EastLaneX, -10.8f, LaneHalf,  EastLaneX, 3.3f, LaneHalf },          // 동쪽 골목
            new[] { MainStreetX, -13.4f, MainHalf,  MainStreetX, -16.8f, MainHalf },    // 남쪽 문 밖 → 출구
            new[] { 2.4f, MainStreetY, 1.1f,  4.2f, MainStreetY, 1.1f },                // 동쪽 문 → 다리
            new[] { 6.0f, MainStreetY, 1.1f,  8.6f, MainStreetY, 1.1f,  12.4f, -3.7f, 1.0f,  16.0f, -4.4f, 1.0f }, // 다리 → 목장 문 → 갈림길
            new[] { 16.0f, -4.4f, 0.9f,  16.4f, -1.2f, 0.9f,  15.6f, 2.8f, 0.85f },     // 갈림길 → 쉼터(북). 헛간 사일로를 비켜 간다
            new[] { 16.0f, -4.4f, 0.9f,  17.6f, -6.4f, 0.9f },                          // 갈림길 → 작업 마당(남)
            new[] { 12.9f, -8.9f, 2.3f,  22.1f, -8.9f, 2.3f },                          // 작업 마당(흙 마당)
        };

        /// <summary>개울 조절점(위에서 아래로, 세계 밖까지).</summary>
        private static readonly float[] StreamControls =
        {
            5.6f, 17.5f, 0.95f,  4.8f, 13.5f, 1.0f,  5.8f, 5.5f, 1.05f,  5.1f, -2.5f, 1.05f,  4.5f, -10.5f, 1.0f,  5.4f, -17.5f, 0.95f,
        };

        /// <summary>나무다리 바닥(지나갈 수 있는 곳). 이 안에서는 물이 막지 않는다. 그림은 이 사각형 가운데 아래를 기준점으로 놓는다.</summary>
        public static readonly TileRect Bridge = new TileRect(3.6f, -4.65f, 3.0f, 1.3f);

        // ---- 울타리 ----
        /// <summary>
        /// 울타리 줄: (x0, y0, x1, y1)×n. 가로(y0 == y1) 또는 세로(x0 == x1). 문 자리는 줄을 끊어 비운다.
        /// 그림(VillageScreen)은 1타일마다 울타리 조각을 박고, 막힘은 줄을 얇은 사각형으로 친다.
        /// </summary>
        public static readonly float[] FenceRuns =
        {
            // 마을: 위·왼쪽은 통째, 아래는 남쪽 문, 오른쪽은 동쪽 문 자리를 비운다.
            -25.5f, 9.5f, 2.5f, 9.5f,
            -25.5f, -13.5f, -25.5f, 9.5f,
            -25.5f, -13.5f, MainStreetX - GateHalf, -13.5f,
            MainStreetX + GateHalf, -13.5f, 2.5f, -13.5f,
            2.5f, -13.5f, 2.5f, MainStreetY - GateHalf,
            2.5f, MainStreetY + GateHalf, 2.5f, 9.5f,
            // 남쪽 문 밖 출구 길 양옆(숲으로 새지 않게)
            MainStreetX - GateHalf, -16.5f, MainStreetX - GateHalf, -13.5f,
            MainStreetX + GateHalf, -16.5f, MainStreetX + GateHalf, -13.5f,
            // 다리 길 양옆(마을 문 ↔ 개울, 개울 ↔ 목장 문)
            2.5f, MainStreetY - GateHalf, 3.7f, MainStreetY - GateHalf,
            2.5f, MainStreetY + GateHalf, 3.7f, MainStreetY + GateHalf,
            6.4f, MainStreetY - GateHalf, 8f, MainStreetY - GateHalf,
            6.4f, MainStreetY + GateHalf, 8f, MainStreetY + GateHalf,
            // 목장: 서쪽 문 자리만 비운다.
            8f, 14.5f, 26f, 14.5f,
            8f, -12.5f, 26f, -12.5f,
            26f, -12.5f, 26f, 14.5f,
            8f, -12.5f, 8f, MainStreetY - GateHalf,
            8f, MainStreetY + GateHalf, 8f, 14.5f,
        };

        /// <summary>울타리 막힘 두께(타일, 줄 양쪽으로 이만큼). 그림 말뚝 폭에 맞춘다.</summary>
        public const float FenceHalfThickness = 0.15f;

        /// <summary>길 표본: (x, y, 반지름)이 이어진 배열. 이 원들의 합이 길이다.</summary>
        public static readonly float[] PathSamples;
        /// <summary>돌 깐 큰길 표본.</summary>
        public static readonly float[] PavedSamples;
        /// <summary>개울 표본: 길과 같은 방식.</summary>
        public static readonly float[] StreamSamples;

        /// <summary>개울이 걸친 가로 범위(타일). 범위 밖 점은 표본을 훑지 않고 바로 "물 아님"(매 걸음·끼임 검사가 수십만 번 부른다).</summary>
        private static readonly float StreamMinX, StreamMaxX;

        /// <summary>표본 사이 간격(타일). 반폭 0.8에 0.15면 원 사이에 틈이 없다.</summary>
        private const float SampleSpacing = 0.15f;

        static VillageLayout()
        {
            var paved = new List<float>();
            for (int i = 0; i < PavedControls.Length; i++) AppendStroke(paved, PavedControls[i], i, false);
            PavedSamples = paved.ToArray();
            var path = new List<float>();
            for (int i = 0; i < PathControls.Length; i++) AppendStroke(path, PathControls[i], i, i >= 6);
            PathSamples = path.ToArray();
            var water = new List<float>();
            AppendStroke(water, StreamControls, 9, true);
            StreamSamples = water.ToArray();
            StreamMinX = float.MaxValue; StreamMaxX = float.MinValue;
            for (int i = 0; i < StreamSamples.Length; i += 3)
            {
                if (StreamSamples[i] - StreamSamples[i + 2] < StreamMinX) StreamMinX = StreamSamples[i] - StreamSamples[i + 2];
                if (StreamSamples[i] + StreamSamples[i + 2] > StreamMaxX) StreamMaxX = StreamSamples[i] + StreamSamples[i + 2];
            }
        }

        /// <summary>
        /// 조절점을 매끈한 곡선으로 이어 (x, y, r) 표본을 붙인다. 토막 수는 길이에 맞춘다(긴 곧은 길도 가장자리가 울퉁불퉁하지 않게).
        /// wobble이면 반지름을 조금씩 흔들어 밟아 낸 길처럼(목장 길·개울), 아니면 곧은 마을 길.
        /// </summary>
        private static void AppendStroke(List<float> outList, float[] c, int salt, bool wobble)
        {
            int n = c.Length / 3;
            int k = 0;
            for (int i = 0; i < n - 1; i++)
            {
                int i0 = i > 0 ? i - 1 : 0, i3 = i + 2 < n ? i + 2 : n - 1;
                float sx = c[(i + 1) * 3] - c[i * 3], sy = c[(i + 1) * 3 + 1] - c[i * 3 + 1];
                int steps = (int)System.Math.Ceiling(System.Math.Sqrt(sx * sx + sy * sy) / SampleSpacing);
                if (steps < 4) steps = 4;
                for (int s = 0; s < steps; s++, k++)
                {
                    float t = s / (float)steps;
                    float x = CatmullRom(c[i0 * 3], c[i * 3], c[(i + 1) * 3], c[i3 * 3], t);
                    float y = CatmullRom(c[i0 * 3 + 1], c[i * 3 + 1], c[(i + 1) * 3 + 1], c[i3 * 3 + 1], t);
                    float r = c[i * 3 + 2] + (c[(i + 1) * 3 + 2] - c[i * 3 + 2]) * t;
                    // 흔들림: 사인 두 개를 겹쳐 반폭의 ±8%. 같은 표면 같은 결과(난수 없음).
                    if (wobble) r *= 1f + 0.06f * (float)System.Math.Sin(k * 0.37 + salt) + 0.02f * (float)System.Math.Sin(k * 1.31 + salt * 2);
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

        /// <summary>광장 가장자리 흔들림: 각도마다 반지름 배율(0.97~1.03). 큰길과 맞닿는 반듯한 마을 광장이라 작게.</summary>
        public static float PlazaWobble(float angle)
        {
            return 1f + 0.025f * (float)System.Math.Sin(angle * 3 + 2) + 0.008f * (float)System.Math.Sin(angle * 7);
        }

        /// <summary>돌 광장 안인지. margin은 타일 단위로 둘레를 넓힌다.</summary>
        public static bool InPlaza(float x, float y, float margin)
        {
            float dx = x - PlazaX, dy = y - PlazaY;
            float k = PlazaWobble((float)System.Math.Atan2(dy / PlazaRY, dx / PlazaRX));
            float nx = dx / (PlazaRX * k + margin), ny = dy / (PlazaRY * k + margin);
            return nx * nx + ny * ny <= 1f;
        }

        /// <summary>목장 연못 안인지.</summary>
        public static bool InPond(float x, float y, float margin)
        {
            float nx = (x - PondX) / (PondRX + margin), ny = (y - PondY) / (PondRY + margin);
            return nx * nx + ny * ny <= 1f;
        }

        /// <summary>개울 물 위인지(다리 바닥은 물로 치지 않는다).</summary>
        public static bool InWater(float x, float y, float margin)
        {
            if (x < StreamMinX - margin || x > StreamMaxX + margin) return false;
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

        /// <summary>길 위인지(돌 큰길·흙길·돌 광장·다리). 발소리를 자갈 소리로 바꿀 때와 장식 금지 구역에 쓴다.</summary>
        public static bool IsOnPath(float x, float y)
        {
            return InPlaza(x, y, 0f) || Bridge.Contains(x, y) || InSamples(PavedSamples, x, y, 0f) || InSamples(PathSamples, x, y, 0f);
        }

        /// <summary>울타리 줄 i의 막힘 사각형(미리 만들어 둔 표에서 읽는다).</summary>
        public static TileRect FenceRect(int i)
        {
            return FenceRects[i];
        }

        /// <summary>울타리 막힘 사각형 표. 매 걸음 새로 계산하지 않게 한 번만 만든다.</summary>
        private static readonly TileRect[] FenceRects = BuildFenceRects();

        private static TileRect[] BuildFenceRects()
        {
            var rects = new TileRect[FenceRuns.Length / 4];
            for (int i = 0; i < rects.Length; i++) rects[i] = MakeFenceRect(i);
            return rects;
        }

        private static TileRect MakeFenceRect(int i)
        {
            float x0 = FenceRuns[i * 4], y0 = FenceRuns[i * 4 + 1], x1 = FenceRuns[i * 4 + 2], y1 = FenceRuns[i * 4 + 3];
            float lx = x0 < x1 ? x0 : x1, hx = x0 < x1 ? x1 : x0, ly = y0 < y1 ? y0 : y1, hy = y0 < y1 ? y1 : y0;
            return new TileRect(lx - FenceHalfThickness, ly - FenceHalfThickness, hx - lx + FenceHalfThickness * 2, hy - ly + FenceHalfThickness * 2);
        }

        /// <summary>울타리 줄 수.</summary>
        public static int FenceCount { get { return FenceRuns.Length / 4; } }

        /// <summary>울타리(마을·목장·두 길) 안쪽인지: 목동이 다닐 수 있는 땅. 밖은 숲이라 장식 숲을 심는다.</summary>
        public static bool InsideFences(float x, float y)
        {
            if (TownFence.Contains(x, y) || RanchFence.Contains(x, y)) return true;
            if (x >= TownFence.XMax && x <= RanchFence.X && y >= MainStreetY - GateHalf && y <= MainStreetY + GateHalf) return true;   // 다리 길
            return y <= TownFence.Y && x >= MainStreetX - GateHalf && x <= MainStreetX + GateHalf;                                     // 출구 길
        }

        // ---- 고정 소품(우물·가로등·꽃밭) ----

        /// <summary>마을에 늘 서 있는 소품. 장식(VillageDecor)과 달리 씨앗과 상관없이 같은 자리다. 가로등은 길 모퉁이마다(밤에 구획이 보이게).</summary>
        public static readonly DecorItem[] Props =
        {
            new DecorItem { Kind = DecorKind.Well, X = PlazaX, Y = PlazaY - 0.4f },
            new DecorItem { Kind = DecorKind.Lamp, X = -23.9f, Y = -2.5f },
            new DecorItem { Kind = DecorKind.Lamp, X = -1.9f, Y = -2.5f },
            new DecorItem { Kind = DecorKind.Lamp, X = -13.1f, Y = -8.9f },
            new DecorItem { Kind = DecorKind.Lamp, X = -9.9f, Y = -8.9f },
            new DecorItem { Kind = DecorKind.Lamp, X = -13.1f, Y = 0.8f },
            new DecorItem { Kind = DecorKind.Lamp, X = -9.9f, Y = 0.8f },
            new DecorItem { Kind = DecorKind.Lamp, X = -21.3f, Y = -8.9f },
            new DecorItem { Kind = DecorKind.Lamp, X = -1.7f, Y = -8.9f },
            new DecorItem { Kind = DecorKind.Lamp, X = -21.3f, Y = 3.7f },
            new DecorItem { Kind = DecorKind.Lamp, X = 0.9f, Y = 3.7f },
            new DecorItem { Kind = DecorKind.Lamp, X = -9.6f, Y = -12.9f },
            new DecorItem { Kind = DecorKind.FlowerBed, X = -20.4f, Y = -5.9f },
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

        /// <summary>문 자리: 밑동 가운데 바로 아래(길 위). 모든 건물의 문이 길 쪽(아래)을 본다.</summary>
        public static void DoorOf(VillageSpot spot, out float x, out float y)
        {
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
        /// 이 점에 몸(반지름 radius)이 설 수 없으면 true: 세계 밖, 건물·이웃 집 밑동, 울타리, 개울(다리 빼고)·연못, 소품, 이웃, 막히는 장식(나무·바위).
        /// 매 프레임 불리므로 메모리를 새로 만들지 않는다.
        /// </summary>
        public static bool IsBlocked(float x, float y, float radius, List<DecorItem> decor)
        {
            if (x < -HalfWidth + radius || x > HalfWidth - radius || y < -HalfHeight + radius || y > HalfHeight - radius) return true;
            // 건물 밑동·이웃 집·울타리를 한 표(SolidRects)로 훑는다(끼임 검사가 수십만 번 불러 switch·계산을 줄였다).
            var solids = SolidRects;
            for (int i = 0; i < solids.Length; i++)
                if (solids[i].ContainsWithMargin(x, y, radius)) return true;
            if (InWater(x, y, radius * 0.5f)) return true;   // 물가에서 발끝이 살짝 물에 닿는 정도까지는 선다
            if (InPond(x, y, radius * 0.5f)) return true;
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

        /// <summary>막히는 사각형 전부(건물 밑동, 이웃 집, 울타리). 배치가 바뀌지 않아 한 번만 만든다.</summary>
        private static readonly TileRect[] SolidRects = BuildSolidRects();

        private static TileRect[] BuildSolidRects()
        {
            var list = new List<TileRect>();
            for (int i = 0; i < SpotCount; i++) list.Add(Footprint((VillageSpot)i));
            list.AddRange(Houses);
            for (int i = 0; i < FenceRuns.Length / 4; i++) list.Add(MakeFenceRect(i));
            return list.ToArray();
        }

        private static bool BlocksAt(DecorItem d, float x, float y, float radius)
        {
            if (!VillageDecor.Blocks(d.Kind)) return false;
            float dx = x - d.X, dy = y - d.Y, r = radius + VillageDecor.TrunkRadius(d.Kind);
            return dx * dx + dy * dy < r * r;
        }

        /// <summary>장식을 놓으면 안 되는 곳: 길·광장·다리, 개울과 물가, 연못, 건물·집 밑동과 그 둘레, 문 앞, 울타리 둘레, 목장 안, 소품, 출구, 시작 자리.</summary>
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
            if (InSamples(PathSamples, x, y, 0.6f) || InSamples(PavedSamples, x, y, 0.6f) || InPlaza(x, y, 0.6f) || Bridge.ContainsWithMargin(x, y, 0.8f)) return true;
            if (InSamples(StreamSamples, x, y, 0.5f)) return true;   // 물 위·물가에는 장식을 두지 않는다(작업 규칙 10번)
            if (InPond(x, y, 0.6f)) return true;
            // 목장 안은 목장 일(작업대·쉼터)이 자리를 정하므로 무작위 장식을 두지 않는다.
            if (RanchFence.Contains(x, y)) return true;
            for (int i = 0; i < SpotCount; i++)
            {
                if (Footprint((VillageSpot)i).ContainsWithMargin(x, y, buildingMargin)) return true;
                float dx, dy;
                DoorOf((VillageSpot)i, out dx, out dy);
                if ((x - dx) * (x - dx) + (y - dy) * (y - dy) < 4f) return true;
            }
            for (int i = 0; i < Houses.Length; i++)
                if (Houses[i].ContainsWithMargin(x, y, buildingMargin)) return true;
            int fences = FenceCount;
            for (int i = 0; i < fences; i++)
                if (FenceRect(i).ContainsWithMargin(x, y, 0.5f)) return true;   // 울타리에 나무가 박혀 보이지 않게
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
