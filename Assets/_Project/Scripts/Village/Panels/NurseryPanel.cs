// 역할: 부화장 창. 같은 종 두 마리를 골라 알을 얻고(번식), 품은 알을 보고, 부화장을 짓거나 올린다.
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

        public override string Title { get { return VillageText.BuildingName(BuildingId.Nursery); } }

        protected override string[] Tabs
        {
            get
            {
                if (Ctx.Save.LevelOf(BuildingId.Nursery) <= 0) return null;
                return new[] { VillageText.Get("village.tab.breed", "짝짓기"), VillageText.Get("village.tab.building", "건물") };
            }
        }

        private bool ShowsBuilding { get { return Tabs == null || Tab == 1; } }

        public override void Open()
        {
            base.Open();
            pickA = pickB = -1;
        }

        private float RowHeight { get { return 24 * VillageGui.S; } }

        protected override float ContentHeight(float width)
        {
            if (ShowsBuilding) return building.Height;
            var save = Ctx.Save;
            return 110 * VillageGui.S + (save.Ranch.Count + save.Eggs.Count) * RowHeight;
        }

        protected override void DrawContent(Rect r)
        {
            if (ShowsBuilding) { building.Draw(r); return; }
            float s = VillageGui.S;
            var save = Ctx.Save;
            float y = r.y;
            VillageGui.Label(new Rect(r.x, y, r.width, 20 * s),
                VillageText.Get("village.nursery.help", "같은 종 두 마리를 고르면 알이 생기고, 다음 날 아침에 새끼가 나와요"), 11, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            y += 24 * s;

            var a = save.FindMonster(pickA);
            var b = save.FindMonster(pickB);
            var check = VillageRules.CheckBreed(save, a, b);
            string pairText = (a != null ? VillageText.MonsterName(a.SpeciesId) : "?") + " + " + (b != null ? VillageText.MonsterName(b.SpeciesId) : "?");
            VillageGui.Label(new Rect(r.x, y, 180 * s, 22 * s), pairText, 12, TextAnchor.MiddleLeft, true);
            if (VillageGui.Button(new Rect(r.x + 184 * s, y, 140 * s, 22 * s),
                    VillageText.Format("village.nursery.breed", "짝짓기 {0}냥", RanchRules.BreedCost), check == BreedCheck.Ok))
            {
                if (VillageRules.Breed(save, a, b) == BreedCheck.Ok)
                {
                    AudioService.PlaySfx(SoundKeys.Feed);
                    Ctx.Toast(VillageText.Format("village.toast.egg", "{0} 알이 생겼어요! 내일 아침에 깨요", VillageText.MonsterName(a.SpeciesId)));
                    pickA = pickB = -1;
                    Ctx.Commit();
                }
            }
            if (check != BreedCheck.Ok && (a != null || b != null))
                VillageGui.Label(new Rect(r.x + 300 * s, y, r.width - 300 * s, 22 * s), VillageText.BreedReason(check), 10, TextAnchor.MiddleLeft, false, VillageGui.Short);
            y += 30 * s;

            // 괴물 목록: 누르면 짝으로 고른다. 같은 괴물을 다시 누르면 뺀다.
            foreach (var m in save.Ranch)
            {
                bool picked = m.Id == pickA || m.Id == pickB;
                string label = VillageText.MonsterName(m.SpeciesId) + (m.IsVariant ? " ★" : "") + "  " + VillageText.Format("village.level", "{0}레벨", m.Level);
                if (VillageGui.Button(new Rect(r.x, y, 220 * s, 20 * s), label, true, picked)) Pick(m.Id);
                y += RowHeight;
            }
            y += 6 * s;

            VillageGui.Label(new Rect(r.x, y, r.width, 20 * s),
                VillageText.Format("village.nursery.eggs", "품은 알 {0}개", save.Eggs.Count), 11, TextAnchor.MiddleLeft, true);
            y += 22 * s;
            foreach (var egg in save.Eggs)
            {
                VillageGui.Label(new Rect(r.x + 8 * s, y, r.width, 20 * s),
                    VillageText.Format("village.nursery.egg_row", "{0} 알 · 내일 아침에 깨요", VillageText.MonsterName(egg.SpeciesId)), 11);
                y += RowHeight;
            }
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
