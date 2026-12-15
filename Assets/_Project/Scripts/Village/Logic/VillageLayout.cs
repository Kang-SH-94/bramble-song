// 역할: 마을 화면의 배치 표(건물 자리, 문, 길, 목장 울타리, 출구)와 막힘 검사.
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

        public const float SpawnX = -3.5f, SpawnY = -1.5f;

        /// <summary>아래쪽 가운데 길 끝: 여기로 걸어가면 서식지 지도로 간다.</summary>
        public static readonly TileRect Exit = new TileRect(-4.5f, -HalfHeight, 2f, 0.8f);

        /// <summary>괴물이 노는 목장 울타리 안. 플레이어는 들어가지 않는다(울타리가 막는다).</summary>
        public static readonly TileRect Pen = new TileRect(3f, -5.8f, 10.5f, 6.3f);

        // 건물 밑동(막히는 곳). 그림은 밑동 가운데를 기준점(Pivot)으로 놓는다.
        // 가로는 그림 폭과 같게(목장 64px = 4타일, 나머지 48px = 3타일), 세로는 그림 높이(37~44px)보다 조금 낮게 해서
        // 지붕 끝은 막지 않는다. 보이는 벽보다 바깥에서 막히지 않게 한다 (작업 규칙 10번).
        private static readonly TileRect RanchFoot = new TileRect(9f, 2.4f, 4f, 2f);
        private static readonly TileRect WorkshopFoot = new TileRect(-5f, 2.2f, 3f, 2f);
        private static readonly TileRect NurseryFoot = new TileRect(-12f, -3.4f, 3f, 2f);
        private static readonly TileRect CabinFoot = new TileRect(-12.5f, 2.2f, 3f, 2f);
        // 의뢰 게시판: 윗길 바로 위, 공방과 목장 사이 빈터. 그림 24px = 1.5타일, 기둥 두 개라 밑동은 얇게.
        private static readonly TileRect BoardFoot = new TileRect(0.5f, 2.3f, 1.5f, 0.5f);
        // 장터(떠돌이 상인 좌판): 아랫길 바로 위, 부화장과 큰길 사이. 그림 40px = 2.5타일. 상인이 없는 날도 빈 좌판이 서 있어서 늘 막힌다.
        private static readonly TileRect StallFoot = new TileRect(-8f, -3.4f, 2.5f, 1.2f);
        // 무대(하모니 밴드): 윗길 위, 의뢰 게시판과 목장 사이. 그림 64px = 4타일. 왼쪽 이웃 소소(2.8, 2.6)와 0.8타일 넘게 띄운다.
        // 마루가 낮은 열린 무대라 밑동도 낮게 잡는다(뒤 가림막 위는 막지 않는다).
        private static readonly TileRect StageFoot = new TileRect(3.9f, 2.3f, 4f, 1.6f);

        /// <summary>
        /// 길(보호 구역). 장식을 놓지 않고, 모든 문과 출구가 이 길로 이어진다.
        /// 큰길은 출구에서 위로, 윗길은 오두막·공방·목장 문 앞을 지나고, 아랫길은 부화장 문 앞으로 간다.
        /// </summary>
        public static readonly TileRect[] Paths =
        {
            new TileRect(-4.5f, -HalfHeight, 2f, HalfHeight + 2f),
            new TileRect(-12.5f, 0.6f, 25f, 1.4f),
            new TileRect(-12f, -5f, 9.5f, 1.4f),
        };

        /// <summary>길 위인지(발소리를 자갈 소리로 바꿀 때 쓴다).</summary>
        public static bool IsOnPath(float x, float y)
        {
            for (int i = 0; i < Paths.Length; i++)
                if (Paths[i].Contains(x, y)) return true;
            return false;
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

        /// <summary>문 자리: 밑동 가운데 바로 아래(길 위).</summary>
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
        /// 이 점에 몸(반지름 radius)이 설 수 없으면 true: 화면 밖, 건물 밑동, 목장 울타리, 막히는 장식(나무·바위).
        /// 매 프레임 불리므로 메모리를 새로 만들지 않는다.
        /// </summary>
        public static bool IsBlocked(float x, float y, float radius, List<DecorItem> decor)
        {
            if (x < -HalfWidth + radius || x > HalfWidth - radius || y < -HalfHeight + radius || y > HalfHeight - radius) return true;
            for (int i = 0; i < SpotCount; i++)
                if (Footprint((VillageSpot)i).ContainsWithMargin(x, y, radius)) return true;
            if (Pen.ContainsWithMargin(x, y, radius)) return true;
            // 이웃(사람)은 지나갈 수 없다. 작은 원으로 막아 좁은 길은 막지 않는다.
            for (int i = 0; i < NeighborRules.Count; i++)
            {
                float nx, ny;
                NeighborRules.PositionOf((NeighborId)i, out nx, out ny);
                float dx = x - nx, dy = y - ny, r = radius + NeighborRules.BodyRadius;
                if (dx * dx + dy * dy < r * r) return true;
            }
            if (decor != null)
            {
                for (int i = 0; i < decor.Count; i++)
                {
                    var d = decor[i];
                    if (!VillageDecor.Blocks(d.Kind)) continue;
                    float dx = x - d.X, dy = y - d.Y, r = radius + VillageDecor.TrunkRadius(d.Kind);
                    if (dx * dx + dy * dy < r * r) return true;
                }
            }
            return false;
        }

        /// <summary>장식을 놓으면 안 되는 곳: 길, 건물 밑동과 그 둘레 1타일, 문 앞, 울타리 둘레, 출구, 시작 자리.</summary>
        public static bool IsProtected(float x, float y)
        {
            for (int i = 0; i < Paths.Length; i++)
                if (Paths[i].ContainsWithMargin(x, y, 0.6f)) return true;
            for (int i = 0; i < SpotCount; i++)
            {
                if (Footprint((VillageSpot)i).ContainsWithMargin(x, y, 1f)) return true;
                float dx, dy;
                DoorOf((VillageSpot)i, out dx, out dy);
                if ((x - dx) * (x - dx) + (y - dy) * (y - dy) < 4f) return true;
            }
            if (Pen.ContainsWithMargin(x, y, 0.8f)) return true;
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
