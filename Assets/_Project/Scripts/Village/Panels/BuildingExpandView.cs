// 역할: 건물 짓기·넓히기 화면(화면 전체). 풀밭에 지금 건물과 다음 건물을 나란히 세우고, 좋아지는 것은 그림으로, 드는 것은 칸으로 한 번만 보여 준다.
// 붙이는 곳: 없음 (일반 C# 클래스). BuildingSection이 그리고, 눌린 일을 받아 처리한다. 배치·좋아지는 것 목록은 BuildingExpandLayout·BuildingExpandRules.
// 왜: 효과와 못 하는 까닭이 긴 글줄이라 읽히지 않았고, 재료가 여럿 모자라면 글이 잘릴 것 같다는 지적이 있었다.
using System.Collections.Generic;
using BrambleSong.Logic;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Village
{
    public enum ExpandAction { None = 0, Go = 1, Jobs = 2, Leave = 3 }

    public sealed class BuildingExpandView
    {
        private const float GrownSeconds = 1.6f; // 넓힌 뒤 새 건물 둘레가 빛나는 시간
        private static readonly Color GroundShade = new Color(0.1f, 0.16f, 0.08f, 1f), BuildGlow = new Color(1f, 0.89f, 0.6f, 1f);
        private static readonly Color OldTint = new Color(0.92f, 0.9f, 0.88f, 1f);

        private readonly BuildingId building;
        private readonly CostView cost = new CostView();
        private readonly string[] costNotes = new string[BuildingExpandLayout.MaxCosts], shorts = new string[BuildingExpandLayout.MaxCosts];

        private struct Row { public string Text, Sprite, Picture, Lumi; }
        private readonly List<Row> rows = new List<Row>();

        private BuildingExpandLayout layout;
        private int layoutW, layoutH, level;
        private string title, coins, nowKey, nextKey, nowText, nextText, gainHead, gainNote, goText, hintText, jobsText, leaveText;
        private bool atMax, ready, partShort;
        private float grownAt = -10f;

        public BuildingExpandView(BuildingId building) { this.building = building; }

        /// <summary>방금 넓혔다: 새 건물 둘레를 잠깐 밝힌다.</summary>
        public void Grown() { grownAt = Time.unscaledTime; }

        public void Rebuild(SaveData save)
        {
            level = save.LevelOf(building);
            atMax = level >= BuildingRules.MaxLevel;
            string name = VillageText.BuildingName(building);
            title = level <= 0 ? VillageText.Format("village.expand.build_title", "{0} 짓기", name) : VillageText.Format("village.expand.title", "{0} 넓히기", name);
            coins = save.Coins.ToString();
            leaveText = level <= 0 ? VillageText.Get("cabin.leave", "나가기") : VillageText.Get("village.expand.back", "돌아가기");
            jobsText = VillageText.Get("village.expand.jobs", "부품 만들러 가기");
            nowKey = VillageArt.BuildingKey(building, level);
            nowText = level <= 0 ? VillageText.Get("village.not_built", "아직 짓지 않았어요") : atMax ? VillageText.UpgradeReason(UpgradeResult.MaxLevel) : VillageText.Get("village.now", "지금");
            int shown = atMax ? level : level + 1; // 다 넓혔으면 지금 단계에서 무엇이 좋은지 보여 준다
            nextKey = VillageArt.BuildingKey(building, shown);
            nextText = VillageText.Format("village.level", "{0}레벨", shown);
            gainHead = level <= 0 ? VillageText.Get("village.expand.if_built", "지으면") : atMax ? VillageText.Get("village.now", "지금") : VillageText.Get("village.expand.if_grown", "넓히면");
            goText = level <= 0 ? VillageText.Get("village.build", "짓기") : VillageText.Get("village.expand.go", "넓히기");
            BuildGains(save, shown);

            cost.Set(atMax ? null : BuildingRules.CostToReach(building, level + 1), save);
            partShort = false;
            for (int i = 0; i < cost.Count; i++)
            {
                costNotes[i] = VillageText.CostReason(cost, i);
                shorts[i] = cost.Enough[i] ? null : VillageText.Format("village.cost.short", "{0} 부족", cost.Short[i]);
                if (!cost.Enough[i] && cost.PartOf[i] != null) partShort = true;
            }
            var check = VillageRules.CheckUpgrade(save, building);
            ready = check == UpgradeResult.Done;
            hintText = ready || atMax ? null
                : check == UpgradeResult.NotEnoughCoins || check == UpgradeResult.NotEnoughMaterials ? VillageText.Get("village.cost.red", "빨간 칸을 더 모아야 해요")
                : VillageText.UpgradeReason(check);
        }

        private void BuildGains(SaveData save, int shown)
        {
            rows.Clear();
            gainNote = null;
            foreach (var g in BuildingExpandRules.Gains(building, shown, save))
            {
                var row = new Row();
                switch (g.Kind)
                {
                    case BuildingGainKind.RanchSeats:
                        row.Sprite = nextKey;
                        row.Text = Range(VillageText.Get("village.gain.ranch_seats", "라비 자리"), g);
                        break;
                    case BuildingGainKind.WorkSlots:
                        row.Sprite = "icon.work.carry";
                        row.Text = Range(VillageText.Get("village.gain.work_slots", "작업대 자리"), g);
                        break;
                    case BuildingGainKind.Area:
                        row.Sprite = AreaSprite((RanchArea)g.Id);
                        row.Text = VillageText.Format("village.gain.area", "{0} 쉼터", HintText.AreaName((RanchArea)g.Id));
                        gainNote = VillageText.Format("village.gain.area_note", "쉼터를 좋아하는 라비는\n아침 재료를 {0}개 더 가져와요", RanchProduceRules.HappyBonus);
                        break;
                    case BuildingGainKind.Craft:
                        row.Picture = WorkshopWallView.PictureOf((Instrument)g.Id, InstrumentVersionRules.Wood);
                        row.Text = VillageText.Format("village.gain.craft", "{0} 만들기", VillageText.InstrumentName((Instrument)g.Id));
                        break;
                    case BuildingGainKind.Sound:
                        row.Picture = WorkshopWallView.PictureOf(Instrument.Flute, g.Id);
                        row.Text = VillageText.Format("village.gain.sound", "{0} 소리", VillageText.Get("workshop.sound." + g.Id, WorkshopPanel.VersionName(g.Id)));
                        break;
                    case BuildingGainKind.Eggs:
                        row.Picture = "Cabin/icon_egg";
                        row.Text = VillageText.Get("village.gain.eggs", "짝을 지어 알 얻기");
                        break;
                    case BuildingGainKind.LumiChance:
                        row.Picture = LabiPickerScreen.FrontPath("fox");
                        row.Lumi = "fox";
                        row.Text = VillageText.Format("village.gain.lumi", "루미가 나올 확률 +{0}%", g.To);
                        break;
                    default:
                        row.Sprite = nextKey;
                        row.Text = Range(VillageText.Get("village.gain.band_seats", "악단 자리"), g);
                        break;
                }
                rows.Add(row);
            }
        }

        // "라비 자리 14 → 20". 처음 짓는 것이거나 더 넓힐 것이 없으면 "라비 자리 20".
        private string Range(string name, BuildingGain g)
        {
            return g.From <= 0 || atMax ? name + " " + g.To : VillageText.Format("village.gain.range", "{0} {1} → {2}", name, g.From, g.To);
        }

        private static string AreaSprite(RanchArea a)
        {
            switch (a)
            {
                case RanchArea.Water: return "village.well";
                case RanchArea.Shade: return "village.bigtree";
                case RanchArea.Flowers: return "village.flowerbed";
                case RanchArea.Rocks: return "village.rock";
                case RanchArea.Light: return "village.lamp";
                default: return "icon.mat.reed";
            }
        }

        /// <param name="canOpenJobs">부품을 만드는 "일 맡기기"를 이 창에서 바로 열 수 있는지(목장).</param>
        public ExpandAction Draw(bool canOpenJobs)
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (layout == null || layoutW != w || layoutH != h) layout = BuildingExpandLayout.For(layoutW = w, layoutH = h);
            var l = layout;
            RanchMeadowView.DrawBack(1f);
            if (atMax)
            {
                DrawBuilding(l.Alone, nextKey, true, Color.white);
                DrawLevelTag(l.AloneTag, nowText, level, true);
            }
            else
            {
                DrawBuilding(l.Now, nowKey, false, level <= 0 ? Color.white : OldTint);
                DrawLevelTag(l.NowTag, nowText, level, false);
                DrawArrow(l.Arrow);
                DrawBuilding(l.Next, nextKey, true, Color.white);
                DrawLevelTag(l.NextTag, nextText, level + 1, true);
            }
            GladeGui.Sign(l.SignX, l.SignY, title);
            WorkshopWallView.DrawCoins(l.Coins, coins);
            DrawGains(l);
            bool jobs = canOpenJobs && partShort;
            if (!atMax)
            {
                GladeGui.Paper(l.Costs, false);
                HudZones.Mark(MenuDraw.ToScreen(l.Costs));
                for (int i = 0; i < cost.Count; i++) WorkshopWallView.DrawCost(l.Cost(i, cost.Count), cost, i, shorts[i]);
                CabinRoomView.IconButton(l.Go, goText, null, 0, ready ? UiPart.ButtonGo : UiPart.ButtonLock, 24);
                if (hintText != null)
                {
                    GladeGui.Paper(l.Hint, false);
                    GladeGui.Fit(new UiRect(l.Hint.X + 12, l.Hint.Y, l.Hint.W - 24, l.Hint.H), hintText, UiSkin.Warn);
                }
                if (jobs) CabinRoomView.IconButton(l.Jobs, jobsText, "Ranch/icon_work", 20, UiPart.Button, 16);
            }
            bool leave = CabinRoomView.BackKey(w, h, leaveText);
            DrawCostNote(l);

            if (leave) return ExpandAction.Leave;
            if (jobs && CabinRoomView.Pressed(l.Jobs)) return ExpandAction.Jobs;
            return !atMax && ready && CabinRoomView.Pressed(l.Go) ? ExpandAction.Go : ExpandAction.None;
        }

        private void DrawBuilding(UiRect at, string key, bool lit, Color tint)
        {
            if (Event.current.type != EventType.Repaint) return;
            var sp = VillageArt.Get(key);
            if (sp == null || sp.texture == null) return;
            float s = MenuDraw.Scale;
            var box = MenuDraw.ToScreen(at);
            var tr = sp.textureRect;
            float k = Mathf.Min(box.width / tr.width, box.height / tr.height), w = tr.width * k, h = tr.height * k;
            if (lit)
            {
                float fresh = 1f - Mathf.Clamp01((Time.unscaledTime - grownAt) / GrownSeconds);
                ResultFx.Glow(new Rect(box.center.x - w * 0.75f, box.yMax - h * 1.2f, w * 1.5f, h * 1.45f), BuildGlow, 0.8f + 1.6f * fresh);
            }
            ResultFx.Glow(new Rect(box.center.x - w * 0.6f, box.yMax - 17 * s, w * 1.2f, 28 * s), GroundShade, 1.7f); // 땅에 닿은 그늘
            var old = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(UiSkin.Snapped(new Rect(box.center.x - w / 2, box.yMax - h, w, h)), sp.texture,
                new Rect(tr.x / sp.texture.width, tr.y / sp.texture.height, tr.width / sp.texture.width, tr.height / sp.texture.height));
            GUI.color = old;
        }

        private static void DrawArrow(UiRect r)
        {
            // 짙은 테 위에 금빛 화살표: 풀밭 위에서도 보이게 두 번 겹쳐 그린다
            Arrow(r, 0, UiSkin.WoodDark);
            Arrow(r, 2, UiSkin.Selected);
        }

        private static void Arrow(UiRect r, int inset, Color c)
        {
            int half = r.H / 2, head = half, cy = r.Y + half;
            MenuDraw.Fill(new UiRect(r.X + inset, cy - 8 + inset, r.W - head - inset + 1, 16 - 2 * inset), c);
            for (int i = 0; i < head - 2 * inset; i++)
                MenuDraw.Fill(new UiRect(r.Right - head + inset + i, cy - (head - 2 * inset - i), 1, 2 * (head - 2 * inset - i)), c);
        }

        private static void DrawLevelTag(UiRect at, string text, int level, bool gold)
        {
            if (Event.current.type != EventType.Repaint) return;
            float s = MenuDraw.Scale, pips = level > 0 ? BuildingRules.MaxLevel * 13 * s + 6 * s : 0;
            var r = MenuDraw.ToScreen(at);
            var st = MenuDraw.Style(1, TextAnchor.MiddleLeft);
            float tw = Mathf.Min(Hud.TextWidth(text, st), r.width - pips - 22 * s), w = tw + pips + 22 * s;
            var t = new Rect(Mathf.Round(r.center.x - w / 2), r.y, w, r.height);
            UiSkin.Round(t, 10 * s, gold ? UiSkin.AccentFill : UiSkin.Line);
            UiSkin.Round(new Rect(t.x + 1.4f * s, t.y + 1.4f * s, t.width - 2.8f * s, t.height - 2.8f * s), 8.6f * s, gold ? UiSkin.Selected : UiSkin.PanelFill);
            WorkshopWallView.FitScreen(new Rect(t.x + 11 * s, t.y, tw + 3 * s, t.height), text, UiSkin.Text);
            if (level > 0) WorkshopWallView.DrawPips(t.x + 17 * s + tw, t.center.y, level, BuildingRules.MaxLevel);
        }

        private void DrawGains(BuildingExpandLayout l)
        {
            var paper = l.GainPaper(rows.Count, gainNote != null);
            GladeGui.Paper(paper, false);
            HudZones.Mark(MenuDraw.ToScreen(paper));
            GladeGui.Head(l.GainHead.X, l.GainHead.Y, l.GainHead.W, gainHead);
            for (int i = 0; i < rows.Count && i < BuildingExpandLayout.MaxGains; i++)
            {
                var at = MenuDraw.ToScreen(l.GainIcons[i]);
                var row = rows[i];
                if (row.Lumi != null) PictureCache.DrawFit(at, PictureCache.GetLumi("lumi.expand", row.Picture, row.Lumi), Color.white);
                else if (row.Picture != null) PictureCache.DrawFit(at, PictureCache.Get(row.Picture), Color.white);
                else VillageGui.Icon(at, row.Sprite);
                GladeGui.Fit(l.GainTexts[i], row.Text, UiSkin.Text, TextAnchor.MiddleLeft);
            }
            if (gainNote != null) GladeGui.TwoLines(l.GainNote, gainNote, UiSkin.Dim);
        }

        // 재료 칸에 마우스를 올리면 이름과 어디서 얻는지를 쪽지로 띄운다(공방 화면과 같다).
        private void DrawCostNote(BuildingExpandLayout l)
        {
            if (Event.current.type != EventType.Repaint) return;
            for (int i = 0; i < cost.Count; i++)
            {
                if (!MenuDraw.ToScreen(l.Cost(i, cost.Count)).Contains(Event.current.mousePosition)) continue;
                HudZones.BeginAllowEdge();
                GladeGui.WrappedNote(l.Costs.X + 70, l.Costs.Y - 50, l.Costs.W - 140, costNotes[i], 0);
                HudZones.EndAllowEdge();
                return;
            }
        }
    }
}
