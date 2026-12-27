// 역할: 서식지의 마중 자리. 초대한 라비를 덤불에 숨기고, 자리(돗자리와 차림)를 놓고, 들어섰을 때 와 있는지 알린다.
// 붙이는 곳: HabitatController의 한 부분(partial). 규칙은 WelcomeRules, 이름표와 가리키는 화살표는 HabitatScreen이 그린다.
// 왜: 초대해 놓고 잊거나 엉뚱한 시간에 올 수 있다. 자리 그림이 늘 남아 있고, 그 위에 언제 오는지가 적혀 있어야 헛걸음이 안 된다.
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using UnityEngine;

namespace BrambleSong
{
    public sealed partial class HabitatController
    {
        private const int MatOrder = -55;          // 땅 무늬 위, 단서(-60) 위, 걷는 것 아래
        private const float WelcomeRustle = 10f;   // 들어섰을 때 초대한 라비 덤불이 흔들리는 시간(초)

        /// <summary>이 지역에 차려 둔 마중 자리(없으면 null). 친구가 되면 비운다.</summary>
        public WelcomeSpot Welcome { get; private set; }
        public WelcomeState WelcomeNow { get; private set; }
        /// <summary>자리 위 이름표를 띄울 점(그림 위 끝). 그림을 못 놓은 곳이면 덤불 위.</summary>
        public Vector2 WelcomeTop { get; private set; }

        private SpriteRenderer welcomeMat, welcomeSet;
        private GridPoint? welcomeCell;

        /// <summary>방문 계획에 초대한 라비를 더한다. keep = 쉬고 깨어난 덤불처럼 비워 둘 칸.</summary>
        private void PlanWelcome(VisitContext ctx, GridPoint? keep)
        {
            Welcome = null;
            // 첫 라비를 만나기 전에는 배우던 덤불만 남긴다(목장이 없어 자리도 없지만 시험용 저장을 막는다).
            if (Habitat.Map == null || InStarGrove || FirstLabiRules.Applies(ctx, Habitat)) return;
            Welcome = WelcomeRules.At(save, Habitat.Id, Habitat.Zone);
            if (Welcome == null) return;
            WelcomeNow = WelcomeRules.StateOf(Welcome, ctx, Time);
            WelcomeRules.AddGuest(Plan, Habitat, Welcome, WelcomeNow == WelcomeState.Here, keep);
            PlayJournal.Write("마중자리", Welcome.SpeciesId + " " + WelcomeNow);
        }

        /// <summary>자리 그림을 놓는다. 땅과 막힌 길이 다 정해진 뒤, 목동이 서기 전에 부른다.</summary>
        private void BuildWelcome()
        {
            if (Welcome == null || !Plan.HasGuestSpot) return;
            var bush = GuestBush();
            welcomeCell = WelcomeRules.MatCell(Habitat, layout, Plan.GuestSpot);
            if (!welcomeCell.HasValue)
            {
                WelcomeTop = bush != null ? TopOf(bush.Renderer, bush.Pos, 1.4f) : new Vector2(Plan.GuestSpot.X + 0.5f, Plan.GuestSpot.Y + 1.6f);
                return;
            }
            var c = welcomeCell.Value;
            var at = new Vector2(c.X + 0.5f, c.Y - 0.3f);
            welcomeMat = HabitatWorld.Place(transform, WelcomeAtlasTable.Mat, at);
            welcomeMat.sortingOrder = MatOrder;
            welcomeSet = HabitatWorld.Place(transform, WelcomeAtlasTable.Set, at + new Vector2(0f, WelcomeAtlasTable.SetFoot / (float)Units.ArtPixelsPerUnit));
            welcomeSet.spriteSortPoint = SpriteSortPoint.Pivot;
            WelcomeTop = TopOf(welcomeSet, at, 1.6f);
            // 그루터기는 막혀야 하지만, 둘레가 모두 트인 곳에서만 막는다: 좁은 길을 막으면 안 된다(작업 규칙 10번).
            if (WelcomeRules.CanBlock(layout, c)) layout.BlockCell(c.X, c.Y);
        }

        /// <summary>흔적 길과 사건이 자리 그림을 비키게 할 칸.</summary>
        private void AvoidWelcome(List<GridPoint> cells)
        {
            if (welcomeCell.HasValue) cells.Add(welcomeCell.Value);
        }

        /// <summary>초대한 라비가 숨는 덤불(지금 와 있지 않아도 그 덤불).</summary>
        private BushSpot GuestBush()
        {
            if (Welcome == null || !Plan.HasGuestSpot) return null;
            foreach (var b in Bushes) if (b.Cell.X == Plan.GuestSpot.X && b.Cell.Y == Plan.GuestSpot.Y) return b;
            return null;
        }

        /// <summary>지금 와서 기다리는 초대한 라비의 덤불. 놀라 달아났거나 친구가 됐으면 null.</summary>
        public BushSpot WaitingGuest()
        {
            if (Welcome == null || Plan.GuestId == null) return null;
            var b = GuestBush();
            return b != null && b.IsGuest && !b.Done ? b : null;
        }

        /// <summary>들어섰을 때 한 번: 와 있는지, 아니면 언제 오는지.</summary>
        private void TellWelcome()
        {
            if (Welcome == null) return;
            string name = WelcomeText.Name(save, Welcome.SpeciesId);
            if (WelcomeNow != WelcomeState.Here)
            {
                TrailNote(WelcomeText.State(save, Welcome, WelcomeNow));
                return;
            }
            var b = GuestBush();
            if (b != null) b.RustleUntil = WelcomeRustle;
            // 가까운 덤불에는 화살표가 안 뜬다(HabitatScreen.DrawMeetMarker). 없는 화살표를 따라가라고 하지 않게 글을 나눈다.
            string who = HintText.J(name, "이", "가");
            bool near = b != null && Vector2.Distance(Player.transform.position, b.Pos) < RustleRange;
            Reward(near ? Hud.Format("welcome.here_near", "초대한 {0} 와 있어요!\n흔들리는 곳에 다가가 불러 보세요.", who)
                : Hud.Format("welcome.here", "초대한 {0} 와 있어요!\n화살표를 따라가 불러 보세요.", who));
            AudioService.PlaySfx(SoundKeys.UiTutorialStep);
        }

        /// <summary>놀라 달아난 순간부터 이름표가 "내일 다시 와요"로 바뀐다. 자리는 그대로 남는다.</summary>
        private bool GuestStartled(BushSpot b)
        {
            if (Welcome == null || !b.IsGuest) return false;
            WelcomeNow = WelcomeState.Startled;
            PlayJournal.Write("마중자리", Welcome.SpeciesId + " 놀라 달아남");
            return true;
        }

        /// <summary>놀라 달아난 초대 손님이 도시락 냄새에 돌아왔다.</summary>
        private void GuestReturned(BushSpot b)
        {
            if (Welcome != null && b.IsGuest) WelcomeNow = WelcomeState.Here;
        }

        /// <summary>루미일 확률: 솜실과 조율 결정을 더 놓은 자리의 라비면 높다.</summary>
        private double VariantChance()
        {
            return ActiveBush != null && ActiveBush.IsGuest && Welcome != null && Welcome.Lumi ? WelcomeRules.LumiChance : RanchRules.WildVariantChance;
        }

        /// <summary>
        /// 테이밍이 끝났다. 초대한 라비가 친구가 됐으면 자리를 거둔다. 같은 종을 다른 덤불에서 먼저 만났으면 자리는 그대로 둔다
        /// (부품을 쓰고 기다린 것이 말없이 사라지지 않게).
        /// </summary>
        /// <param name="ranchFull">목장이 가득 차 데려오지 못했다. 자리를 남겨 두고, 결과 창에서 바꿔 데려오면 그때 거둔다.</param>
        private void FinishWelcome(bool ranchFull)
        {
            if (Welcome == null || ActiveBush == null || !ActiveBush.IsGuest) return;
            if (ranchFull)
            {
                guestWaitsForRoom = true;
                WelcomeNow = WelcomeState.NoRoom; // 이름표가 "와 있어요"로 남지 않게
                return;
            }
            TakeWelcomeDown();
        }

        private bool guestWaitsForRoom;

        /// <summary>가득 찬 목장에서 다른 라비를 보내고 초대한 라비를 데려왔다.</summary>
        private void WelcomeSwapped()
        {
            if (guestWaitsForRoom && Welcome != null) TakeWelcomeDown();
        }

        private void TakeWelcomeDown()
        {
            guestWaitsForRoom = false;
            WelcomeRules.Befriended(save, Welcome);
            PlayJournal.Write("마중자리", Welcome.SpeciesId + " 친구가 됨");
            Welcome = null;
            if (welcomeMat != null) welcomeMat.enabled = false;
            if (welcomeSet != null) welcomeSet.enabled = false;
        }
    }

    /// <summary>마중 자리 상태 글. 서식지 이름표와 지도, 초대 창이 같은 말을 쓴다.</summary>
    public static class WelcomeText
    {
        /// <summary>글에 넣을 이름. 흔적만 읽고 아직 못 만난 라비는 이름 대신 "라비"라고만 한다("초대한 라비가 와 있어요!").</summary>
        public static string Name(SaveData save, string speciesId)
        {
            return WelcomeRules.IsKnown(save, speciesId) ? HintText.MonsterName(speciesId) : Hud.Text("welcome.unmet", "라비");
        }

        /// <summary>와 있지 않은 까닭과 언제 오는지.</summary>
        public static string State(SaveData save, WelcomeSpot w, WelcomeState state)
        {
            var spec = MonsterCatalog.Get(w.SpeciesId);
            string name = HintText.J(Name(save, w.SpeciesId), "이", "가");
            switch (state)
            {
                case WelcomeState.Here: return Hud.Format("welcome.state.here", "{0} 와 있어요!", name);
                case WelcomeState.Startled: return Hud.Format("welcome.state.startled", "{0} 놀라 달아났어요.\n내일 다시 와요.", name);
                case WelcomeState.NoRoom: return Hud.Format("welcome.state.room", "목장이 가득 찼어요.\n자리를 비우면 {0} 또 와요.", name);
                case WelcomeState.NeedsCompanion: return Hud.Format("welcome.state.companion", "{0} 망설이고 있어요.\n{1} 함께 오면 나와요.", name, HintText.J(HintText.MonsterName(spec.RequiredCompanionId), "이", "가"));
                case WelcomeState.NeedsRanchArea: return Hud.Format("welcome.state.area", "{0} 망설이고 있어요.\n목장에 {1} 쉼터가 있으면 나와요.", name, HintText.AreaName(spec.RequiredArea));
                default: return Hud.Format("welcome.state.time", "초대한 {0} {1}에 와요.", name, HintText.Times(spec.Times));
            }
        }
    }
}
