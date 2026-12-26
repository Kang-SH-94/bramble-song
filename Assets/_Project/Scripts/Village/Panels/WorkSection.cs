// 역할: 목장 창의 "일 맡기기" 탭. 왼쪽 위에 지어 둔 작업대(무엇을 무엇으로 바꾸는지·맡은 라비·지금 상태), 오른쪽에 그 일을 맡길 수 있는 라비, 왼쪽 아래에 작업대 더 짓기.
// 붙이는 곳: 없음 (일반 C# 클래스). RanchPanel이 하나 들고 Height/Draw를 부른다.
// 왜: 작업대 규칙(RanchWorkRules)만 있고 라비를 맡기는 화면이 없어 부품을 만들 수 없었다.
//     창을 더 띄우지 않고 "왼쪽에서 고르고 오른쪽에서 누르기" 두 번으로 끝난다. 처음 열면 빈 작업대가 이미 골라져 있다.
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class WorkSection
    {
        private const float EnergyH = 40, RowH = 62, BuildH = 42, Gap = 4, RightW = 236, LabiH = 44;
        // 제목 붙은 칸: 위 여백(제목 판 아래), 아래 여백, 칸 사이(다음 칸 제목이 윗테에 걸치는 몫 포함)
        private const float SecTop = 12, SecBottom = 4, SecGap = 14, NoteH = 20;

        private sealed class StationRow
        {
            public RanchStation Station;
            public StationRecipe Recipe;
            public string Name, InText, OutText, StateText, WorkerName, WorkerPath, StoreText, HelpText, InIcon, InPartIcon, OutIcon;
            public Color StateColor;
        }

        private sealed class BuildRow
        {
            public StationRecipe Recipe;
            public string Name, What, Icon;
            public Color WhatColor;
            public string[] Icons, Texts;
            public bool[] Enough;
            public bool Can;
        }

        private sealed class LabiRow
        {
            public int Id, Stars;
            public string Name, Path, Note, Skill;
            public bool Can, Here;
        }

        private readonly VillageContext ctx;
        private readonly List<StationRow> stations = new List<StationRow>();
        private readonly List<BuildRow> builds = new List<BuildRow>();
        private readonly List<LabiRow> labi = new List<LabiRow>();
        private int picked = -1;
        private int version, builtFor = -1;
        private bool energyLow;
        private string energyText, energyHelp, slotsText, pickTitle, noneText, pickHint, othersText, stationsTitle, buildTitle, costLabel;

        public WorkSection(VillageContext ctx) { this.ctx = ctx; }

        /// <summary>창을 열 때: 옆에 쌓인 부품을 창고로 옮기고, 빈 작업대를 먼저 골라 둔다.</summary>
        public void Open()
        {
            var save = ctx.Save;
            RanchWorkRules.EnsureStarters(save);
            RanchWorkRules.DropMissingWorkers(save);
            WorkNow(save);
            picked = -1;
            if (save.RanchStations != null)
                foreach (var st in save.RanchStations) if (st.WorkerId == 0) { picked = st.Kind; break; }
            if (picked < 0 && save.RanchStations != null && save.RanchStations.Count > 0) picked = save.RanchStations[0].Kind;
            version++;
        }

        /// <summary>마당에서 그 작업대에 말을 걸어 열었을 때: 그 작업대를 골라 둔다.</summary>
        public void Pick(StationKind k) { picked = (int)k; version++; }

        /// <summary>다른 탭에서 라비를 팔거나 동료로 데려갔을 때: 그 라비가 맡던 작업대를 비우고 목록을 다시 만든다.</summary>
        public void Refresh()
        {
            RanchWorkRules.DropMissingWorkers(ctx.Save);
            version++;
        }

        /// <summary>쌓인 부품을 창고로 옮기고, 모아 둔 노래 기운이 있으면 바로 일하게 한다(맡긴 결과가 그 자리에서 보이게).</summary>
        private static void WorkNow(SaveData save)
        {
            RanchWorkRules.Collect(save);
            if (RanchWorkRules.Run(save) > 0) RanchWorkRules.Collect(save);
        }

        private float StationsH { get { return SecTop + stations.Count * (RowH + Gap) + SecBottom; } }
        private float BuildsH { get { return SecTop + NoteH + builds.Count * (BuildH + Gap) + SecBottom; } }

        public float Height
        {
            get
            {
                Rebuild();
                float left = StationsH + (slotsText != null ? SecGap + BuildsH : 0);
                float right = 30 + Mathf.Max(1, labi.Count) * (LabiH + Gap) + 24;
                return (EnergyH + SecGap + Mathf.Max(left, right) + 4) * VillageGui.S;
            }
        }

        private static string PartName(RanchPart p) { return VillageText.Get(RanchWorkRules.PartNameKey(p), p.ToString()); }
        private static string T(string key, string korean) { return VillageText.Get("ranch.work." + key, korean); }

        /// <summary>작업대 이름. 마중 자리 창도 "이 작업대를 지어요"라고 같은 이름으로 짚어 준다.</summary>
        public static string StationName(StationKind k)
        {
            switch (k)
            {
                case StationKind.Saw: return T("saw", "나무 다듬기");
                case StationKind.Garden: return T("garden", "먹이밭 가꾸기");
                case StationKind.Weaver: return T("weaver", "갈대 엮기");
                case StationKind.StoneBench: return T("stone", "돌 다듬기");
                case StationKind.Spinner: return T("spinner", "솜실 잣기");
                case StationKind.Tuner: return T("tuner", "결정 맞추기");
                case StationKind.CarryPost: return T("carry", "나르기");
                default: return T("song", "노래하기");
            }
        }

        private void Rebuild()
        {
            var save = ctx.Save;
            int stamp = unchecked(VillageGui.Stamp(save) * 31 + version);
            if (builtFor == stamp) return;
            builtFor = stamp;
            stations.Clear(); builds.Clear(); labi.Clear();
            energyText = save.SongEnergy + "/" + RanchWorkRules.EnergyCap;
            // 기운이 적으면 어디에 쓰는지보다 어떻게 올리는지가 먼저다(0/20인데 올리는 법이 안 보인 지적).
            energyLow = RanchWorkRules.EnergyIsLow(save);
            energyHelp = energyLow
                ? VillageText.Format("ranch.work.energy_fill", "연주하면 차요: 그날 첫 공연 +{0}~{1}, 숨은 라비 부르기 +{2}, 테이밍 +{3}, 저녁 연주 +{4}",
                    RanchWorkRules.EnergyFromConcertMin, RanchWorkRules.EnergyFromConcertMax, RanchWorkRules.EnergyFromCall, RanchWorkRules.EnergyFromTame, RanchWorkRules.EnergyFromSerenade)
                : T("energy_help", "라비에게 연주하면 차고, 맡긴 라비가 써서 부품을 만들어요. 부품은 건물을 키울 때 써요.");
            int level = save.LevelOf(BuildingId.Ranch);
            int used = save.RanchStations == null ? 0 : save.RanchStations.Count;
stationsTitle = T("stations", "라비가 하는 일");
            buildTitle = T("build_title", "작업대 더 짓기");
            costLabel = T("cost", "드는 재료");
            int free = RanchWorkRules.SlotsFor(level) - used, next = RanchWorkRules.NextSlotLevel(level);
            // 더 지을 자리가 없으면 다음 길(목장 레벨)을 알려 주고, 끝까지 올렸으면 칸을 숨긴다.
            slotsText = free > 0 ? VillageText.Format("ranch.work.slots", "{0}개 더 지을 수 있어요", free)
                : next > 0 ? VillageText.Format("ranch.work.next", "목장을 {0}레벨로 올리면 더 지을 수 있어요", next) : null;
            if (save.RanchStations != null) foreach (var st in save.RanchStations) stations.Add(MakeStation(save, st));
            foreach (var r in RanchWorkRules.AllRecipes)
            {
                var res = RanchWorkRules.CanBuild(save, r.Kind);
                // 지금 목장 레벨로 놓을 수 있는 것만 보인다(먼 것까지 늘어놓으면 무엇을 할지 흐려진다)
                if (res != RanchWorkRules.BuildResult.Ok && res != RanchWorkRules.BuildResult.CantAfford) continue;
                var b = new BuildRow { Recipe = r, Name = StationName(r.Kind), What = What(r), WhatColor = VillageGui.Dim, Can = res == RanchWorkRules.BuildResult.Ok, Icon = JobIcon(r) };
                b.Icons = new string[r.Cost.Length]; b.Texts = new string[r.Cost.Length]; b.Enough = new bool[r.Cost.Length];
                for (int i = 0; i < r.Cost.Length; i++)
                {
                    int have = save.MaterialCount(r.Cost[i].Kind);
                    b.Icons[i] = VillageGui.MaterialIcon(r.Cost[i].Kind);
                    // 드는 수만 적는다: "31/6"은 가진 것과 드는 것이 헷갈린다(가진 수는 창 맨 위에 늘 보인다).
                    b.Texts[i] = r.Cost[i].Amount.ToString();
                    b.Enough[i] = have >= r.Cost[i].Amount;
                    if (!b.Enough[i] && b.WhatColor != VillageGui.Short)
                    {
                        b.What = VillageText.Format("ranch.work.short", "{0}이(가) {1}개 더 있어야 해요", VillageText.MaterialName(r.Cost[i].Kind), r.Cost[i].Amount - have);
                        b.WhatColor = VillageGui.Short;
                    }
                }
                builds.Add(b);
            }
            BuildLabi(save);
        }

        /// <summary>그 작업대 그림: 만드는 부품, 부품이 없는 자리(나르기·노래)는 하는 일 그림.</summary>
        private static string JobIcon(StationRecipe r)
        {
            return r.Makes ? VillageGui.PartIcon(r.Out) : r.Kind == StationKind.CarryPost ? "icon.work.carry" : "icon.work.song";
        }

        private static string What(StationRecipe r)
        {
            if (r.Kind == StationKind.CarryPost) return T("carry_what", "만든 것을 창고로 옮겨 줘요");
            if (r.Kind == StationKind.SongPerch) return T("song_what", "노래로 다른 라비 일을 빠르게 해요");
            return VillageText.Format("ranch.work.makes", "{0} 만들기", PartName(r.Out));
        }

        private StationRow MakeStation(SaveData save, RanchStation st)
        {
            var kind = (StationKind)st.Kind;
            var r = RanchWorkRules.RecipeOf(kind);
            var row = new StationRow { Station = st, Recipe = r, Name = StationName(kind), HelpText = r.Makes ? null : What(r), OutIcon = JobIcon(r) };
            if (r.Makes)
            {
                row.InIcon = VillageGui.MaterialIcon(r.InMaterial);
                row.InText = VillageText.MaterialName(r.InMaterial) + " " + r.InAmount;
                if (r.InPartAmount > 0) row.InPartIcon = VillageGui.PartIcon(r.InPart);
                row.OutText = PartName(r.Out) + " " + r.OutAmount;
                row.StoreText = VillageText.Format("ranch.work.store", "가진 것 {0}", RanchWorkRules.PartCount(save, r.Out) + st.Stock);
            }
            var m = st.WorkerId != 0 ? save.FindMonster(st.WorkerId) : null;
            if (m != null)
            {
                row.WorkerName = VillageText.MonsterName(m.SpeciesId);
                row.WorkerPath = "RabiPoses/" + m.SpeciesId + "/happy";
            }
            switch (RanchWorkRules.StateOf(save, st))
            {
                case RanchWorkRules.StationState.Working:
                    row.StateText = save.SongEnergy > 0 ? T("st_work", "일하는 중") : T("st_energy", "노래 기운을 기다려요");
                    row.StateColor = save.SongEnergy > 0 ? UiSkin.Good : UiSkin.Warn; break;
                case RanchWorkRules.StationState.Helper: row.StateText = T("st_help", "돕는 중"); row.StateColor = UiSkin.Good; break;
                case RanchWorkRules.StationState.Hungry: row.StateText = T("st_hungry", "라비 먹이가 없어 쉬어요"); row.StateColor = UiSkin.Warn; break;
                case RanchWorkRules.StationState.NoInput:
row.StateText = InputReason(save, r); row.StateColor = UiSkin.Warn; break;
                case RanchWorkRules.StationState.Full: row.StateText = T("st_full", "가득 만들어서 쉬어요"); row.StateColor = UiSkin.Dim; break;
                default: row.StateText = T("st_empty", "맡길 라비를 골라요"); row.StateColor = UiSkin.Accent; break;
            }
            return row;
        }

        /// <summary>왜 못 만드는지. 재료가 있는데도 쉬면(다음 건물 몫 남김) 그 까닭을 따로 알린다.</summary>
        private static string InputReason(SaveData save, StationRecipe r)
        {
            string mat = VillageText.MaterialName(r.InMaterial);
            int have = save.MaterialCount(r.InMaterial);
            if (have < r.InAmount) return VillageText.Format("ranch.work.st_input", "{0}이(가) 더 있어야 해요", mat);
            if (have - RanchWorkRules.ReserveOf(save, r.InMaterial) < r.InAmount) return VillageText.Format("ranch.work.st_reserve", "건물 지을 {0}은(는) 남겨 둬요", mat);
            return VillageText.Format("ranch.work.st_input", "{0}이(가) 더 있어야 해요", PartName(r.InPart));
        }

        private void BuildLabi(SaveData save)
        {
            pickTitle = null;
            if (picked < 0) return;
            var kind = (StationKind)picked;
            pickTitle = VillageText.Format("ranch.work.pick", "{0} 맡길 라비", StationName(kind));
            pickHint = T("pick_hint", "라비를 누르면 바로 맡겨요");
            noneText = T("none", "이 일을 할 줄 아는 라비가 아직 없어요.\n서식지에서 새 라비를 만나 봐요.");
            int others = 0;
            foreach (var m in save.Ranch)
            {
                int stars = RanchWorkRules.StarsFor(m.SpeciesId, kind);
                if (stars <= 0) { others++; continue; }
                var at = RanchWorkRules.StationOfWorker(save, m.Id);
                bool companion = save.CompanionIds.Contains(m.Id);
                bool kid = LabiGrowthRules.IsKid(m);
                bool here = at != null && at.Kind == picked;
                labi.Add(new LabiRow
                {
                    Id = m.Id, Stars = stars, Here = here, Can = !companion && !kid,
                    Name = VillageText.LabiName(m),
                    Path = "RabiPoses/" + m.SpeciesId + "/happy",
                    Skill = stars >= 3 ? T("skill3", "아주 잘해요") : stars == 2 ? T("skill2", "잘해요") : T("skill1", "할 수 있어요"),
                    Note = kid ? VillageText.Format("village.ranch.growing", "새끼 · {0}밤 뒤 다 커요", LabiGrowthRules.NightsLeft(m)) : companion ? T("companion", "함께 다니는 중") : here ? T("here", "맡고 있어요 · 누르면 쉬어요")
                        : at != null ? VillageText.Format("ranch.work.busy", "지금은 {0}", StationName((StationKind)at.Kind)) : T("free", "쉬고 있어요")
                });
            }
            // 데리고 있는데 목록에 없는 라비가 어디 갔는지 헷갈리지 않게
            othersText = others > 0 ? VillageText.Format("ranch.work.others", "다른 {0}마리는 이 일을 못 해요", others) : null;
            // 맡고 있는 라비 → 맡길 수 있는 라비(잘하는 순) → 함께 다니는 라비
            labi.Sort((a, b) => a.Here != b.Here ? (a.Here ? -1 : 1) : a.Can != b.Can ? (a.Can ? -1 : 1) : a.Stars != b.Stars ? b.Stars - a.Stars : a.Id - b.Id);
        }

        public void Draw(Rect r)
        {
            Rebuild();
            float s = VillageGui.S;
            DrawEnergy(new Rect(r.x + 6 * s, r.y + 2 * s, r.width - 12 * s, EnergyH * s));
            float top = r.y + (EnergyH + SecGap) * s;
            float leftW = r.width - 12 * s - (RightW + 8) * s;
            // 맡기는 칸과 짓는 칸은 제목 붙은 칸 둘로 나눈다. 한 줄로 이어 두면 같은 것처럼 보인다(시안 지적).
            var jobs = new Rect(r.x + 6 * s, top, leftW, StationsH * s);
            StageGui.Section(jobs, stationsTitle, UiSkin.Accent);
            float y = jobs.y + SecTop * s;
            RanchStation pickNow = null;
            for (int i = 0; i < stations.Count; i++)
            {
                if (DrawStation(new Rect(jobs.x + 5 * s, y, jobs.width - 10 * s, RowH * s), stations[i])) pickNow = stations[i].Station;
                y += (RowH + Gap) * s;
            }
            BuildRow buildNow = null;
            if (slotsText != null)
            {
                var more = new Rect(jobs.x, jobs.yMax + SecGap * s, leftW, BuildsH * s);
                StageGui.Section(more, buildTitle, UiSkin.Good);
                VillageGui.Label(new Rect(more.x + 10 * s, more.y + 9 * s, more.width - 20 * s, 18 * s), slotsText, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                y = more.y + (SecTop + NoteH) * s;
                for (int i = 0; i < builds.Count; i++)
                {
                    if (DrawBuild(new Rect(more.x + 5 * s, y, more.width - 10 * s, BuildH * s), builds[i])) buildNow = builds[i];
                    y += (BuildH + Gap) * s;
                }
            }
            var side = new Rect(r.xMax - (RightW + 6) * s, top, RightW * s, r.yMax - top - 4 * s);
            var chosen = DrawLabiList(side);
            // 그리는 중에 목록이 바뀌지 않게, 누른 일은 다 그린 뒤 한다.
            if (pickNow != null) { picked = pickNow.Kind; version++; AudioService.PlaySfx(SoundKeys.UiTab); }
            else if (buildNow != null) Build(buildNow.Recipe.Kind);
            else if (chosen != null) Assign(chosen);
        }

        private void DrawEnergy(Rect r)
        {
            float s = VillageGui.S;
            VillageGui.Card(r);
            string title = T("energy", "노래 기운");
            float tw = VillageGui.TextWidth(title, VillageGui.BodySize, true);
            VillageGui.Label(new Rect(r.x + 10 * s, r.y + 3 * s, tw + 4 * s, 18 * s), title, VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            // 힘 한 칸씩 세어 보이게 스무 칸으로 나눈다
            float x = r.x + 18 * s + tw, w = 8 * s;
            for (int i = 0; i < RanchWorkRules.EnergyCap; i++)
            {
                var c = new Rect(x + i * 10 * s, r.y + 7 * s, w, 10 * s);
                Hud.Fill(c, i < ctx.Save.SongEnergy ? UiSkin.AccentFill : UiSkin.BarEmpty);
            }
            VillageGui.Label(new Rect(x + RanchWorkRules.EnergyCap * 10 * s + 4 * s, r.y + 3 * s, 60 * s, 18 * s), energyText, VillageGui.BodySize);
            VillageGui.Label(new Rect(r.x + 10 * s, r.y + 20 * s, r.width - 20 * s, 16 * s), energyHelp, VillageGui.BodySize, TextAnchor.MiddleLeft, false, energyLow ? UiSkin.Accent : VillageGui.Dim);
        }

        private bool DrawStation(Rect r, StationRow row)
        {
            float s = VillageGui.S;
            bool on = row.Station.Kind == picked;
            VillageGui.Card(r, on);
            var seat = new Rect(r.x + 9 * s, r.y + 6 * s, 58 * s, 50 * s);
            if (row.WorkerPath != null)
            {
                VillageGui.Well(seat);
                PictureCache.DrawFit(new Rect(seat.x + 2 * s, seat.y + 2 * s, seat.width - 4 * s, seat.height - 5 * s), PictureCache.Get(row.WorkerPath), Color.white);
            }
            else StageGui.EmptySlot(seat);
            float x = seat.xMax + 8 * s, right = r.xMax - 8 * s;
            VillageGui.Label(new Rect(x, r.y + 4 * s, right - x, 18 * s), row.Name, VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            if (row.StoreText != null) VillageGui.Label(new Rect(x, r.y + 4 * s, right - x, 18 * s), row.StoreText, VillageGui.BodySize, TextAnchor.MiddleRight, false, VillageGui.Dim);
            if (row.HelpText != null) Item(x, r.y + 22 * s, row.OutIcon, row.HelpText);
            else
            {
                // 무엇을 넣으면 무엇이 나오는지: 그림 + 이름, 가운데 화살표
                float cx = Item(x, r.y + 22 * s, row.InIcon, row.InText);
                if (row.InPartIcon != null) { VillageGui.Icon(new Rect(cx, r.y + 24 * s, 14 * s, 14 * s), row.InPartIcon, 1); cx += 18 * s; }
                Arrow(cx + 2 * s, r.y + 31 * s, s);
                Item(cx + 18 * s, r.y + 22 * s, row.OutIcon, row.OutText);
            }
            float nx = x;
            if (row.WorkerName != null)
            {
                VillageGui.Label(new Rect(nx, r.y + 40 * s, 160 * s, 18 * s), row.WorkerName, VillageGui.BodySize);
                nx += VillageGui.TextWidth(row.WorkerName) + 8 * s;
            }
            VillageGui.Label(new Rect(nx, r.y + 40 * s, right - nx, 18 * s), row.StateText, VillageGui.BodySize, TextAnchor.MiddleLeft, false, row.StateColor);
            return GUI.Button(r, GUIContent.none, GUIStyle.none) && !on;
        }

        private static float Item(float x, float y, string icon, string text)
        {
            float s = VillageGui.S;
            VillageGui.Icon(new Rect(x, y, 18 * s, 18 * s), icon, 1);
            float w = VillageGui.TextWidth(text);
            VillageGui.Label(new Rect(x + 20 * s, y, w + 2 * s, 18 * s), text);
            return x + 24 * s + w;
        }

        private static void Arrow(float x, float cy, float s)
        {
            Hud.Fill(new Rect(x, cy - s, 7 * s, 2 * s), UiSkin.Accent);
            for (int i = 0; i < 4; i++) Hud.Fill(new Rect(x + (7 + i) * s, cy - (4 - i) * s, s, (8 - 2 * i) * s), UiSkin.Accent);
        }

        private bool DrawBuild(Rect r, BuildRow b)
        {
            float s = VillageGui.S;
            // 아직 없는 것이라 종이 카드 대신 납작한 칸 + 단추로 그린다(위의 지어 둔 작업대와 다르게).
            VillageGui.Well(r);
            float x = r.x + 8 * s, bw = 58 * s;
            VillageGui.Icon(new Rect(x, r.y + 9 * s, 24 * s, 24 * s), b.Icon, 1);
            x += 32 * s;
            float bx = r.xMax - 8 * s - bw;
            VillageGui.Label(new Rect(x, r.y + 3 * s, VillageGui.TextWidth(b.Name, VillageGui.BodySize, true) + 2 * s, 18 * s), b.Name, VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            VillageGui.Label(new Rect(x, r.y + 21 * s, bx - x - 4 * s, 18 * s), b.What, VillageGui.BodySize, TextAnchor.MiddleLeft, false, b.WhatColor);
            float lw = VillageGui.TextWidth(costLabel) + 6 * s, w = lw;
            for (int i = 0; i < b.Texts.Length; i++) w += VillageGui.ChipBoxWidth(b.Texts[i]) + 3 * s;
            float cx = r.xMax - 5 * s - w;
            VillageGui.Label(new Rect(cx, r.y + 3 * s, lw, 16 * s), costLabel, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            cx += lw;
            for (int i = 0; i < b.Texts.Length; i++) cx = VillageGui.ChipBox(cx, r.y + 3 * s, 16 * s, b.Icons[i], b.Texts[i], b.Enough[i]);
            return VillageGui.Button(new Rect(bx, r.y + 21 * s, bw, 18 * s), T("build", "짓기"), b.Can);
        }

        private LabiRow DrawLabiList(Rect r)
        {
            float s = VillageGui.S;
            if (pickTitle == null) return null;
            StageGui.Section(r, pickTitle, UiSkin.Accent);
            VillageGui.Label(new Rect(r.x + 10 * s, r.y + 9 * s, r.width - 20 * s, 18 * s), labi.Count > 0 ? pickHint : null, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            float y = r.y + 30 * s;
            if (labi.Count == 0) { VillageGui.Wrapped(new Rect(r.x + 10 * s, y, r.width - 20 * s, 60 * s), noneText, VillageGui.Dim); return null; }
            LabiRow hit = null;
            foreach (var l in labi)
            {
                var c = new Rect(r.x + 6 * s, y, r.width - 12 * s, LabiH * s);
                VillageGui.Card(c, l.Here);
                var tint = l.Can ? Color.white : new Color(1, 1, 1, 0.45f);
                PictureCache.DrawFit(new Rect(c.x + 7 * s, c.y + 4 * s, 46 * s, 36 * s), PictureCache.Get(l.Path), tint);
                float x = c.x + 58 * s;
                VillageGui.Label(new Rect(x, c.y + 4 * s, 110 * s, 18 * s), l.Name, VillageGui.BodySize, TextAnchor.MiddleLeft, true, l.Can ? VillageGui.Ink : VillageGui.Dim);
                VillageGui.Label(new Rect(x, c.y + 4 * s, c.xMax - 8 * s - x, 18 * s), l.Skill, VillageGui.BodySize, TextAnchor.MiddleRight, false, l.Stars >= 2 ? VillageGui.Good : VillageGui.Dim);
                VillageGui.Label(new Rect(x, c.y + 21 * s, c.xMax - 8 * s - x, 18 * s), l.Note, VillageGui.BodySize, TextAnchor.MiddleLeft, false, l.Here ? VillageGui.Gold : VillageGui.Dim);
                if (l.Can && GUI.Button(c, GUIContent.none, GUIStyle.none)) hit = l;
                y += (LabiH + Gap) * s;
            }
            if (othersText != null) VillageGui.Label(new Rect(r.x + 10 * s, y, r.width - 20 * s, 18 * s), othersText, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            return hit;
        }

        private void Assign(LabiRow l)
        {
            var save = ctx.Save;
            var st = RanchWorkRules.StationOf(save, (StationKind)picked);
            bool ok = RanchWorkRules.Assign(save, st, l.Here ? 0 : l.Id);
            AudioService.PlaySfx(ok ? SoundKeys.UiToggle : SoundKeys.UiError);
            if (!ok) return;
            WorkNow(save);
            version++;
            ctx.Commit(true);
        }

        private void Build(StationKind k)
        {
            bool ok = RanchWorkRules.Build(ctx.Save, k) == RanchWorkRules.BuildResult.Ok;
            AudioService.PlaySfx(ok ? SoundKeys.UiToggle : SoundKeys.UiError);
            if (!ok) return;
            picked = (int)k;
            version++;
            ctx.Commit(true);
        }
    }
}
