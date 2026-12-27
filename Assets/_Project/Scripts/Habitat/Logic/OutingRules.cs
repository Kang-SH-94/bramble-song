// 역할: 나들이 채비 규칙. 목장 작업대가 만든 것 가운데 두 가지를 골라 챙겨 두면, 서식지에서 필요한 순간에 부품을 쓰고 도움을 받는다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 지도 창(OutingDesk), 서식지(HabitatController), 가상 플레이(tools/PlaySim)가 함께 쓴다.
// 왜: 라비 먹이처럼 늘 남는 부품을 매일 쓰게 하고(사용자 12-27), 오늘 무엇을 챙길지 고르는 재미를 준다.
//     나갈 때마다 다시 챙기게 하면 귀찮고 잊기 쉽다. 한 번 고르면 그대로 남고, 부품은 정말 쓴 순간에만 줄어 헛되이 없어지지 않는다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>챙길 수 있는 것. 저장되므로 끝에만 더한다(작업 규칙 9번).</summary>
    public enum OutingItem
    {
        /// <summary>이미 친구인 종을 또 테이밍하면 먹이를 나눠 먹고 그 라비의 산물을 선물로 받는다(하루 몇 번).</summary>
        Snack = 0,
        /// <summary>놀라 달아나려던 라비가 냄새를 맡고 숨은 자리로 돌아온다(라비마다 한 번).</summary>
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
        /// <summary>간식을 나눠 먹는 하루 횟수. 끝없이 쓰면 초대에 쓸 먹이까지 바닥난다.</summary>
        public const int SnackPerDay = 2;
        /// <summary>간식은 저절로 쓰이므로 먹이를 이만큼은 남겨 둔다. 가상 플레이에서 다 쓰게 두니 마중 자리에 라비를 덜 초대했다.</summary>
        public const int FoodKept = 8;

        public static readonly OutingItem[] All = { OutingItem.Snack, OutingItem.Lunch, OutingItem.Bridge, OutingItem.Ladder, OutingItem.EchoStone };

        /// <summary>한 번 쓸 때 드는 부품.</summary>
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

        /// <summary>챙기거나 뺀다. 가득 찼거나 아직 만들 수 없으면 false이고 아무것도 안 바뀐다(앞에 고른 것을 말없이 빼지 않는다).</summary>
        public static bool Toggle(SaveData save, OutingItem i)
        {
            if (!Available(save)) return false;
            var list = List(save);
            if (list.Remove((int)i)) return true;
            if (list.Count >= MaxPacked || !Unlocked(save, i)) return false;
            list.Add((int)i);
            return true;
        }

        /// <summary>챙겼고 부품도 있어 지금 쓸 수 있는지.</summary>
        public static bool Ready(SaveData save, OutingItem i)
        {
            if (!Packed(save, i)) return false;
            var c = CostOf(i);
            return RanchWorkRules.PartCount(save, c.Kind) >= c.Amount;
        }

        /// <summary>쓴다: 부품을 줄인다. 못 쓰면 false.</summary>
        public static bool Use(SaveData save, OutingItem i)
        {
            if (!Ready(save, i)) return false;
            var c = CostOf(i);
            RanchWorkRules.AddPart(save, c.Kind, -c.Amount);
            return true;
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
        /// 이미 친구인 종을 또 테이밍했을 때 간식을 나눠 먹는다. 받은 산물을 창고에 넣고 gift에 담는다.
        /// 안 챙겼거나 먹이가 넉넉하지 않거나 오늘 몫을 다 썼으면 false.
        /// </summary>
        public static bool ShareSnack(SaveData save, MonsterSpec spec, out RanchProduce gift)
        {
            gift = default(RanchProduce);
            if (!Packed(save, OutingItem.Snack)) return false;
            if (save.OutingSnackDay != save.Day)
            {
                save.OutingSnackDay = save.Day;
                save.OutingSnacks = 0;
            }
            if (save.OutingSnacks >= SnackPerDay || RanchWorkRules.PartCount(save, RanchPart.LabiFood) < CostOf(OutingItem.Snack).Amount + FoodKept) return false;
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
