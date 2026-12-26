// 역할: 무대에 세울 라비 고르기 창. 위에 무대 자리, 아래에 라비 그림 카드, 오른쪽에 "세우면 생기는·사라지는 궁합"을 보여 준다.
// 붙이는 곳: 없음. 무대 창(StagePanel)은 무대 자리를 누르면, 공연 테스트(BandTestScreen)는 편성의 자리를 누르면 UiRoot.Push로 띄운다.
// 왜 창을 따로 여나: 라비가 100종까지 늘 예정이라 무대 창 아래에 늘어놓으면 곡과 같은 문제가 생긴다(사용자 결정).
using System;
using System.Collections.Generic;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.Village;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.UI
{
    public sealed class LabiPickerScreen : FinderScreen
    {
        private const int ZoneSeat = ZoneCustom, ZonePut = ZoneCustom + 1, ZoneDone = ZoneCustom + 2;
        private const int OrderRanch = 0, OrderName = 1, Orders = 2;

        private readonly SaveData save;
        private readonly BandSongId song;
        private readonly Action changed; // 자리가 바뀔 때마다(저장)
        private int seat;
        private bool placed;

        private readonly List<MonsterInstance> shown = new List<MonsterInstance>();
        private readonly Dictionary<int, string> names = new Dictionary<int, string>();
        private readonly Dictionary<int, string[]> words = new Dictionary<int, string[]>();
        private readonly string[] seatLabels = new string[BandRules.MaxSeats], seatNames = new string[BandRules.MaxSeats];
        private readonly string[] partNames = new string[BandRules.PartCount];
        private readonly List<MonsterInstance> members = new List<MonsterInstance>();
        private readonly List<BandCombo> now = new List<BandCombo>(), after = new List<BandCombo>(), gain = new List<BandCombo>(), lose = new List<BandCombo>();
        private readonly List<string> nowTexts = new List<string>(), gainTexts = new List<string>(), loseTexts = new List<string>();
        private string sideName, sideHome, putLabel, doneLabel, nowTitle, gainTitle, loseTitle, sameText, noCombo, stageTitle, doesText, earnText;

        /// <param name="current">지금 고른 곡("곡과 어울림" 궁합을 재는 데 쓴다).</param>
        public LabiPickerScreen(SaveData save, BandSongId current, int seat, Action changed)
        {
            this.save = save;
            song = current;
            this.seat = seat;
            this.changed = changed;
        }

        protected override int Count { get { return shown.Count; } }
        protected override int Columns { get { return 5; } }
        protected override int CardHeight { get { return 100; } }
        protected override int SideWidth { get { return 316; } }
        protected override int TopHeight { get { return 62; } }
        protected override int OrderCount { get { return Orders; } }

        private int SeatCount { get { return BandRules.SeatCount(save.LevelOf(BuildingId.Stage)); } }

        public override void Refresh()
        {
            BandRules.Normalize(save);
            Title = Loc.Get("find.labi.title");
            Hint = Loc.Get("find.labi.hint");
            doneLabel = Loc.Get("find.labi.done");
            nowTitle = Loc.Get("band.concert.combo");
            gainTitle = Loc.Get("find.labi.gain");
            loseTitle = Loc.Get("find.labi.lose");
            sameText = Loc.Get("find.labi.same");
            noCombo = Loc.Get("find.no_combo");
            stageTitle = Loc.Get("find.labi.stage");
            TabLabels = new string[1 + BandRules.PartCount];
            TabLabels[0] = Loc.Get("find.tab.all");
            for (int p = 0; p < BandRules.PartCount; p++) TabLabels[p + 1] = partNames[p] = StagePanel.PartName((BandPart)p);
            for (int i = 0; i < seatLabels.Length; i++) seatLabels[i] = Loc.Format("find.labi.seat", i + 1);
            names.Clear();
            words.Clear();
            foreach (var m in save.Ranch)
            {
                var spec = MonsterCatalog.Get(m.SpeciesId);
                string name = HintText.MonsterName(m.SpeciesId) + (m.IsVariant ? " ★" : "");
                names[m.Id] = name;
                words[m.Id] = new[] { name, partNames[(int)BandRules.VoiceOf(spec).Part], HomeText(spec) };
            }
            base.Refresh();
        }

        /// <summary>사는 곳 글("숲속 빈터 · 샘가"). 별빛 숲 라비처럼 서식지가 없으면 빈 글.</summary>
        public static string HomeText(MonsterSpec spec)
        {
            if (spec == null || spec.Habitats.Length == 0) return "";
            string s = HintText.HabitatName(spec.Habitats[0]);
            for (int i = 1; i < spec.Habitats.Length; i++) s += " · " + HintText.HabitatName(spec.Habitats[i]);
            return s;
        }

        protected override void Refilter()
        {
            shown.Clear();
            foreach (var m in save.Ranch)
            {
                if (LabiGrowthRules.IsKid(m)) continue; // 새끼는 다 큰 뒤에 무대에 선다
                if (TabIndex > 0 && (int)PartOf(m) != TabIndex - 1) continue;
                if (SongFinderRules.MatchesAny(words[m.Id], Query)) shown.Add(m);
            }
            if (OrderIndex == OrderName) shown.Sort((a, b) =>
            {
                int c = string.CompareOrdinal(names[a.Id], names[b.Id]);
                return c != 0 ? c : a.Id.CompareTo(b.Id);
            });
            OrderLabel = Loc.Get(OrderIndex == OrderName ? "find.order.name" : "find.order.ranch");
            EmptyText = Loc.Get(save.Ranch.Count == 0 ? "band.ranch.empty" : "find.none");
            if (placed) return;
            placed = true;
            for (int i = 0; i < shown.Count; i++) if (shown[i].Id == save.BandSeats[seat]) Picked = i; // 선 라비가 있으면 그 라비부터
        }

        private static BandPart PartOf(MonsterInstance m) { return BandRules.VoiceOf(MonsterCatalog.Get(m.SpeciesId)).Part; }

        private bool HasLabi { get { return Picked >= 0 && Picked < shown.Count; } }

        protected override void OnPickedChanged()
        {
            for (int i = 0; i < seatNames.Length; i++)
            {
                var s = i < SeatCount && save.BandSeats[i] != 0 ? save.FindMonster(save.BandSeats[i]) : null;
                seatNames[i] = s != null ? names[s.Id] : i < SeatCount ? Loc.Get("band.seat.empty") : null;
            }
            BandRules.Members(save, members);
            BandRules.Combos(members, song, now);
            int coinsNow = ExpectedCoins(now);
            Texts(now, nowTexts);
            gain.Clear();
            lose.Clear();
            if (HasLabi)
            {
                var m = shown[Picked];
                sideName = names[m.Id];
                sideHome = HomeText(MonsterCatalog.Get(m.SpeciesId));
                int at = save.BandSeats.IndexOf(m.Id);
                bool off = at == seat; // 이 자리에 이미 서 있으면 내리기
                LineupRules.MembersWith(save, seat, off ? 0 : m.Id, members);
                BandRules.Combos(members, song, after);
                LineupRules.Only(after, now, gain);
                LineupRules.Only(now, after, lose);
                doesText = Loc.Format("find.labi.does", StageGuideGui.Does(PartOf(m)));
                int more = ExpectedCoins(after) - coinsNow; // 이미 선 라비를 내리거나 바꾸면 줄 수도 있다
                earnText = off ? Loc.Get("find.labi.on_stage") : Loc.Format("find.labi.earn", (more >= 0 ? "+" : "") + more, BandRules.ConcertExp);
                putLabel = off ? Loc.Get("find.labi.off") : Loc.Format(at >= 0 ? "find.labi.move" : "find.labi.put", seat + 1);
            }
            Texts(gain, gainTexts);
            Texts(lose, loseTexts);
        }

        /// <summary>members 편성으로 받을 공연 멜(무대 창에 보이는 값과 같은 셈).</summary>
        private int ExpectedCoins(List<BandCombo> combos)
        {
            return BandRecords.ExpectedCoins(save, members, combos, (BandDifficulty)save.BandDifficultyPick, save.BandModifierPick);
        }

        private static void Texts(List<BandCombo> combos, List<string> result)
        {
            result.Clear();
            foreach (var c in combos) result.Add(StagePanel.ComboName(c) + " +" + Mathf.RoundToInt((float)(BandRules.ComboBonus(c) * 100)) + "%");
        }

        private void SetSeat(int index)
        {
            seat = (index % SeatCount + SeatCount) % SeatCount;
            UiAudio.Play(UiSfx.Move);
            OnPickedChanged();
        }

        /// <summary>Tab은 묶음 대신 자리를 옮긴다: 이 창에서 가장 자주 바꾸는 것이 자리다.</summary>
        protected override void OnTabKey(int direction) { SetSeat(seat + direction); }
        protected override string TabKeyText { get { return "find.key.seat"; } }

        protected override void Confirm()
        {
            if (!HasLabi) { UiAudio.Play(UiSfx.Denied); return; }
            var m = shown[Picked];
            bool off = save.BandSeats[seat] == m.Id;
            BandRules.Seat(save, seat, off ? 0 : m.Id);
            UiAudio.Play(UiSfx.Confirm);
            if (changed != null) changed();
            if (!off) seat = LineupRules.NextEmpty(save, seat); // 이어서 다음 빈 자리를 채울 수 있게
            OnPickedChanged();
        }

        protected override void OnZone(int kind, int index)
        {
            if (kind == ZoneSeat) SetSeat(index);
            else if (kind == ZonePut) Confirm();
            else if (kind == ZoneDone) Back();
        }

        // ---------- 그리기 ----------

        /// <summary>라비 그림: 수채 정면 그림. 루미(색 다른 변종)는 색이 다르니 게임 속 변종 그림을 쓴다.</summary>
        public static void DrawLabi(UiRect r, string species, bool variant)
        {
            var sr = MenuDraw.ToScreen(r);
            if (variant) { VillageGui.Icon(sr, Paths(species)[3], 2); return; }
            var p = Paths(species);
            PictureCache.DrawFit(sr, PictureCache.Get(p[0], p[1]), Color.white);
        }

        public static string FrontPath(string species) { return Paths(species)[0]; }
        public static string AlertPath(string species) { return Paths(species)[1]; }
        public static string VariantIcon(string species) { return Paths(species)[3]; }
        public static string SingPath(string species) { return Paths(species)[2]; }

        public static string HappyPath(string species) { return Paths(species)[4]; }

        // 그림 자리 글은 종마다 한 번만 만든다(그릴 때마다 글을 합치지 않게).
        [NoAutoStaticsCleanup] // 글만 들고 있는 표라 빠른 Play에서 남아도 된다
        private static readonly Dictionary<string, string[]> paths = new Dictionary<string, string[]>();

        private static string[] Paths(string species)
        {
            string[] p;
            if (!paths.TryGetValue(species, out p)) paths[species] = p = new[] { "RabiPoses/" + species + "/front", "RabiPoses/" + species + "/alert", "RabiPoses/" + species + "/sing", "monster." + species + ".variant.idle.0", "RabiPoses/" + species + "/happy" };
            return p;
        }

        protected override void DrawTop(UiRect r)
        {
            const int gap = 6;
            int w = (r.W - gap * (BandRules.MaxSeats - 1)) / BandRules.MaxSeats;
            for (int i = 0; i < BandRules.MaxSeats; i++)
            {
                var c = new UiRect(r.X + i * (w + gap), r.Y, w, r.H);
                if (i >= SeatCount)
                {
                    StageGui.Card(MenuDraw.ToScreen(c), UiSkin.RoleLock, UiSkin.RoleLockEdge);
                    var l = MenuDraw.ToScreen(c);
                    StageGui.Lock(Mathf.Round(l.center.x - 6 * MenuDraw.Scale), Mathf.Round(l.center.y - 7 * MenuDraw.Scale), 2, UiSkin.RoleLockText);
                    continue;
                }
                GladeGui.Paper(c, i == seat);
                AddZone(c, ZoneSeat, i);
                var m = save.BandSeats[i] != 0 ? save.FindMonster(save.BandSeats[i]) : null;
                Line(new UiRect(c.X + 4, c.Y + 2, c.W - 8, 16), seatLabels[i], i == seat ? UiSkin.Accent : UiSkin.Dim);
                if (m != null) DrawLabi(new UiRect(c.X + 4, c.Y + 18, c.W - 8, 26), m.SpeciesId, m.IsVariant);
                Line(new UiRect(c.X + 2, c.Bottom - 18, c.W - 4, 16), seatNames[i], m != null ? UiSkin.Text : UiSkin.Dim);
            }
        }

        protected override void DrawCard(UiRect r, int index, bool picked)
        {
            var m = shown[index];
            int part = (int)PartOf(m);
            GladeGui.Paper(r, picked);
            var pic = GladeGui.Mount(CardPicture(r));
            Portrait(pic, m, part, false);
            Line(new UiRect(r.X + 6, r.Bottom - 38, r.W - 12, 16), names[m.Id], UiSkin.Text);
            Pill(r.X + r.W / 2, r.Bottom - 20, partNames[part], UiSkin.PartColors[part]);
            int at = save.BandSeats.IndexOf(m.Id);
            if (at < 0) return;
            var badge = new UiRect(pic.X + 3, pic.Y + 3, TextWidth(seatLabels[at]) + 8, 16);
            MenuDraw.Fill(badge, UiSkin.RoleGold);
            Line(badge, seatLabels[at], UiSkin.RoleGoldInk);
        }

        /// <summary>사는 곳 풍경 앞의 라비. 루미(색 다른 변종)는 게임 속 변종 그림이라 파트 색 바탕에 둔다.</summary>
        private static void Portrait(UiRect r, MonsterInstance m, int part, bool sing)
        {
            if (!m.IsVariant) { GladeGui.LabiScene(r, m.SpeciesId, sing); return; }
            MenuDraw.Fill(r, UiSkin.Lighten(UiSkin.PartColors[part], 0.6f));
            DrawLabi(r, m.SpeciesId, true);
        }

        /// <summary>가운데를 맞춘 색 이름표.</summary>
        private void Pill(int centerX, int y, string text, Color color)
        {
            var p = MenuDraw.ToScreen(new UiRect(centerX - (TextWidth(text) + 9) / 2, y, 4, 4));
            StageGui.Pill(p.x, p.y, text, color);
        }

        protected override void DrawSide(UiRect r)
        {
            int x = r.X, w = r.W, y = r.Y;
            var done = new UiRect(x, r.Bottom - 24, w, 24);
            ZoneButton(done, doneLabel, StageGui.Look.Normal, ZoneDone);
            if (HasLabi)
            {
                var m = shown[Picked];
                int part = (int)PartOf(m);
                // 그림은 아래 글을 다 놓고 남는 높이를 쓴다(보너스 줄이 늘어도 "세우기" 버튼을 덮지 않게).
                int below = 4 + 26 + 19 + 52 + CombosHeight(nowTexts, w) + 72;
                below += gainTexts.Count == 0 && loseTexts.Count == 0 ? 20 : (gainTexts.Count > 0 ? CombosHeight(gainTexts, w) : 0) + (loseTexts.Count > 0 ? CombosHeight(loseTexts, w) : 0);
                int picH = Mathf.Min(110, r.H - below);
                Portrait(GladeGui.Mount(new UiRect(x, y, w, picH)), m, part, true);
                y += picH + 4;
                int tag = TextWidth(partNames[part]) + 9;
                GladeGui.Big(new UiRect(x, y, w - tag - 6, 26), sideName, 20, UiSkin.Text);
                Pill(x + w - tag / 2, y + 6, partNames[part], UiSkin.PartColors[part]);
                y += 26;
                Line(new UiRect(x, y, w, 16), sideHome, UiSkin.Dim, TextAnchor.MiddleLeft);
                y += 19;
                // 왜 세우는지: 이 라비가 무대에서 하는 일과 얻는 것(처음 본 사람은 라비를 왜 고르는지 모르겠다는 지적)
                Line(new UiRect(x, y, w, 16), stageTitle, UiSkin.Accent, TextAnchor.MiddleLeft);
                Line(new UiRect(x, y + 16, w, 16), doesText, UiSkin.Text, TextAnchor.MiddleLeft);
                Line(new UiRect(x, y + 32, w, 16), earnText, UiSkin.Text, TextAnchor.MiddleLeft);
                y += 52;
            }
            y = Combos(x, y, w, nowTitle, nowTexts, UiSkin.Text, noCombo);
            if (!HasLabi) return;
            if (gainTexts.Count == 0 && loseTexts.Count == 0) Line(new UiRect(x, y, w, 16), sameText, UiSkin.Dim, TextAnchor.MiddleLeft);
            if (gainTexts.Count > 0) y = Combos(x, y, w, gainTitle, gainTexts, UiSkin.Good, null);
            if (loseTexts.Count > 0) Combos(x, y, w, loseTitle, loseTexts, UiSkin.Warn, null);
            GoButton(new UiRect(x, done.Y - 46, w, 40), putLabel, false, ZonePut);
        }

        /// <summary>Combos가 쓰는 높이(제목 + 이름 줄 수). 줄 나누는 셈은 Combos와 같다.</summary>
        private int CombosHeight(List<string> texts, int w)
        {
            int lines = 1, tx = 0;
            foreach (var t in texts)
            {
                int tw = TextWidth(t);
                if (tx > 0 && tx + tw > w) { tx = 0; lines++; }
                tx += tw + 10;
            }
            return 16 + 15 * (lines - 1) + 20;
        }

        /// <summary>제목 한 줄 + 궁합 이름들(칸 너비에서 다음 줄로). 다음 줄 y를 돌려준다.</summary>
        private int Combos(int x, int y, int w, string title, List<string> texts, Color color, string none)
        {
            Line(new UiRect(x, y, w, 16), title, UiSkin.Accent, TextAnchor.MiddleLeft);
            y += 16;
            if (texts.Count == 0) { Line(new UiRect(x, y, w, 16), none, UiSkin.Dim, TextAnchor.MiddleLeft); return y + 20; }
            int tx = x;
            foreach (var t in texts)
            {
                int tw = TextWidth(t);
                if (tx > x && tx + tw > x + w) { tx = x; y += 15; }
                Line(new UiRect(tx, y, tw + 2, 16), t, color, TextAnchor.MiddleLeft);
                tx += tw + 10;
            }
            return y + 20;
        }
    }
}
