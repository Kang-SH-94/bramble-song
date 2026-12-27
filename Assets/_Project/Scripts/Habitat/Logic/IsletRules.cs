// 역할: 늪 한가운데 작은 섬의 자리와 규칙. 물가 말뚝에서 판자 다리를 놓으면 물 위를 걸어 섬으로 건너가고, 섬에 있는 것은 직접 줍는다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 그림은 HabitatIslet, 쓰는 순간은 HabitatControllerIslet, 가상 플레이(tools/PlaySim)가 함께 쓴다.
// 왜: 처음에는 다리를 놓자마자 재료만 들어와 "건너는데 왜 재료를 얻어?"라는 지적을 받았다(사용자 12-27). 다리는 걸어서 건너는 길이어야 한다.
//     늪에만 넓은 물이 있어 늪 세 구역에 하나씩 둔다. 섬에는 없어도 되는 덤만 있어, 다리를 안 챙겨도 진행이 막히지 않는다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>섬 하나의 자리(칸).</summary>
    public sealed class Islet
    {
        public int Zone;
        /// <summary>섬을 둘러싼 네모의 왼쪽 아래 칸. 크기는 IsletRules.Width x Height이고 네 귀퉁이는 물이다.</summary>
        public GridPoint At;
        /// <summary>다리가 놓이는 물 칸 네모의 왼쪽 아래.</summary>
        public GridPoint Bridge;
        /// <summary>세로 다리(위아래로 걷는다)인지. 아니면 가로 다리.</summary>
        public bool Vertical;
        // 섬 위 물건이 놓이는 칸
        public GridPoint Box, Moss, Reed;

        public int BridgeW { get { return Vertical ? IsletRules.BridgeWide : IsletRules.BridgeLong; } }
        public int BridgeH { get { return Vertical ? IsletRules.BridgeLong : IsletRules.BridgeWide; } }

        public bool OnBridge(int x, int y)
        {
            return x >= Bridge.X && y >= Bridge.Y && x < Bridge.X + BridgeW && y < Bridge.Y + BridgeH;
        }

        public bool OnLand(int x, int y)
        {
            int dx = x - At.X, dy = y - At.Y;
            if (dx < 0 || dy < 0 || dx >= IsletRules.Width || dy >= IsletRules.Height) return false;
            bool sideX = dx == 0 || dx == IsletRules.Width - 1, sideY = dy == 0 || dy == IsletRules.Height - 1;
            return !(sideX && sideY); // 귀퉁이는 둥글게 깎인 물
        }

        /// <summary>다리를 놓기 전에 서는 뭍 칸 두 개(다리 폭만큼). 여기에는 다른 물건을 놓지 않는다.</summary>
        public GridPoint[] ShoreCells()
        {
            return Vertical
                ? new[] { new GridPoint(Bridge.X, Bridge.Y - 1), new GridPoint(Bridge.X + 1, Bridge.Y - 1) }
                : new[] { new GridPoint(Bridge.X - 1, Bridge.Y), new GridPoint(Bridge.X - 1, Bridge.Y + 1) };
        }

        /// <summary>물가에서 다리를 놓는 자리(다리 폭의 가운데).</summary>
        public float ShoreX { get { return Vertical ? Bridge.X + 1f : Bridge.X - 0.4f; } }
        public float ShoreY { get { return Vertical ? Bridge.Y - 0.4f : Bridge.Y + 1f; } }
    }

    public static class IsletRules
    {
        public const int Width = 6, Height = 4, BridgeLong = 3, BridgeWide = 2;
        /// <summary>물가 말뚝에서 이만큼 가까우면 다리를 놓을 수 있다(칸).</summary>
        public const float ShoreRange = 1.5f;
        /// <summary>섬의 이끼·갈대 한 자리에서 줍는 양. 예전에 진흙에서 바로 주던 것과 같다.</summary>
        public const int NodeAmount = 2;
        /// <summary>떠내려온 상자 속 멜: 가장 적은 값과 더 붙는 폭.</summary>
        public const int BoxMin = 5, BoxSpread = 5;
        /// <summary>섬 재료 자리 번호: 구역 재료 자리(0·1) 다음 두 칸.</summary>
        public const int MossNode = 2, ReedNode = 3;
        /// <summary>상자 기록 번호: 옛 노래 자리(80~82) 뒤 90 + 구역.</summary>
        public const int BoxIndexBase = 90;

        // 다리는 덤불 그림에서 두 칸 넘게 비킨 물가에 둔다: 덤불이 물가를 가리면 말뚝이 안 보이고 E가 덤불 살피기로 바뀐다.
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // 바뀌지 않는 표라 빠른 Play에서 남아도 된다
        private static readonly Islet[] Swamp =
        {
            new Islet { Zone = 0, At = new GridPoint(11, 23), Bridge = new GridPoint(14, 20), Vertical = true, Box = new GridPoint(15, 25), Moss = new GridPoint(12, 25), Reed = new GridPoint(12, 23) },
            new Islet { Zone = 1, At = new GridPoint(47, 6), Bridge = new GridPoint(44, 7), Vertical = false, Box = new GridPoint(51, 8), Moss = new GridPoint(49, 6), Reed = new GridPoint(48, 9) },
            new Islet { Zone = 2, At = new GridPoint(24, 16), Bridge = new GridPoint(26, 13), Vertical = true, Box = new GridPoint(28, 18), Moss = new GridPoint(25, 18), Reed = new GridPoint(25, 16) },
        };

        /// <summary>이 구역의 섬. 없으면 null.</summary>
        public static Islet For(HabitatSpec h)
        {
            return OutingRules.Enabled && h != null && h.Map != null ? For(h.Id, h.Zone) : null;
        }

        public static Islet For(HabitatId h, int zone)
        {
            return OutingRules.Enabled && h == HabitatId.Swamp && zone >= 0 && zone < Swamp.Length ? Swamp[zone] : null;
        }

        // 막힌 자리는 구역마다 세 칸 가운데 두 칸만 쓴다. 남는 셋째 칸에 다리를 놓았는지 적는다.
        private static int LaidIndex(int zone) { return GateRules.SpotIndexBase + zone * ZoneRules.GateStride + ZoneRules.GatesPerZone; }

        public static bool Laid(SaveData save, int zone) { return VillageRules.IsSpotGathered(save, HabitatId.Swamp, LaidIndex(zone)); }
        public static void MarkLaid(SaveData save, int zone) { VillageRules.MarkSpot(save, HabitatId.Swamp, LaidIndex(zone)); }

        /// <summary>챙긴 판자로 다리를 놓는다. 이미 놓였거나 판자가 없으면 false이고 아무것도 줄지 않는다.</summary>
        public static bool Lay(SaveData save, int zone)
        {
            if (For(HabitatId.Swamp, zone) == null || Laid(save, zone) || !OutingRules.Use(save, OutingItem.Bridge)) return false;
            MarkLaid(save, zone);
            return true;
        }

        /// <summary>다리와 섬을 걸을 수 있게 연다.</summary>
        public static void OpenWay(HabitatLayout layout, Islet islet)
        {
            for (int x = 0; x < HabitatCatalog.Width; x++)
                for (int y = 0; y < HabitatCatalog.Height; y++)
                    if (islet.OnBridge(x, y) || islet.OnLand(x, y)) layout.OpenCell(x, y);
        }

        public static bool BoxOpened(SaveData save, int zone) { return VillageRules.IsSpotGathered(save, HabitatId.Swamp, BoxIndexBase + zone); }

        /// <summary>떠내려온 상자를 연다. 들어 있던 멜(이미 열었으면 0).</summary>
        public static int OpenBox(SaveData save, int zone, IRandom random)
        {
            if (!VillageRules.MarkSpot(save, HabitatId.Swamp, BoxIndexBase + zone)) return 0;
            int coins = BoxMin + (int)(random.NextDouble() * BoxSpread);
            save.Coins += coins;
            return coins;
        }
    }
}
