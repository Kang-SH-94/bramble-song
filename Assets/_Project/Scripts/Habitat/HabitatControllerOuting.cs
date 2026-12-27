// 역할: 서식지에서 나들이 채비가 쓰이는 순간. 막힌 자리에 도구를 놓고, 라비가 달아난 자리에 도시락을 놓고, 결과 창에서 간식을 나눠 준다. 모두 플레이어가 직접 고른다.
// 붙이는 곳: HabitatController의 한 부분(partial). 규칙은 OutingRules, 고르는 창은 지도의 OutingDesk.
// 왜: 줄어드는 것은 지도에서 만들어 온 채비이지 부품이 아니다. 알림도 "라비 도시락 -1"처럼 쓴 물건 이름으로 띄운다(사용자 12-27).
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

        /// <summary>동료 없이 지금 쓸 수 있는 도구가 있으면 그 안내 글("줄사다리 걸기"). 없으면 null.</summary>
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
            if (tool == OutingItem.Ladder) { sr.sortingOrder = gate.Renderer.sortingOrder; sr.spriteSortPoint = SpriteSortPoint.Pivot; } // 나무 바로 앞, 앞에 선 사람보다는 뒤
        }

        /// <summary>
        /// 못 여는 막힌 자리에서 채비로 풀 길이 있으면 한 줄 더 알린다: 다 썼거나, 아직 안 챙겼거나.
        /// 채비를 잊은 채 와도 여기서 다시 떠올리게 한다. 아직 만들 수 없는 도구는 말하지 않는다.
        /// </summary>
        private string ToolHint(GateKind kind)
        {
            var tool = OutingRules.ToolFor(kind);
            return tool.HasValue ? ToolHint(tool.Value) : "";
        }

        private string ToolHint(OutingItem tool)
        {
            if (!OutingRules.Available(save)) return "";
            string name = Hud.Text(OutingRules.NameKey(tool), "");
            if (OutingRules.Packed(save, tool))
                return "\n" + Hud.Format("outing.hint.short", "챙긴 {0}을(를) 다 썼어요. 지도에서 더 만들어 와요.", name);
            return OutingRules.Unlocked(save, tool) ? "\n" + Hud.Format("outing.hint.pack", "지도에서 {0}을(를) 챙겨 오면 혼자서도 돼요.", name) : "";
        }

        /// <summary>지역 사이를 막은 길은 도구로 못 연다. 챙겨 온 사람에게만 까닭을 알린다(도구가 고장 난 것처럼 보이지 않게).</summary>
        private string ExitToolNote(GateKind kind)
        {
            var tool = OutingRules.ToolFor(kind);
            return tool.HasValue && OutingRules.Packed(save, tool.Value)
                ? "\n" + Hud.Text("outing.hint.exit", "길을 막은 것은 너무 커서 챙긴 도구로는 안 돼요.") : "";
        }

        // ---------- 도시락: 달아난 라비를 다시 부른다 ----------

        private const float LunchGrace = 1f; // 달아난 직후 다른 일로 누르던 키가 도시락을 써 버리지 않게(초)
        private float lunchFrom;

        /// <summary>
        /// 라비가 달아났다. 챙긴 도시락이 있으면 그 덤불을 "도시락을 놓을 수 있는 자리"로 남긴다. 저절로 쓰지 않는다(사용자 12-27).
        /// 이 구역에 있는 동안 언제든 놓을 수 있어 급하게 누르지 않아도 된다.
        /// </summary>
        private bool OfferLunch(BushSpot b)
        {
            if (b.TargetId == null || b.IsBossDen || b.LunchUsed || !OutingRules.Ready(save, OutingItem.Lunch)) return false;
            b.LunchWaiting = true;
            lunchFrom = Elapsed + LunchGrace;
            return true;
        }

        /// <summary>도시락을 기다리는 덤불인지. 그사이 도시락을 다른 자리에 다 썼으면 안내를 띄우지 않는다.</summary>
        public bool LunchOffered(BushSpot b) { return b.LunchWaiting && OutingRules.Ready(save, OutingItem.Lunch); }

        /// <summary>지금 E로 도시락을 놓을 덤불. 없으면 null.</summary>
        public BushSpot LunchHere(Vector2 p)
        {
            BushSpot best = null;
            float bd = BushReachRange;
            for (int i = 0; i < Bushes.Count; i++)
            {
                if (!LunchOffered(Bushes[i])) continue;
                float d = Vector2.Distance(p, Bushes[i].Pos);
                if (d < bd) { bd = d; best = Bushes[i]; }
            }
            return best;
        }

        /// <summary>도시락을 놓는다: 달아난 라비가 같은 덤불로 돌아온다. 달아날 때 적은 것(오늘 안 나옴, 흔적 길 끝, 마중 자리)도 되돌린다.</summary>
        private void PlaceLunch(BushSpot b)
        {
            if (Elapsed < lunchFrom || !OutingRules.Use(save, OutingItem.Lunch)) return;
            b.LunchWaiting = false;
            b.LunchUsed = true;
            b.Done = false;
            b.CallStartles = 0;
            b.RustleUntil = Elapsed + LunchRustle;
            if (b.IsTrailDen) save.DayTrailsDone.Remove((int)Habitat.Id);
            else root.Day.FledToday.Remove(EncounterRules.FledKey(Habitat.Id, b.TargetId));
            GuestReturned(b);
            ExploreAlert = 0;
            footstepWarned = false;
            Player.PickUp(b.Pos, false);
            // 덤불 앞쪽, 목동이 선 옆에 놓는다. 몸 밑에 깔리지 않게.
            HabitatWorld.Place(transform, OutingAtlasTable.Prefix + "lunch", b.Pos + new Vector2(Player.transform.position.x < b.Pos.x ? 0.75f : -0.75f, -0.35f));
            AudioService.PlaySfx(SoundKeys.Gather);
            Reward(Hud.Format("outing.lunch.back", "도시락 냄새에 {0} 돌아왔어요!\n흔들리는 곳에서 다시 불러 봐요.", HintText.J(WelcomeText.Name(save, b.TargetId), "이", "가")));
            Say(OutingText.Spent(OutingItem.Lunch));
            PlayJournal.Write("채비", "도시락 씀 " + b.TargetId);
            root.StoreSave();
        }

        // ---------- 간식: 아는 라비가 선물을 준다 ----------

        /// <summary>결과 창에서 고른 간식 나눠 주기. 선물을 결과 창과 나들이 결과에 적는다.</summary>
        private void ShareSnack(TamingResult res)
        {
            RanchProduce gift;
            if (!res.CanSnack || !OutingRules.ShareSnack(save, res.Spec, out gift)) return;
            res.CanSnack = false;
            res.HasGift = true;
            res.Gift = gift;
            summary.Materials[(int)gift.Main] += gift.MainAmount;
            if (gift.ExtraAmount > 0) summary.Materials[(int)gift.Extra] += gift.ExtraAmount;
            AudioService.PlaySfx(SoundKeys.Gather);
            TameResultWindow.Refresh();
            PlayJournal.Write("채비", "간식 나눔 " + res.Spec.Id);
            root.StoreSave();
        }
    }

    /// <summary>나들이 채비 글. 서식지 알림과 지도 창이 같은 말을 쓴다.</summary>
    public static class OutingText
    {
        public static string PartName(RanchPart p) { return Hud.Text(RanchWorkRules.PartNameKey(p), p.ToString()); }

        public static string ItemName(OutingItem i) { return Hud.Text(OutingRules.NameKey(i), i.ToString()); }

        /// <summary>방금 쓴 것과 남은 수("라비 도시락 -1 (1개 남음)"). 쓴 뒤에 부른다.</summary>
        public static string Spent(OutingItem i)
        {
            return Hud.Format("outing.spent", "{0} -{1} ({2}개 남음)", ItemName(i), 1, OutingRules.Count(GameRoot.Instance.Save, i));
        }

        /// <summary>쓰기 전에 보여 주는 가진 수("간식 2개").</summary>
        public static string Have(OutingItem i)
        {
            return Hud.Format("outing.have", "{0} {1}개", ItemName(i), OutingRules.Count(GameRoot.Instance.Save, i));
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
