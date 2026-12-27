// 역할: 나들이 채비 규칙. 목장 부품으로 도시락·다리 같은 것을 만들어 두 가지까지 챙기고, 서식지에서 플레이어가 직접 하나씩 쓴다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 지도 창(OutingDesk), 서식지(HabitatController), 가상 플레이(tools/PlaySim)가 함께 쓴다.
// 왜: 라비 먹이처럼 늘 남는 부품을 매일 쓰게 하고(사용자 12-27), 오늘 무엇을 챙길지 고르는 재미를 준다.
//     부품은 만들 때 줄고, 쓸 때는 만든 것이 줄어든다: 먹이 4개로 도시락을 챙겼으면 줄어드는 것도 도시락이어야 한다(사용자 12-27).
//     안 쓴 것은 다음 나들이에도 남고 빼면 부품이 모두 돌아와, 만들고 못 써도 잃는 것이 없다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>챙길 수 있는 것. 저장되므로 끝에만 더한다(작업 규칙 9번).</summary>
    public enum OutingItem
    {
        /// <summary>이미 친구인 종을 또 테이밍했을 때 결과 창에서 먹이를 나눠 주면 그 라비의 산물을 선물로 받는다(하루 몇 번).</summary>
        Snack = 0,
        /// <summary>라비가 달아난 자리에 놓으면 냄새를 맡고 돌아온다(라비마다 한 번).</summary>
        Lunch = 1,
        /// <summary>늪 물가에서 작은 섬까지 걸어서 건너는 다리를 놓는다(IsletRules).</summary>
        Bridge = 2,
        /// <summary>높은 둥지에 동료 없이 오른다.</summary>
        Ladder = 3,
        /// <summary>무거운 바위를 동료 없이 울려 굴린다.</summary>
        EchoStone = 4,
    }

    public static class OutingRules
    {
        /// <summary>기능 스위치. 끄면 지도 칸과 효과가 사라지고, 고른 것은 저장에만 남는다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>함께 챙길 수 있는 가짓수. 모두 챙기면 고를 까닭이 없다.</summary>
        public const int MaxPacked = 2;
        /// <summary>한 가지를 미리 만들어 둘 수 있는 수. 며칠 쓸 만큼은 되어 나갈 때마다 만들지 않아도 된다.</summary>
        public const int MaxMade = 5;
        /// <summary>간식을 나눠 먹는 하루 횟수. 끝없이 쓰면 초대에 쓸 먹이까지 바닥난다.</summary>
        public const int SnackPerDay = 2;
        public static readonly OutingItem[] All = { OutingItem.Snack, OutingItem.Lunch, OutingItem.Bridge, OutingItem.Ladder, OutingItem.EchoStone };

        /// <summary>하나 만들 때 드는 부품.</summary>
        public static PartCost CostOf(OutingItem i)
        {
            switch (i)
            {
                case OutingItem.Snack: return new PartCost(RanchPart.LabiFood, 3);
                case OutingItem.Lunch: return new PartCost(RanchPart.LabiFood, 4);
                case OutingItem.Bridge: return new PartCost(RanchPart.Plank, 1);
                case OutingItem.Ladder: return new PartCost(RanchPart.ReedCord, 3);
                default: return new PartCost(RanchPart.ResoStone, 1);
            }
        }

        /// <summary>부품을 만드는 목장이 있어야 보인다.</summary>
        public static bool Available(SaveData save) { return Enabled && save != null && save.LevelOf(BuildingId.Ranch) > 0; }

        public static List<int> List(SaveData save)
        {
            if (save.OutingItems == null) save.OutingItems = new List<int>();
            return save.OutingItems;
        }

        public static bool Packed(SaveData save, OutingItem i) { return Available(save) && List(save).Contains((int)i); }

        /// <summary>이 도구를 만드는 부품의 작업대를 지었거나 부품이 남아 있는지. 아니면 아직 챙길 수 없다.</summary>
        public static bool Unlocked(SaveData save, OutingItem i)
        {
            if (NeedsSwamp(save, i)) return false;
            var part = CostOf(i).Kind;
            return RanchWorkRules.PartCount(save, part) > 0 || RanchWorkRules.StationOf(save, RanchWorkRules.RecipeOfPart(part).Kind) != null;
        }

        /// <summary>판자 다리는 늪에서만 쓴다. 늪이 열리기 전에 챙기면 칸만 차지하고 쓸 곳이 없다.</summary>
        public static bool NeedsSwamp(SaveData save, OutingItem i) { return i == OutingItem.Bridge && !HabitatUnlockRules.IsOpen(save, HabitatId.Swamp); }

        /// <summary>만들어 둔 수.</summary>
        public static int Count(SaveData save, OutingItem i)
        {
            var stock = save.OutingStock;
            return stock != null && (int)i < stock.Count ? stock[(int)i] : 0;
        }

        private static void AddCount(SaveData save, OutingItem i, int amount)
        {
            if (save.OutingStock == null) save.OutingStock = new List<int>();
            while (save.OutingStock.Count <= (int)i) save.OutingStock.Add(0);
            save.OutingStock[(int)i] = Math.Max(0, save.OutingStock[(int)i] + amount);
        }

        public static bool EnoughParts(SaveData save, OutingItem i)
        {
            var c = CostOf(i);
            return RanchWorkRules.PartCount(save, c.Kind) >= c.Amount;
        }

        /// <summary>이 가지를 놓을 자리가 있는지: 이미 챙겼거나, 빈자리가 있거나, 다 쓴 것이 차지한 자리를 대신할 수 있다.</summary>
        public static bool HasRoom(SaveData save, OutingItem i)
        {
            var list = List(save);
            return list.Contains((int)i) || list.Count < MaxPacked || EmptySlot(save) >= 0;
        }

        /// <summary>다 쓰고 이름만 남은 첫 자리. 없으면 -1.</summary>
        private static int EmptySlot(SaveData save)
        {
            var list = List(save);
            for (int k = 0; k < list.Count; k++) if (Count(save, (OutingItem)list[k]) == 0) return k;
            return -1;
        }

        public static bool CanMake(SaveData save, OutingItem i)
        {
            return Available(save) && Unlocked(save, i) && EnoughParts(save, i) && Count(save, i) < MaxMade && HasRoom(save, i);
        }

        /// <summary>부품으로 하나 만들어 챙긴다. 못 만들면 false이고 아무것도 안 바뀐다(남아 있는 다른 채비를 말없이 빼지 않는다).</summary>
        public static bool Make(SaveData save, OutingItem i)
        {
            if (!CanMake(save, i)) return false;
            var list = List(save);
            if (!list.Contains((int)i))
            {
                if (list.Count >= MaxPacked) list.RemoveAt(EmptySlot(save));
                list.Add((int)i);
            }
            var c = CostOf(i);
            RanchWorkRules.AddPart(save, c.Kind, -c.Amount);
            AddCount(save, i, 1);
            return true;
        }

        /// <summary>하나 빼고 부품을 모두 돌려받는다. 마지막 하나를 빼거나 다 쓴 것을 빼면 자리가 빈다.</summary>
        public static bool TakeOut(SaveData save, OutingItem i)
        {
            if (!Packed(save, i)) return false;
            if (Count(save, i) > 0)
            {
                var c = CostOf(i);
                RanchWorkRules.AddPart(save, c.Kind, c.Amount);
                AddCount(save, i, -1);
            }
            if (Count(save, i) == 0) List(save).Remove((int)i);
            return true;
        }

        /// <summary>만들어 둔 것이 있어 지금 쓸 수 있는지.</summary>
        public static bool Ready(SaveData save, OutingItem i) { return Packed(save, i) && Count(save, i) > 0; }

        /// <summary>챙겼는데 다 썼는지. 지도에서 알려 모르고 나가지 않게 한다.</summary>
        public static bool RanOut(SaveData save, OutingItem i) { return Packed(save, i) && Count(save, i) == 0; }

        /// <summary>하나 쓴다. 못 쓰면 false. 다 써도 자리에는 이름이 남아 "다 썼다"고 알릴 수 있다.</summary>
        public static bool Use(SaveData save, OutingItem i)
        {
            if (!Ready(save, i)) return false;
            AddCount(save, i, -1);
            return true;
        }

        /// <summary>
        /// 이것을 하나 더 만들면 내일 아침 일하는 라비가 먹을 먹이가 모자라는지. 막지는 않고 알리기만 한다.
        /// 채비에 먹이를 다 쓴 것을 모르고 자면 다음 날 목장이 쉰다.
        /// </summary>
        public static bool LeavesWorkersHungry(SaveData save, OutingItem i)
        {
            var c = CostOf(i);
            if (c.Kind != RanchPart.LabiFood || save.RanchStations == null) return false;
            int mouths = 0;
            foreach (var st in save.RanchStations) if (st.WorkerId != 0 && st.Kind != (int)StationKind.Garden) mouths++;
            return RanchWorkRules.PartCount(save, c.Kind) - c.Amount < mouths;
        }

        /// <summary>동료 대신 그 막힌 자리를 여는 도구. 없으면 null. 구역 사이를 막은 길에는 쓰지 못한다(그 길은 특정 라비가 연다, 사용자 12-21).</summary>
        public static OutingItem? ToolFor(GateKind k)
        {
            switch (k)
            {
                case GateKind.HighNest: return OutingItem.Ladder;
                case GateKind.Boulder: return OutingItem.EchoStone;
                default: return null;
            }
        }

        public static bool CanOpen(SaveData save, GateKind k)
        {
            var tool = ToolFor(k);
            return tool.HasValue && Ready(save, tool.Value);
        }

        /// <summary>
        /// 지금 간식을 나눠 줄 수 있는지(이미 친구인 종을 또 테이밍한 결과 창에서). 쓰는 것은 플레이어가 고른다:
        /// 처음에는 저절로 썼는데 "자동으로 써지는 건 안 돼"라는 지적을 받았다(사용자 12-27).
        /// </summary>
        public static bool CanShareSnack(SaveData save)
        {
            return Ready(save, OutingItem.Snack) && (save.OutingSnackDay != save.Day || save.OutingSnacks < SnackPerDay);
        }

        /// <summary>간식을 나눠 준다. 받은 산물을 창고에 넣고 gift에 담는다. 못 쓰면 false이고 아무것도 안 바뀐다.</summary>
        public static bool ShareSnack(SaveData save, MonsterSpec spec, out RanchProduce gift)
        {
            gift = default(RanchProduce);
            if (!CanShareSnack(save)) return false;
            if (save.OutingSnackDay != save.Day)
            {
                save.OutingSnackDay = save.Day;
                save.OutingSnacks = 0;
            }
            if (!Use(save, OutingItem.Snack)) return false;
            save.OutingSnacks++;
            gift = RanchProduceRules.BaseOf(spec);
            save.AddMaterial(gift.Main, gift.MainAmount);
            if (gift.ExtraAmount > 0) save.AddMaterial(gift.Extra, gift.ExtraAmount);
            return true;
        }

        /// <summary>창에 크게 놓는 그림(Resources의 .bytes, PictureCache가 읽는다).</summary>
        public static string PicturePath(OutingItem i) { return "OutingArt/" + i.ToString().ToLowerInvariant(); }
        public static string NameKey(OutingItem i) { return "outing." + i.ToString().ToLowerInvariant(); }
        public static string EffectKey(OutingItem i) { return NameKey(i) + ".effect"; }
        /// <summary>막힌 자리 앞 행동 안내("판자 다리 놓기")와 쓴 뒤 글.</summary>
        public static string UseKey(OutingItem i) { return NameKey(i) + ".use"; }
        public static string UsedKey(OutingItem i) { return NameKey(i) + ".used"; }
    }
}
