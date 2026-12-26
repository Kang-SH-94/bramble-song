// 역할: 부화장 창. 같은 종 수컷과 암컷으로 알을 얻고, 품은 알과 자라는 새끼를 보고, 부화장을 짓거나 올린다.
//   첫 화면은 나무 선반(NurseryShelfView, 화면 전체), 부화장 넓히기는 왼쪽 위 단추로 연다. Esc는 한 단계씩 돌아간다.
// 붙이는 곳: 없음 (일반 C# 클래스). VillageScreen이 부화장 문 앞(또는 빈 터)에서 E를 누르면 연다.
using BrambleSong.Audio;
using BrambleSong.Logic.Sound;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class NurseryPanel : VillagePanel
    {
        private readonly BuildingSection building;
        private int pickA = -1, pickB = -1;

        public NurseryPanel(VillageContext ctx) : base(ctx)
        {
            building = new BuildingSection(ctx, BuildingId.Nursery);
        }

        /// <summary>처음 열 때 한 번 뜨는 도움말(TutorialFlow). 아직 안 지었으면 짓기 안내(마을 첫 카드)가 대신 뜬다.</summary>
        public override TutorialSignal HelpSignal { get { return Ctx.Save.LevelOf(BuildingId.Nursery) > 0 ? TutorialSignal.NurseryOpened : TutorialSignal.None; } }

        public override string Title { get { return VillageText.BuildingName(BuildingId.Nursery); } }

        protected override string[] Tabs
        {
            get
            {
                if (SceneOn || Ctx.Save.LevelOf(BuildingId.Nursery) <= 0) return null; // 선반 화면에서는 탭 대신 단추로 연다
                return new[] { VillageText.Get("village.tab.breed", "짝짓기"), VillageText.Get("village.tab.building", "건물") };
            }
        }

        private bool ShowsBuilding { get { return Ctx.Save.LevelOf(BuildingId.Nursery) <= 0 || Tab == TabBuilding; } }

        protected override BuildingSection Expanding { get { return ShowsBuilding ? building : null; } }

        protected override BuildingId? HeaderBuilding { get { return BuildingId.Nursery; } }

        public override void Open()
        {
            base.Open();
            pickA = pickB = -1;
            stamp = int.MinValue;
            if (SceneOn) shelf.Open(Ctx.Save);
        }

        public override void OnClosed()
        {
            base.OnClosed();
            pairScene.Stop();
            PictureCache.ReleaseAll(); // 큰 그림(방, 알, 라비)을 메모리에서 내린다
        }

        // ---------- 나무 선반 화면 ----------

        /// <summary>선반 화면 스위치. 끄면 예전 탭 창(짝짓기·건물)으로 돌아간다.</summary>
        public static readonly bool SceneEnabled = true;
        private const int TabPairs = 0, TabBuilding = 1;
        private const float SubBackBright = 0.4f; // 넓히기 창 뒤의 같은 방은 더 어둡게
        /// <summary>짝짓기 뒤 짧은 장면 스위치. 움직이는 시안을 사용자가 보고 좋다고 하면 켠다.</summary>
        public static readonly bool PairSceneEnabled = false;
        private readonly PairSceneView pairScene = new PairSceneView();
        private readonly NurseryShelfView shelf = new NurseryShelfView();

        /// <summary>아직 안 지었으면 둥지도 없으니 예전 짓기 창을 쓴다.</summary>
        private bool SceneOn { get { return SceneEnabled && LabiGrowthRules.Enabled && Ctx.Save.LevelOf(BuildingId.Nursery) > 0; } }

        public override bool FullScreen { get { return SceneOn || ExpandOn; } }

        public override bool StepBack()
        {
            if (!SceneOn) return base.StepBack();
            if (pairScene.Playing) return true; // Esc는 꾹 눌러 건너뛰기로 쓴다
            if (Tab == TabPairs) return shelf.StepBack();
            SelectTab(TabPairs);
            return true;
        }

        public override void Draw(Rect area, out bool closeRequested)
        {
            if (!SceneOn || ExpandOn) { base.Draw(area, out closeRequested); return; } // 넓히기는 모든 건물 공통 화면
            closeRequested = false;
            // 일시정지 메뉴가 위에 떠 있으면 그 메뉴의 빈 곳을 눌러도 뒤의 부화장이 눌리지 않게 한다.
            var ui = BrambleSong.UI.UiRoot.Instance;
            if (pairScene.Playing) { pairScene.Draw(ui != null && ui.Top != null); return; }
            if (ui != null && ui.Top != null && (Event.current.isMouse || Event.current.type == EventType.ScrollWheel)) return;
            if (Tab != TabPairs)
            {
                NurseryShelfView.DrawBack(SubBackBright);
                bool back;
                base.Draw(area, out back);
                if (back) StepBack();
                return;
            }
            shelf.Warmth = Mathf.Clamp01(Ctx.Root.Day.NextSlot / (float)((int)TimeSlot.Night + 1));
            switch (shelf.Draw(Ctx.Save))
            {
                case NurseryAction.Breed: Breed(shelf.Father, shelf.Mother); break;
                case NurseryAction.Grow: SelectTab(TabBuilding); break;
                case NurseryAction.Leave: closeRequested = true; break;
            }
        }

        // 괴물 고르기 칸: 세 줄로 놓는 작은 카드(그림 + 이름 + 레벨).
        private const int Columns = 3;
        private const float PickH = 40, PairH = 52;

        private int stamp = int.MinValue;
        private string helpText, pairText, breedLabel, reason, eggsTitle;
        private BreedCheck check;
        private readonly System.Collections.Generic.List<string> names = new System.Collections.Generic.List<string>();
        private readonly System.Collections.Generic.List<string> levels = new System.Collections.Generic.List<string>();
        private readonly System.Collections.Generic.List<string> portraits = new System.Collections.Generic.List<string>();
        private readonly System.Collections.Generic.List<string> eggTexts = new System.Collections.Generic.List<string>();

        private void Rebuild()
        {
            var save = Ctx.Save;
            int now = (VillageGui.Stamp(save) * 31 + pickA) * 31 + pickB;
            if (now == stamp) return;
            stamp = now;
            helpText = VillageText.Get("village.nursery.help", "같은 종 수컷 ♂ 과 암컷 ♀ 을 고르면 알이 생기고, 다음 날 아침에 새끼가 나와요");
            var a = save.FindMonster(pickA);
            var b = save.FindMonster(pickB);
            check = VillageRules.CheckBreed(save, a, b);
            pairText = (a != null ? VillageText.LabiName(a) : "?") + " + " + (b != null ? VillageText.LabiName(b) : "?");
            breedLabel = VillageText.Format("village.nursery.breed", "짝짓기 {0}멜", RanchRules.BreedCost);
            reason = check != BreedCheck.Ok && (a != null || b != null) ? VillageText.BreedReason(check) : null;
            names.Clear(); levels.Clear(); portraits.Clear(); eggTexts.Clear();
            foreach (var m in save.Ranch)
            {
                names.Add(VillageText.LabiName(m));
                levels.Add(LabiGrowthRules.IsKid(m) ? VillageText.Format("village.ranch.growing", "새끼 · {0}밤 뒤 다 커요", LabiGrowthRules.NightsLeft(m)) : VillageText.Format("village.level", "{0}레벨", m.Level));
                portraits.Add("monster." + m.SpeciesId + (m.IsVariant ? ".variant" : "") + ".idle.0");
            }
            eggsTitle = VillageText.Format("village.nursery.eggs", "품은 알 {0}개", save.Eggs.Count);
            foreach (var egg in save.Eggs)
                eggTexts.Add(VillageText.Format("village.nursery.egg_row", "{0} 알 · 내일 아침에 깨요", VillageText.MonsterName(egg.SpeciesId)));
        }

        private int PickRows { get { return (Ctx.Save.Ranch.Count + Columns - 1) / Columns; } }

        protected override float ContentHeight(float width)
        {
            if (ShowsBuilding) return building.Height;
            Rebuild();
            float s = VillageGui.S;
            return (4 + 20 + PairH + 8 + PickRows * (PickH + 4) + 6 + 20 + eggTexts.Count * 18 + 6) * s;
        }

        protected override void DrawContent(Rect r)
        {
            if (ShowsBuilding) { building.Draw(r); return; }
            Rebuild();
            float s = VillageGui.S;
            var save = Ctx.Save;
            float y = r.y + 4 * s;
            VillageGui.Label(new Rect(r.x + 8 * s, y, r.width - 16 * s, 18 * s), helpText, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            y += 20 * s;

            // 짝 카드: 고른 두 마리 그림 + 짝짓기 버튼, 안 되는 이유는 아래 자기 줄에.
            var pair = new Rect(r.x + 6 * s, y, r.width - 12 * s, PairH * s);
            VillageGui.Card(pair);
            var wa = new Rect(pair.x + 6 * s, pair.y + 6 * s, 40 * s, 40 * s);
            var wb = new Rect(wa.xMax + 18 * s, wa.y, 40 * s, 40 * s);
            VillageGui.Well(wa);
            VillageGui.Well(wb);
            var ma = save.FindMonster(pickA);
            var mb = save.FindMonster(pickB);
            if (ma != null) VillageGui.Icon(wa, PortraitOf(ma), 2);
            if (mb != null) VillageGui.Icon(wb, PortraitOf(mb), 2);
            VillageGui.Label(new Rect(wa.xMax, wa.y, 18 * s, wa.height), "+", VillageGui.BodySize, TextAnchor.MiddleCenter, true, VillageGui.Gold);
            float tx = wb.xMax + 10 * s;
            var btn = new Rect(pair.xMax - 158 * s, pair.y + 6 * s, 150 * s, 22 * s);
            VillageGui.Label(new Rect(tx, pair.y + 6 * s, btn.x - tx - 8 * s, 20 * s), pairText, VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            if (VillageGui.Button(btn, breedLabel, check == BreedCheck.Ok)) Breed(ma, mb);
            if (reason != null)
                VillageGui.Label(new Rect(tx, pair.y + 30 * s, pair.xMax - tx - 8 * s, 18 * s), reason, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Short);
            y = pair.yMax + 8 * s;

            // 괴물 고르기: 누르면 짝으로 고른다. 같은 괴물을 다시 누르면 뺀다.
            float cw = (r.width - 12 * s - (Columns - 1) * 4 * s) / Columns;
            for (int i = 0; i < save.Ranch.Count && i < names.Count; i++)
            {
                var m = save.Ranch[i];
                var card = new Rect(r.x + 6 * s + (i % Columns) * (cw + 4 * s), y + (i / Columns) * (PickH + 4) * s, cw, PickH * s);
                bool picked = m.Id == pickA || m.Id == pickB;
                VillageGui.Card(card, picked);
                var well = new Rect(card.x + 4 * s, card.y + 4 * s, 32 * s, 32 * s);
                VillageGui.Well(well);
                VillageGui.Icon(well, portraits[i], 1);
                VillageGui.Label(new Rect(well.xMax + 6 * s, card.y + 3 * s, card.xMax - well.xMax - 10 * s, 18 * s), names[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true);
                VillageGui.Label(new Rect(well.xMax + 6 * s, card.y + 20 * s, card.xMax - well.xMax - 10 * s, 16 * s), levels[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Gold);
                if (GUI.Button(card, GUIContent.none, GUIStyle.none)) Pick(m.Id);
            }
            y += PickRows * (PickH + 4) * s + 6 * s;

            VillageGui.Label(new Rect(r.x + 8 * s, y, r.width - 16 * s, 18 * s), eggsTitle, VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            y += 20 * s;
            for (int i = 0; i < eggTexts.Count; i++)
            {
                VillageGui.Label(new Rect(r.x + 16 * s, y, r.width - 24 * s, 18 * s), eggTexts[i], VillageGui.BodySize);
                y += 18 * s;
            }
        }

        private string PortraitOf(MonsterInstance m)
        {
            int i = Ctx.Save.Ranch.IndexOf(m);
            return i >= 0 && i < portraits.Count ? portraits[i] : null;
        }

        private void Breed(MonsterInstance a, MonsterInstance b)
        {
            if (VillageRules.Breed(Ctx.Save, a, b) != BreedCheck.Ok) return;
            if (PairSceneEnabled && SceneOn) pairScene.Play(a, b); // 알림과 소리는 장면이 대신한다
            else
            {
                AudioService.PlaySfx(SoundKeys.Feed);
                Ctx.Toast(VillageText.Format("village.toast.egg", "{0} 알이 생겼어요! 내일 아침에 깨요", VillageText.MonsterName(a.SpeciesId)));
            }
            pickA = pickB = -1;
            stamp = int.MinValue;
            shelf.EggLaid();
            Ctx.Commit();
        }

        private void Pick(int id)
        {
            AudioService.PlaySfx(SoundKeys.UiToggle);
            if (pickA == id) { pickA = -1; return; }
            if (pickB == id) { pickB = -1; return; }
            if (pickA < 0) pickA = id;
            else pickB = id;
        }
    }
}
