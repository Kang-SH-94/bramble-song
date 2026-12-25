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

        // 마을 6판(12-21 사용자: 5판 십자 큰길·네모 구획이 "마을 구조 자체가 마을처럼 안 보인다" → 참고 그림대로 다시 짬, 시안 승인).
        // 세계는 가로 56 × 세로 33타일, 화면(가로 30 × 세로 약 16.9)보다 커서 카메라가 목동을 따라 가로·세로로 움직인다.
        // 왼쪽 마을: 가운데 큰 나무 잔디 광장(둥근 섬)을 고리 흙길이 감싸고, 고리에서 굽은 갈래 길이 여섯 방향으로 뻗는다.
        // 집은 2~3채씩 길을 향해 무리 짓고(내 집·장터, 보리네·부화장, 공방·미루네, 다온네·우물), 문에서 길까지 짧은 샛길을 낸다.
        // 마을 경계는 지형 따라 굽은 울타리(남쪽 문 = 서식지, 동쪽 문 = 다리 건너 목장). 오른쪽 목장(18×27)은 5판 그대로.
        // 울타리 밖(숲)은 걸어 들어갈 수 없다: 마을·목장·두 길(남쪽 출구 길, 다리 길)만 다닌다.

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

        /// <summary>마을에 들어온 자리: 남쪽 마을 문 바로 안쪽 갈래 길 위.</summary>
        public const float SpawnX = -12f, SpawnY = -12.2f;

        // ---- 큰 틀(타일) ----
        /// <summary>목장 울타리 사각형. 안쪽 배치(작업 마당·쉼터)는 목장 일 규칙이 정한다.</summary>
        public static readonly TileRect RanchFence = new TileRect(8f, -12.5f, 18f, 27f);

        /// <summary>남쪽 문·출구 길 가운데 x, 동쪽 문·다리 길 가운데 y.</summary>
        public const float SouthGateX = -12f, EastGateY = -4f;
        /// <summary>마을 울타리가 지나는 가장 낮은 y(남쪽 문 자리).</summary>
        public const float TownBottomY = -13.5f;
        /// <summary>갈래 길 반폭(1.7칸: 목동과 동료가 엇갈려도 넉넉, 끼임 지적), 고리 길 반폭.</summary>
        public const float SpokeHalf = 0.85f, RingHalf = 0.95f;
        /// <summary>문(울타리 틈) 반폭. 길보다 넓게 둔다.</summary>
        public const float GateHalf = 1.6f;

        /// <summary>남쪽 마을 문 밖 길 끝: 여기서 E를 누르면 서식지 지도로 간다.</summary>
        public static readonly TileRect Exit = new TileRect(SouthGateX - 1f, -HalfHeight, 2f, 0.8f);

        /// <summary>
        /// 목장 라비가 노니는 풀밭(목장 북쪽, 연못·큰 나무 위). 그림만 걷고 막힘 검사는 안 하므로 안에 막히는 것이 없어야 한다.
        /// 목동도 걸어 들어갈 수 있다(울타리 안 목장).
        /// </summary>
        public static readonly TileRect Pen = new TileRect(9.2f, 8.2f, 15.6f, 5.6f);

        /// <summary>목장 쉼터 연못(타원). 물이라 막힌다.</summary>
        public const float PondX = 19.6f, PondY = 5.4f, PondRX = 2.6f, PondRY = 1.4f;

        // 건물 밑동(막히는 곳)은 그림의 벽 폭에 맞춘다(지붕 처마·사일로는 막지 않는다). 그림은 밑동 가운데를 기준점으로 놓는다.
        // 집 무리: 남서(내 집·장터), 남동(보리네·부화장), 동(무대), 북서(공방·미루네), 북동(다온네). 그림이 길 위로 튀어나오지 않게 검사한다.
        private static readonly TileRect WorkshopFoot = new TileRect(-22.9f, -0.3f, 4.6f, 1.8f);
        // 게시판: 큰 나무 광장 남쪽 가장자리, 고리 길을 바라본다(마을 한가운데라 처음 들어와도 보인다).
        private static readonly TileRect BoardFoot = new TileRect(-12.75f, -4.2f, 1.5f, 0.5f);
        // 무대: 광장 동쪽, 목장 가는 길가(공연 때 고리 길·광장이 객석).
        private static readonly TileRect StageFoot = new TileRect(-5.2f, -1.5f, 4f, 1.6f);
        private static readonly TileRect CabinFoot = new TileRect(-20.5f, -8.2f, 3.4f, 1.6f);
        private static readonly TileRect StallFoot = new TileRect(-16.6f, -8.2f, 2.5f, 1.2f);
        private static readonly TileRect NurseryFoot = new TileRect(-2.4f, -8.1f, 2.8f, 1.6f);
        // 헛간: 목장 문 바로 안 북쪽, 앞문이 목장 길을 본다.
        private static readonly TileRect RanchFoot = new TileRect(9.8f, -2.4f, 3.2f, 1.8f);

        /// <summary>이웃 집(들어가지 않는 집, 막히기만 한다). 그림 기준점은 밑동 가운데.</summary>
        public static readonly TileRect[] Houses =
        {
            new TileRect(-7.2f, -8.6f, 3.4f, 1.6f),   // 보리네(남동 무리)
            new TileRect(-21.3f, 6.4f, 3.4f, 1.6f),   // 미루네(북서 무리)
            new TileRect(-9.7f, 6.1f, 3.4f, 1.6f),    // 다온네(북동 무리)
        };

        /// <summary>
        /// 정류장 쉼터(들어가는 문이 없는 구조물, 12-23 사용자 확정). 뒤 울타리·의자 자리만 막아서 앞은 걸어 다닌다.
        /// 남동 골목 길가, 보리네 왼쪽: 광장에서 남쪽 문으로 가는 길에 저절로 눈에 띈다. 그림이 새 화풍에만 있어 스위치를 끄면 없다.
        /// </summary>
        public static readonly TileRect StopFoot = new TileRect(-11.0f, -8.8f, 3.3f, 0.7f);
        public static bool HasStop { get { return NewArtRules.VillageEnabled; } }

        // ---- 광장·길·개울 모양 ----
        // 길은 (x, y, 반폭)을 잇는 선을 촘촘한 원으로 찍어 만든다. 그림(VillageGround)과 막힘·발소리 판정이 같은 표본을 쓴다.

        /// <summary>큰 나무 잔디 광장(둥근 섬, 걸을 수 있는 잔디). 고리 길이 둘레를 감싼다. 장식은 두지 않는다.</summary>
        public const float PlazaX = -12f, PlazaY = -1.9f, PlazaRX = 3.0f, PlazaRY = 2.3f;
        /// <summary>고리 길 가운데 선 반지름(가로, 세로).</summary>
        public const float RingRX = 4.4f, RingRY = 3.6f;

        /// <summary>돌 깐 길 조절점. 6판은 모두 흙길이라 비어 있다(그림·판정 코드는 그대로 둔다).</summary>
        private static readonly float[][] PavedControls = new float[0][];

        /// <summary>흙길 조절점: 갈래 길·집 앞 샛길·문 밖 길·다리 길·목장 길. 고리 길은 BuildRing이 따로 만든다.</summary>
        private static readonly float[][] PathControls =
        {
            new[] { -12f, -5.7f, RingHalf,  -12.8f, -8.5f, SpokeHalf,  -11.6f, -11.3f, SpokeHalf,  -12f, -13.9f, SpokeHalf,  -12f, -16.8f, SpokeHalf },  // 남(서식지 문)
            new[] { -7.6f, -2.3f, RingHalf,  -4.5f, -3.9f, SpokeHalf,  -1f, -3.6f, SpokeHalf,  2.6f, EastGateY, BridgeRoadHalf,  4.2f, EastGateY, BridgeRoadHalf },        // 동(목장 문 → 다리)
            new[] { -16.4f, -2.5f, RingHalf,  -19.2f, -3.5f, SpokeHalf,  -22.4f, -5.4f, SpokeHalf,  -22.7f, -9.1f, SpokeHalf },                        // 서(내 집)
            new[] { -15f, 1.4f, RingHalf,  -17.4f, 3.7f, SpokeHalf,  -20.8f, 5.1f, SpokeHalf,  -22.4f, 4.7f, SpokeHalf },                            // 북서(미루네)
            new[] { -9f, 1.4f, RingHalf,  -6.4f, 4.3f, SpokeHalf,  -3.4f, 5.9f, SpokeHalf,  -1.6f, 5.3f, SpokeHalf },                                // 북동(다온네)
            new[] { -11.9f, -9.1f, SpokeHalf,  -8.5f, -9.9f, SpokeHalf,  -4.4f, -9.7f, SpokeHalf },                                                // 남동 골목(보리네·부화장)
            // 집 앞 샛길(문 바로 아래 → 가까운 길). 벽 밑에서 시작해 그림이 샛길 위로 겹치지 않는다.
            new[] { -18.8f, -8.9f, 0.55f,  -21.9f, -9.0f, 0.6f },     // 내 집
            new[] { -15.35f, -8.8f, 0.55f,  -12.9f, -9.1f, 0.6f },     // 장터
            new[] { -5.5f, -9.2f, 0.55f,  -5.5f, -9.8f, 0.6f },       // 보리네
            new[] { -1.0f, -8.7f, 0.55f,  -3.6f, -9.6f, 0.6f },       // 부화장
            new[] { -20.6f, -0.9f, 0.55f,  -18.6f, -3.1f, 0.6f },     // 공방
            new[] { -19.6f, 5.8f, 0.55f,  -20f, 4.9f, 0.6f },         // 미루네
            new[] { -8f, 5.5f, 0.55f,  -6.6f, 4.3f, 0.6f },           // 다온네
            new[] { -3.2f, -2.1f, 0.55f,  -4f, -3.5f, 0.6f },         // 무대
            // 다리 → 목장 문 → 갈림길 → 쉼터·작업 마당(목장 쪽은 5판 그대로)
            new[] { 6.0f, EastGateY, BridgeRoadHalf,  8.6f, EastGateY, BridgeRoadHalf,  12.4f, -3.7f, 1.0f,  16.0f, -4.4f, 1.0f },
            new[] { 16.0f, -4.4f, 0.9f,  16.4f, -1.2f, 0.9f,  15.6f, 2.8f, 0.85f },
            new[] { 16.0f, -4.4f, 0.9f,  17.6f, -6.4f, 0.9f },
            new[] { 12.9f, -8.9f, 2.3f,  22.1f, -8.9f, 2.3f },
        };

        /// <summary>PathControls 중 이 번호부터는 목장 길(흔들림을 준다). 마을 길은 앞쪽.</summary>
        private const int RanchPathStart = 14;

        /// <summary>개울 조절점(위에서 아래로, 세계 밖까지).</summary>
        private static readonly float[] StreamControls =
        {
            5.6f, 17.5f, 0.95f,  4.8f, 13.5f, 1.0f,  5.8f, 5.5f, 1.05f,  5.1f, -2.5f, 1.05f,  4.5f, -10.5f, 1.0f,  5.4f, -17.5f, 0.95f,
        };

        /// <summary>나무다리 바닥(지나갈 수 있는 곳). 이 안에서는 물이 막지 않는다. 그림은 이 사각형 가운데 아래를 기준점으로 놓는다.</summary>
        // 다리 바닥(난간 뺀 판자 면) 높이. 넉넉한 몸(VillageRoominess.RoomyRadius 0.6 → 폭 1.2)이 지나갈 만큼 둔다.
        public const float BridgeDeckHeight = 1.3f;

        // 다리 양쪽 흙길 반폭. 맨흙 폭 = 다리 판자 바닥 폭(난간 빼고)으로 맞춘다(사용자 확정 12-21: 다리와 길 비율은
        // 난간이 아니라 바닥 기준, 잔디 테두리가 아니라 안쪽 흙 기준). 바닥과 다르면 길이 다리 앞에서 갑자기 넓어지거나 좁아진다.
        public const float BridgeRoadHalf = BridgeDeckHeight * 0.5f;

        public static readonly TileRect Bridge = new TileRect(3.6f, EastGateY - BridgeDeckHeight * 0.5f, 3.0f, BridgeDeckHeight);

        // ---- 울타리 ----
        /// <summary>
        /// 울타리 줄: (x0, y0, x1, y1)×n. 비스듬해도 된다(마을 울타리는 지형 따라 굽는다). 문 자리는 줄을 끊어 비운다.
        /// 그림(VillageScreen)은 1타일마다 울타리 조각을 박고, 막힘은 선분에서 몸까지 거리로 본다.
        /// </summary>
        public static readonly float[] FenceRuns;

        /// <summary>마을 울타리 꼭짓점(닫힌 둘레): 남쪽 문 동쪽에서 시작해 동쪽 문 → 북 → 서 → 남쪽 문 서쪽. 문 두 곳은 틈.</summary>
        private static readonly float[] TownOutline =
        {
            SouthGateX + GateHalf, TownBottomY,  -5.4f, -13f,  -0.6f, -11.3f,  1.9f, -8.1f,  2.5f, EastGateY - GateHalf,   // ← 동쪽 문 틈
            2.5f, EastGateY + GateHalf,  2.2f, 2.1f,  0f, 6.9f,  -4.8f, 9.1f,  -12f, 9.7f,  -19.5f, 10.4f,  -24.4f, 8.6f,
            -24.7f, 1.5f,  -25f, -3.5f,  -24.4f, -8.5f,  -21.6f, -11.9f,  -17f, -13.1f,  SouthGateX - GateHalf, TownBottomY,   // ← 남쪽 문 틈
        };
        /// <summary>TownOutline에서 동쪽 문 틈 앞 꼭짓점 번호(이 점과 다음 점 사이는 울타리를 치지 않는다).</summary>
        private const int EastGateVertex = 4;

        private static float[] BuildFenceRuns()
        {
            var runs = new List<float>();
            int n = TownOutline.Length / 2;
            for (int i = 0; i < n - 1; i++)   // 마지막 점 → 첫 점(남쪽 문)은 잇지 않는다
            {
                if (i == EastGateVertex) continue;
                runs.Add(TownOutline[i * 2]); runs.Add(TownOutline[i * 2 + 1]); runs.Add(TownOutline[i * 2 + 2]); runs.Add(TownOutline[i * 2 + 3]);
            }
            float[] fixedRuns =
            {
                // 남쪽 문 밖 출구 길 양옆(숲으로 새지 않게)
                SouthGateX - GateHalf, -HalfHeight, SouthGateX - GateHalf, TownBottomY,
                SouthGateX + GateHalf, -HalfHeight, SouthGateX + GateHalf, TownBottomY,
                // 다리 길 양옆(마을 문 ↔ 개울, 개울 ↔ 목장 문)
                2.5f, EastGateY - GateHalf, 3.7f, EastGateY - GateHalf,
                2.5f, EastGateY + GateHalf, 3.7f, EastGateY + GateHalf,
                6.4f, EastGateY - GateHalf, 8f, EastGateY - GateHalf,
                6.4f, EastGateY + GateHalf, 8f, EastGateY + GateHalf,
                // 목장: 서쪽 문 자리만 비운다.
                8f, 14.5f, 26f, 14.5f,
                8f, -12.5f, 26f, -12.5f,
                26f, -12.5f, 26f, 14.5f,
                8f, -12.5f, 8f, EastGateY - GateHalf,
                8f, EastGateY + GateHalf, 8f, 14.5f,
            };
            runs.AddRange(fixedRuns);
            return runs.ToArray();
        }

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
            FenceRuns = BuildFenceRuns();
            var paved = new List<float>();
            for (int i = 0; i < PavedControls.Length; i++) AppendStroke(paved, PavedControls[i], i, false);
            PavedSamples = paved.ToArray();
            var path = new List<float>();
            AppendStroke(path, BuildRing(), 30, false);
            for (int i = 0; i < PathControls.Length; i++) AppendStroke(path, PathControls[i], i, i >= RanchPathStart);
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

        /// <summary>고리 길 조절점: 광장 둘레 타원 위 24점(처음 점을 끝에 한 번 더 넣어 닫는다).</summary>
        private static float[] BuildRing()
        {
            const int n = 24;
            var c = new float[(n + 1) * 3];
            for (int i = 0; i <= n; i++)
            {
                double a = i * 2 * System.Math.PI / n;
                c[i * 3] = PlazaX + RingRX * (float)System.Math.Cos(a);
                c[i * 3 + 1] = PlazaY + RingRY * (float)System.Math.Sin(a);
                c[i * 3 + 2] = RingHalf;
            }
            return c;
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

        /// <summary>광장 가장자리 흔들림: 각도마다 반지름 배율(0.97~1.03). 다듬은 잔디 섬이라 작게.</summary>
        public static float PlazaWobble(float angle)
        {
            return 1f + 0.025f * (float)System.Math.Sin(angle * 3 + 2) + 0.008f * (float)System.Math.Sin(angle * 7);
        }

        /// <summary>큰 나무 잔디 광장(섬) 안인지. margin은 타일 단위로 둘레를 넓힌다.</summary>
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

        /// <summary>길 위인지(흙길·다리). 잔디 광장은 길이 아니다. 발소리를 자갈 소리로 바꿀 때와 장식 금지 구역에 쓴다.</summary>
        public static bool IsOnPath(float x, float y)
        {
            return Bridge.Contains(x, y) || InSamples(PavedSamples, x, y, 0f) || InSamples(PathSamples, x, y, 0f);
        }

        /// <summary>울타리 줄 수.</summary>
        public static int FenceCount { get { return FenceRuns.Length / 4; } }

        /// <summary>(x, y)에서 울타리 줄 i까지 거리(타일). 비스듬한 줄도 같은 식으로 본다.</summary>
        public static float FenceDistance(int i, float x, float y)
        {
            float x0 = FenceRuns[i * 4], y0 = FenceRuns[i * 4 + 1], x1 = FenceRuns[i * 4 + 2], y1 = FenceRuns[i * 4 + 3];
            float dx = x1 - x0, dy = y1 - y0, len2 = dx * dx + dy * dy;
            float t = len2 > 0f ? ((x - x0) * dx + (y - y0) * dy) / len2 : 0f;
            if (t < 0f) t = 0f; else if (t > 1f) t = 1f;
            float px = x0 + dx * t - x, py = y0 + dy * t - y;
            return (float)System.Math.Sqrt(px * px + py * py);
        }

        /// <summary>몸(반지름 radius)이 울타리에 닿는지. 먼 줄은 둘레 사각형으로 먼저 거른다(매 걸음 불림).</summary>
        public static bool TouchesFence(float x, float y, float radius)
        {
            float reach = radius + FenceHalfThickness;
            for (int i = 0; i < FenceRuns.Length; i += 4)
            {
                float lx = FenceRuns[i] < FenceRuns[i + 2] ? FenceRuns[i] : FenceRuns[i + 2];
                float hx = FenceRuns[i] < FenceRuns[i + 2] ? FenceRuns[i + 2] : FenceRuns[i];
                float ly = FenceRuns[i + 1] < FenceRuns[i + 3] ? FenceRuns[i + 1] : FenceRuns[i + 3];
                float hy = FenceRuns[i + 1] < FenceRuns[i + 3] ? FenceRuns[i + 3] : FenceRuns[i + 1];
                if (x < lx - reach || x > hx + reach || y < ly - reach || y > hy + reach) continue;
                if (FenceDistance(i / 4, x, y) < reach) return true;
            }
            return false;
        }

        /// <summary>마을 울타리 둘레(문 틈까지 이어 닫은 다각형) 안인지.</summary>
        public static bool InsideTown(float x, float y)
        {
            bool inside = false;
            int n = TownOutline.Length / 2;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float xi = TownOutline[i * 2], yi = TownOutline[i * 2 + 1], xj = TownOutline[j * 2], yj = TownOutline[j * 2 + 1];
                if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
            }
            return inside;
        }

        /// <summary>울타리(마을·목장·두 길) 안쪽인지: 목동이 다닐 수 있는 땅. 밖은 숲이라 장식 숲을 심는다.</summary>
        public static bool InsideFences(float x, float y)
        {
            if (RanchFence.Contains(x, y) || InsideTown(x, y)) return true;
            if (x >= 2.2f && x <= RanchFence.X && y >= EastGateY - GateHalf && y <= EastGateY + GateHalf) return true;    // 다리 길
            return y <= TownBottomY && x >= SouthGateX - GateHalf && x <= SouthGateX + GateHalf;                         // 출구 길
        }

        // ---- 고정 소품(우물·가로등·꽃밭) ----

        /// <summary>마을에 늘 서 있는 소품. 장식(VillageDecor)과 달리 씨앗과 상관없이 같은 자리다. 가로등은 길 모퉁이마다(밤에 구획이 보이게).</summary>
        public static readonly DecorItem[] Props = BuildProps();

        private static DecorItem[] BuildProps()
        {
            var list = new List<DecorItem>
            {
                // 광장 가운데 큰 나무(마을의 표지). 새 화풍은 마을 숲 나무와 다른 넓은 나무를 쓴다.
                new DecorItem { Kind = NewArtRules.VillageEnabled ? DecorKind.BigTree : DecorKind.Tree, X = PlazaX, Y = PlazaY + 0.2f },
                new DecorItem { Kind = DecorKind.Well, X = -9.2f, Y = 3.1f },              // 북동 무리 앞 우물
                new DecorItem { Kind = DecorKind.Lamp, X = -14f, Y = -6.5f },
                new DecorItem { Kind = DecorKind.Lamp, X = -9.6f, Y = -6.5f },
                new DecorItem { Kind = DecorKind.Lamp, X = -7.1f, Y = -4.3f },
                new DecorItem { Kind = DecorKind.Lamp, X = -16.9f, Y = -4.3f },
                new DecorItem { Kind = DecorKind.Lamp, X = -16.6f, Y = 1.0f },
                new DecorItem { Kind = DecorKind.Lamp, X = -7.4f, Y = 1.0f },
                new DecorItem { Kind = DecorKind.Lamp, X = -10.6f, Y = -12.7f },
                new DecorItem { Kind = DecorKind.Lamp, X = 1.4f, Y = -5.1f },
                new DecorItem { Kind = DecorKind.FlowerBed, X = -16.4f, Y = -9.6f },
            };
            // 새 화풍 시안(12-22 사용자 확정)에 있던 살림살이. 옛 그림에는 없어 새 그림을 켰을 때만 놓는다.
            // 길·문 앞·좁은 틈을 만들지 않는 자리만 골랐다(VillageRoominessTests가 지킨다).
            if (NewArtRules.VillageEnabled)
            {
                list.Add(new DecorItem { Kind = DecorKind.BigTree, X = -14.8f, Y = 6.7f });   // 윗마을 놀이터 나무(다온 자리)
                list.Add(new DecorItem { Kind = DecorKind.Cherry, X = -7.9f, Y = -7.4f });    // 정류장 옆 벚나무(꽃잎이 의자까지 날아온다)
                list.Add(new DecorItem { Kind = DecorKind.PostBox, X = -13.5f, Y = -3.75f }); // 게시판 옆 우체통
                list.Add(new DecorItem { Kind = DecorKind.Bench, X = -11.7f, Y = 5.3f });
                list.Add(new DecorItem { Kind = DecorKind.Bench, X = -14.3f, Y = -1.7f });      // 광장 양쪽
                list.Add(new DecorItem { Kind = DecorKind.Bench, X = -9.7f, Y = -1.7f });
                list.Add(new DecorItem { Kind = DecorKind.Planter, X = -3.3f, Y = -8.3f });   // 보리네와 부화장 사이
                list.Add(new DecorItem { Kind = DecorKind.Planter, X = -17.4f, Y = 6.2f });   // 미루네 옆
                list.Add(new DecorItem { Kind = DecorKind.Hedge, X = -20f, Y = -10.2f });   // 내 집 앞뜰
                list.Add(new DecorItem { Kind = DecorKind.Hedge, X = -19f, Y = -10.2f });
                list.Add(new DecorItem { Kind = DecorKind.Hedge, X = -18f, Y = -10.2f });
                list.Add(new DecorItem { Kind = DecorKind.VegBed, X = -15.7f, Y = -11.9f });  // 텃밭: 내 집, 보리네, 약초밭(미루), 다온네
                list.Add(new DecorItem { Kind = DecorKind.VegBed, X = -7.6f, Y = -11.7f });
                list.Add(new DecorItem { Kind = DecorKind.VegBed, X = -22.9f, Y = 2.7f });
                list.Add(new DecorItem { Kind = DecorKind.VegBed, X = -1.6f, Y = 2.6f });
            }
            return list.ToArray();
        }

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
        /// <param name="away">이야기 때문에 제자리를 떠난 이웃(NeighborId 숫자). 빈자리에 보이지 않는 벽이 남지 않게 건너뛴다. 없으면 -1.</param>
        public static bool IsBlocked(float x, float y, float radius, List<DecorItem> decor, int away = -1)
        {
            if (x < -HalfWidth + radius || x > HalfWidth - radius || y < -HalfHeight + radius || y > HalfHeight - radius) return true;
            // 건물 밑동·이웃 집을 한 표(SolidRects)로 훑는다(끼임 검사가 수십만 번 불러 switch·계산을 줄였다).
            var solids = SolidRects;
            for (int i = 0; i < solids.Length; i++)
                if (solids[i].ContainsWithMargin(x, y, radius)) return true;
            if (TouchesFence(x, y, radius)) return true;
            if (InWater(x, y, radius * 0.5f)) return true;   // 물가에서 발끝이 살짝 물에 닿는 정도까지는 선다
            if (InPond(x, y, radius * 0.5f)) return true;
            for (int i = 0; i < Props.Length; i++)
                if (BlocksAt(Props[i], x, y, radius)) return true;
            // 이웃(사람)은 지나갈 수 없다. 작은 원으로 막아 좁은 길은 막지 않는다.
            for (int i = 0; i < NeighborRules.Count; i++)
            {
                if (i == away) continue;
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

        /// <summary>막히는 사각형 전부(건물 밑동, 이웃 집). 울타리는 비스듬한 선이라 TouchesFence가 따로 본다.</summary>
        private static readonly TileRect[] SolidRects = BuildSolidRects();

        private static TileRect[] BuildSolidRects()
        {
            var list = new List<TileRect>();
            for (int i = 0; i < SpotCount; i++) list.Add(Footprint((VillageSpot)i));
            list.AddRange(Houses);
            if (HasStop) list.Add(StopFoot);
            return list.ToArray();
        }

        private static bool BlocksAt(DecorItem d, float x, float y, float radius)
        {
            if (!VillageDecor.Blocks(d.Kind)) return false;
            float dx = x - d.X, dy = y - d.Y, r = radius + VillageDecor.TrunkRadius(d.Kind);
            return dx * dx + dy * dy < r * r;
        }

        /// <summary>장식을 놓으면 안 되는 곳: 길·잔디 광장·다리, 개울과 물가, 연못, 건물·집 밑동과 그 둘레, 문 앞, 울타리 둘레, 목장 안, 소품, 출구, 시작 자리.</summary>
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
            if (InSamples(PathSamples, x, y, 0.6f) || InSamples(PavedSamples, x, y, 0.6f) || InPlaza(x, y, 0.3f) || Bridge.ContainsWithMargin(x, y, 0.8f)) return true;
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
            if (HasStop && StopFoot.ContainsWithMargin(x, y, buildingMargin)) return true;
            if (TouchesFence(x, y, 0.5f)) return true;   // 울타리에 나무가 박혀 보이지 않게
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
