// 역할: 서식지에서 나들이 채비가 쓰이는 순간. 막힌 자리에 도구를 놓고, 놀란 라비를 도시락으로 붙잡고, 간식 선물을 받는다.
// 붙이는 곳: HabitatController의 한 부분(partial). 규칙과 드는 부품은 OutingRules, 고르는 창은 지도의 OutingDesk.
// 왜: 부품은 여기서 정말 쓴 순간에만 줄어든다. 챙기고 못 써도 잃는 것이 없어 고르기를 망설이지 않는다.
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using UnityEngine;

namespace BrambleSong
{
    public sealed partial class HabitatController
    {
        private const float LunchRustle = 6f;                 // 돌아와 숨은 덤불이 흔들리는 시간(초)
        private const float EchoGap = 1.5f;                  // 울림돌을 바위 옆에 놓는 거리(칸)

        // ---------- 막힌 자리에 도구 쓰기 ----------

        /// <summary>동료 없이 지금 쓸 수 있는 도구가 있으면 그 안내 글("판자 다리 놓기"). 없으면 null.</summary>
        private string ToolPrompt(GateKind kind)
        {
            if (!OutingRules.CanOpen(save, kind)) return null;
            return Hud.Text(OutingRules.UseKey(OutingRules.ToolFor(kind).Value), "도구 쓰기");
        }

        /// <summary>챙긴 도구로 막힌 자리를 연다. 쓸 도구가 없으면 false(부르는 쪽이 못 여는 까닭을 알린다).</summary>
        private bool OpenWithTool(HabitatGates.Gate gate)
        {
            if (!OutingRules.CanOpen(save, gate.Spot.Kind)) return false;
            var tool = OutingRules.ToolFor(gate.Spot.Kind).Value;
            if (!OutingRules.Use(save, tool)) return false;
            var lines = Gates.OpenBy(gate, this, save, random, Hud.Text(OutingRules.UsedKey(tool), "챙겨 온 도구로 열었어요!"));
            lines.Add(OutingText.Spent(tool));
            PlaceTool(tool, gate);
            Player.PickUp(gate.Pos, false);
            HabitatFx.Poof(transform, gate.Pos + new Vector2(0, 0.4f));
            HabitatGates.PlayOpenSound();
            NotifyAt(string.Join("\n", lines), GatePoint(gate), NoticeTone.Reward);
            PlayJournal.Write("채비", tool + " 씀 " + gate.Spot.Kind);
            root.StoreSave();
            return true;
        }

        /// <summary>쓴 도구를 그 자리에 놓아 보인다. 글로만 "다리를 놓았어요"라고 하지 않는다(작업 규칙 10번).</summary>
        private void PlaceTool(OutingItem tool, HabitatGates.Gate gate)
        {
            string key = OutingAtlasTable.Prefix + tool.ToString().ToLowerInvariant();
            var at = gate.Pos;
            if (tool == OutingItem.EchoStone)
            {
                // 목동이 선 쪽에 놓되, 물이나 나무 위면 반대쪽에 놓는다
                float side = Player.transform.position.x < gate.Pos.x ? -EchoGap : EchoGap;
                if (layout != null && layout.IsBlocked(Mathf.FloorToInt(at.x + side), Mathf.FloorToInt(at.y))) side = -side;
                at.x += side;
            }
            else if (tool == OutingItem.Ladder) at.y -= 0.02f; // 나무 밑동보다 아래여야 줄기 앞에 그려진다(위로 올리면 줄기 뒤로 숨는다)
            var sr = HabitatWorld.Place(transform, key, at);
            if (tool == OutingItem.Bridge) sr.sortingOrder = gate.Renderer.sortingOrder + 1;        // 진흙 위, 사람 발밑
            else if (tool == OutingItem.Ladder) { sr.sortingOrder = gate.Renderer.sortingOrder; sr.spriteSortPoint = SpriteSortPoint.Pivot; } // 나무 바로 앞, 앞에 선 사람보다는 뒤
        }

        /// <summary>
        /// 못 여는 막힌 자리에서 채비로 풀 길이 있으면 한 줄 더 알린다: 부품이 모자라거나, 아직 안 챙겼거나.
        /// 채비를 잊은 채 와도 여기서 다시 떠올리게 한다. 아직 만들 수 없는 도구는 말하지 않는다.
        /// </summary>
        private string ToolHint(GateKind kind)
        {
            var tool = OutingRules.ToolFor(kind);
            if (!tool.HasValue || !OutingRules.Available(save)) return "";
            string name = Hud.Text(OutingRules.NameKey(tool.Value), "");
            if (OutingRules.Packed(save, tool.Value))
                return "\n" + Hud.Format("outing.hint.short", "챙긴 {0}을(를) 쓰려면 {1}이(가) 더 필요해요.", name, OutingText.PartName(OutingRules.CostOf(tool.Value).Kind));
            return OutingRules.Unlocked(save, tool.Value) ? "\n" + Hud.Format("outing.hint.pack", "지도에서 {0}을(를) 챙겨 오면 혼자서도 돼요.", name) : "";
        }

        /// <summary>지역 사이를 막은 길은 도구로 못 연다. 챙겨 온 사람에게만 까닭을 알린다(도구가 고장 난 것처럼 보이지 않게).</summary>
        private string ExitToolNote(GateKind kind)
        {
            var tool = OutingRules.ToolFor(kind);
            return tool.HasValue && OutingRules.Packed(save, tool.Value)
                ? "\n" + Hud.Text("outing.hint.exit", "길을 막은 것은 너무 커서 챙긴 도구로는 안 돼요.") : "";
        }

        // ---------- 도시락: 달아나려던 라비가 돌아온다 ----------

        /// <summary>놀란 라비를 도시락 냄새로 붙잡는다. 라비마다 한 번. 돌아왔으면 true(달아난 것으로 적지 않는다).</summary>
        private bool LunchBack(BushSpot b)
        {
            if (b == null || b.TargetId == null || b.IsBossDen || b.LunchUsed || !OutingRules.Use(save, OutingItem.Lunch)) return false;
            b.LunchUsed = true;
            b.CallStartles = 0;
            b.RustleUntil = Elapsed + LunchRustle;
            ExploreAlert = 0;
            footstepWarned = false;
            AudioService.PlaySfx(SoundKeys.Gather);
            Reward(Hud.Format("outing.lunch.back", "도시락 냄새에 {0} 돌아왔어요!\n흔들리는 곳에서 다시 불러 봐요.", HintText.J(HintText.MonsterName(b.TargetId), "이", "가"))
                + "\n" + OutingText.Spent(OutingItem.Lunch));
            PlayJournal.Write("채비", "도시락 씀 " + b.TargetId);
            root.StoreSave();
            return true;
        }

        // ---------- 간식: 아는 라비가 선물을 준다 ----------

        /// <summary>이미 친구인 종을 또 길들였으면 간식을 나눠 먹고 선물을 받는다. 결과 창과 나들이 결과에 적는다.</summary>
        private void ShareSnack(TamingResult res)
        {
            RanchProduce gift;
            if (res.IsNew || res.Fierce || !OutingRules.ShareSnack(save, res.Spec, out gift)) return;
            res.HasGift = true;
            res.Gift = gift;
            summary.Materials[(int)gift.Main] += gift.MainAmount;
            if (gift.ExtraAmount > 0) summary.Materials[(int)gift.Extra] += gift.ExtraAmount;
            Say(OutingText.Spent(OutingItem.Snack)); // 저절로 쓴 것도 줄어든 양을 알린다
            PlayJournal.Write("채비", "간식 나눔 " + res.Spec.Id);
        }
    }

    /// <summary>나들이 채비 글. 서식지 알림과 지도 창이 같은 말을 쓴다.</summary>
    public static class OutingText
    {
        public static string PartName(RanchPart p) { return Hud.Text(RanchWorkRules.PartNameKey(p), p.ToString()); }

        /// <summary>방금 쓴 부품("갈대 줄 -3").</summary>
        public static string Spent(OutingItem i)
        {
            var c = OutingRules.CostOf(i);
            return Hud.Format("outing.spent", "{0} -{1}", PartName(c.Kind), c.Amount);
        }

        /// <summary>
        /// 무엇이 모자라고 어떻게 하면 생기는지. "부품이 모자라요"만으로는 작업대를 지어야 하는지, 기다리면 되는지 모른다.
        /// 마중 자리 창도 같은 글을 쓴다.
        /// </summary>
        public static string Missing(SaveData save, RanchPart part)
        {
            var station = RanchWorkRules.RecipeOfPart(part);
            string name = PartName(part);
            if (RanchWorkRules.StationOf(save, station.Kind) != null)
                return Hud.Format("welcome.pick.parts", "{0}이(가) 모자라요. 목장에서 라비가 일하면 모여요. 맡긴 라비가 있는지 봐요.", name);
            if (save.LevelOf(BuildingId.Ranch) < station.RanchLevel)
                return Hud.Format("welcome.pick.parts_ranch", "{0}이(가) 모자라요. 목장을 {1}레벨로 키우면 만들 수 있어요.", name, station.RanchLevel);
            return Hud.Format("welcome.pick.parts_build", "{0}이(가) 모자라요. 목장 '일 맡기기'에서 '{1}' 작업대를 지어요.", name, BrambleSong.Village.WorkSection.StationName(station.Kind));
        }
    }
}
