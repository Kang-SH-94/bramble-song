// 역할: 목동 레벨 창(화면 전체). 다음에 열리는 곳이 배경을 채우고, 가운데 레벨 길에 열리는 것이 그림으로 이어진다. 오른쪽 위는 지금 레벨, 아래는 경험치 얻는 곳.
// 붙이는 곳: 없음 (위 레벨 칸 ShepherdLevelHud를 누르면 UiRoot에 띄운다). 떠 있는 동안 게임이 멈춘다.
// 왜: 레벨이 서식지·악기를 여는 기준인데 글 표 두 개뿐이라 무엇이 기다리는지 와닿지 않았다(사용자 지적, 승인된 시안 mockups/shepherd-level 2번).
// 배치는 ShepherdLevelLayout, 길 규칙은 ShepherdLevelPath. 글은 Refresh와 자리를 옮길 때만 만든다.
using System.Collections.Generic;
using BrambleSong.Art;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.UI;
using BrambleSong.Village;
using UnityEngine;

namespace BrambleSong
{
    public sealed class ShepherdLevelScreen : MenuScreen
    {
        // 서식지마다 배경에 까는 조각: 두 배로 구운 바닥 넷 중 그곳다운 것이 잘 보이는 한 장(HabitatId 순서). 넷을 다 읽지 않아 메모리를 아낀다.
        // 샘가는 물길이 위아래 조각 사이를 지나가 한 장으로는 물이 안 보인다: 윗조각을 이어 그린다(SpringUp = 화면에서 윗조각이 차지하는 몫).
        private static readonly string[] BackPaths = { "NewArt/glade_bg_z0_2x_t2", "NewArt/spring_bg_z0_2x_t0", "NewArt/swamp_bg_z0_2x_t0", "NewArt/cave_bg_z0_2x_t1" };
        private const string SpringUpper = "NewArt/spring_bg_z0_2x_t2";
        private const float SpringUp = 0.6f;
        private static readonly string[] PlacePaths = { "Level/place_glade", "Level/place_spring", "Level/place_swamp", "Level/place_cave" };
        private static readonly string[] PlaceDescs = { "habitat.glade.desc", "habitat.spring.desc", "habitat.swamp.desc", "habitat.cave.desc" };
        private const string SlotPath = "Cabin/item_slot", LockPath = "Cabin/icon_lock", CheckPath = "Level/check";
        private const string UnmetFirst = "Level/unmet_first", UnmetFierce = "Level/unmet_fierce";
        private const string StageIcon = "building.stage.lv1";
        // 도움말 아이콘 묶음(512×256, 위에서부터 잰 자리)의 음표
        private static readonly Rect NoteUv = new Rect(3f / 512, 1f - 96f / 256, 56f / 512, 96f / 256);

        // 바닥 그림 위 글과 그림이 읽히게 가장자리와 아래를 어둡게 하는 색(숲 그늘). 글 칸을 따로 깔지 않으려고 배경 쪽을 낮춘다.
        private static readonly Color ShadeColor = new Color32(12, 22, 20, 255);
        private static readonly Color LockedTint = new Color(0.72f, 0.72f, 0.76f, 1f), LockedArt = new Color(1f, 1f, 1f, 0.42f);

        private readonly List<LevelStep> steps = new List<LevelStep>();
        private string[] chips = new string[0];
        private readonly string[] srcNames = new string[ShepherdLevelLayout.SourceCount], srcValues = new string[ShepherdLevelLayout.SourceCount], srcTags = new string[ShepherdLevelLayout.SourceCount];
        private string title, levelText, toText, leftText, incomeText, incomeValue, roadEnd, keyBack, leaveText;
        private string whenText, nameText, detailText;
        private string friendPath, fiercePath;
        private int level, next = -1, outfit;
        private float barFill, walked;
        private Texture2D back, backUpper, shade;
        private ShepherdLevelLayout layout;
        private int layoutW, layoutH, layoutAt = -1;

        public override PauseReason PausesFor { get { return PauseReason.Tutorial; } }
        public override int ItemCount { get { return steps.Count; } }
        // 자리를 고르면 위 설명과 배경이 바뀐다: 지나가는 마우스에 바뀌지 않게 눌러야 고른다
        protected override bool HoverSelects { get { return false; } }

        private ShepherdLevelLayout Layout
        {
            get
            {
                int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
                if (layout == null || layoutW != w || layoutH != h || layoutAt != Selected)
                    layout = ShepherdLevelLayout.For(layoutW = w, layoutH = h, steps.Count, next, layoutAt = Selected);
                return layout;
            }
        }

        public override UiRect ItemRect(int index) { return Layout.Node(index, next); }

        private UiRect LeaveRect
        {
            get
            {
                int kw = GladeGui.KeyWidth(keyBack, leaveText);
                return new UiRect(MenuDraw.LogicalWidth - 13 - kw, MenuDraw.LogicalHeight - 30, kw - 7, MenuLayout.FooterHeight + 6);
            }
        }

        public override void OnOpen()
        {
            base.OnOpen();
            Cursor.Set(next >= 0 ? next : steps.Count - 1); // 열면 늘 다음에 열리는 것부터 보인다
            Describe();
        }

        public override void OnClose()
        {
            back = backUpper = null;
            if (shade != null) Object.Destroy(shade);
            shade = null;
            PictureCache.ReleaseAll();
            OutfitIllust.Drop();
        }

        public override void Refresh()
        {
            var save = GameRoot.Instance != null ? GameRoot.Instance.Save : null;
            int exp = save != null ? save.ShepherdExp : 0, inLevel, need;
            level = ShepherdLevelRules.LevelOfExp(exp);
            ShepherdLevelRules.Progress(exp, out inLevel, out need);
            ShepherdLevelPath.Build(ShepherdLevelRules.Table, steps);
            next = ShepherdLevelPath.NextIndex(steps, level);
            walked = ShepherdLevelPath.Walked(steps, level, inLevel, need);
            barFill = need > 0 ? Mathf.Clamp01((float)inLevel / need) : 1f;
            layout = null;

            title = Loc.Get("level.window.title");
            levelText = Loc.Format("level.window.level", level);
            toText = need > 0 ? Loc.Format("level.window.to_level", level + 1) : Loc.Get("level.window.max");
            leftText = need > 0 ? (need - inLevel).ToString() : null;
            incomeText = Loc.Get("level.window.income");
            incomeValue = Loc.Format("level.window.income_value", ShepherdLevelRules.IncomePercentPerLevel);
            roadEnd = Loc.Get("level.window.road_end");
            keyBack = "Esc";
            leaveText = Loc.Get("cabin.leave");
            chips = new string[steps.Count];
            for (int i = 0; i < chips.Length; i++) chips[i] = Loc.Format("level.window.level", steps[i].Level);

            Source(0, "level.src.tame", Loc.Format("level.src.tame_value", ShepherdLevelRules.TameExpOfGrade(1), ShepherdLevelRules.TameExpOfGrade(ShepherdLevelRules.MaxGrade)), null); // 등급 표의 처음~끝(★1~★6)
            Source(1, "level.src.first", Loc.Format("level.src.first_value", ShepherdLevelRules.FirstFriendMultiplier), null);
            Source(2, "level.src.fierce", Plus(ShepherdLevelRules.FierceCalmExp), null);
            Source(3, "level.src.concert", Plus(ShepherdLevelRules.ConcertExp), ShepherdLevelPath.ConcertLeftToday(save) ? Loc.Get("level.window.today") : null);
            int open = save != null ? save.Requests.Count : 0;
            Source(4, "level.src.request", Plus(ShepherdLevelRules.RequestExp), open > 0 ? Loc.Format("level.window.left", open) : null);
            Source(5, "level.src.stone", Plus(ShepherdLevelRules.StoneExp), null);

            string friend = ShepherdLevelPath.Friend(save), fierce = ShepherdLevelPath.FierceFriend(save);
            friendPath = friend != null ? "RabiPoses/" + friend + "/happy" : UnmetFirst;
            fiercePath = fierce != null ? LabiPickerScreen.FrontPath(fierce) : UnmetFierce;
            outfit = save != null && OutfitSetRules.Enabled && NewArtRules.ShepherdEnabled ? (int)OutfitSetRules.Worn(save) : 0;
            Describe();
        }

        private static string Plus(int exp) { return Loc.Format("level.src.concert_value", exp); }

        private void Source(int i, string key, string value, string tag)
        {
            srcNames[i] = Loc.Get(key);
            srcValues[i] = value;
            srcTags[i] = tag;
        }

        // 고른 자리의 글. 자리를 옮길 때만 다시 만든다.
        private void Describe()
        {
            if (Selected < 0 || Selected >= steps.Count) return;
            var s = steps[Selected];
            whenText = Loc.Format(s.Level <= level ? "level.window.done_at" : Selected == next ? "level.window.next_at" : "level.window.later_at", s.Level);
            HabitatId place;
            bool isPlace = ShepherdLevelPath.IsPlace(s.Main, out place);
            nameText = isPlace ? HintText.HabitatName(place) : ShepherdLevelHud.UnlockName(s.Main);
            if (s.HasExtra) detailText = ShepherdLevelHud.UnlockName(s.Extra);
            else if (isPlace) detailText = Loc.Get(PlaceDescs[(int)place]);
            else detailText = Loc.Get(GradeOf(s.Main) > 0 ? "level.window.grade_desc" : "level.window.slot_desc");
        }

        private static int GradeOf(LevelUnlock u) { return u == LevelUnlock.Grade2 ? 2 : u == LevelUnlock.Grade3 ? 3 : 0; }

        // ---------- 입력 ----------

        protected override void OnCursorMoved() { Describe(); }

        protected override void Step(int index, int direction) { Pick(index + direction); }

        private void Pick(int index)
        {
            if (index < 0 || index >= steps.Count || index == Selected) return; // 길이라 끝에서 반대쪽으로 돌지 않는다
            Cursor.Set(index);
            UiAudio.Play(UiSfx.Move);
            Describe();
        }

        protected override void Activate(int index) { Back(); }

        protected override void OnMouseClick(int index, Vector2 logical)
        {
            UiAudio.Play(UiSfx.Move);
            Describe();
        }

        protected override bool OnMouseClickOutside(Vector2 p)
        {
            var l = Layout;
            if (LeaveRect.Contains(p.x, p.y)) { Back(); return true; }
            if (!l.Pages) return false;
            if (l.ArrowLeft.Contains(p.x, p.y)) { Pick(Selected - 1); return true; }
            if (l.ArrowRight.Contains(p.x, p.y)) { Pick(Selected + 1); return true; }
            return false;
        }

        // ---------- 그리기 ----------

        public override void Draw()
        {
            if (steps.Count == 0) return;
            var l = Layout;
            DrawBack();
            GladeGui.Sign(l.SignX, l.SignY, title);
            DrawPicked(l);
            DrawFrame(l);
            DrawPath(l);
            for (int i = 0; i < ShepherdLevelLayout.SourceCount; i++) DrawSource(l.Sources[i], i);
            var leave = LeaveRect;
            GladeGui.Key(leave.X, leave.Y + 3, keyBack, leaveText);
        }

        private void DrawBack()
        {
            MenuDraw.Backdrop(ShadeColor);
            HudZones.NewLayer(); // 배경 위는 새 겹이라 아래 깔린 마을 화면과 겹침을 따지지 않는다
            if (Event.current.type != EventType.Repaint) return;
            var place = steps[Selected].Place;
            var tex = PictureCache.Get(BackPaths[(int)place]);
            var upper = place == HabitatId.Spring ? PictureCache.Get(SpringUpper) : null;
            // 새 그림을 다 읽을 때까지는 앞 배경을 그대로 둔다(번쩍이거나 반만 보이지 않게)
            if (tex != null && (upper != null || place != HabitatId.Spring)) { back = tex; backUpper = upper; }
            var full = new Rect(0, 0, Screen.width, Screen.height);
            if (backUpper == null) PictureCache.DrawCover(full, back, Color.white);
            else
            {
                // 두 조각에 걸친 16:9 한 칸을 화면에 꽉 차게
                float w = Mathf.Max(full.width, full.height * 16f / 9f), h = w * 9f / 16f, x = (full.width - w) / 2, y = (full.height - h) / 2;
                float cut = Mathf.Round(h * SpringUp); // 이음매가 픽셀 사이에 걸쳐 줄이 보이지 않게
                GUI.DrawTextureWithTexCoords(new Rect(x, y, w, cut), backUpper, new Rect(0, 0, 1, SpringUp));
                GUI.DrawTextureWithTexCoords(new Rect(x, y + cut, w, h - cut), back, new Rect(0, SpringUp, 1, 1 - SpringUp));
            }
            if (shade == null) shade = MakeShade();
            GUI.DrawTexture(full, shade);
        }

        // 가장자리로 갈수록, 아래로 갈수록 어두워지는 작은 그림 한 장. 크게 늘려 그려도 매끈해서 64×36이면 넉넉하다.
        private static Texture2D MakeShade()
        {
            const int W = 64, H = 36;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float fx = (x + 0.5f) / W, down = 1f - (y + 0.5f) / H; // 텍스처는 아래 줄이 먼저다
                    float dx = (fx - 0.42f) / 0.7f, dy = (down - 0.42f) / 0.7f;
                    float edge = 0.5f * Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - 0.3f) / 0.7f);
                    float foot = 0.88f * Mathf.Clamp01((down - 0.52f) / 0.28f);
                    float a = 1f - (1f - edge) * (1f - foot) * 0.88f; // 0.88: 전체를 조금 눌러 글이 바닥 무늬보다 먼저 보이게
                    var c = (Color32)ShadeColor;
                    c.a = (byte)(a * 255f);
                    px[y * W + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        // 왼쪽 위: 고른 자리에서 열리는 것
        private void DrawPicked(ShepherdLevelLayout l)
        {
            var s = steps[Selected];
            Shadowed(l.When, whenText, 20, UiSkin.AccentOnDark, TextAnchor.MiddleLeft);
            Shadowed(l.Name, nameText, 50, UiSkin.TextOnDark, TextAnchor.MiddleLeft);
            HabitatId place;
            if (!s.HasExtra && ShepherdLevelPath.IsPlace(s.Main, out place))
            {
                Shadowed(l.DetailWide, detailText, 18, UiSkin.TextOnDark, TextAnchor.MiddleLeft);
                return;
            }
            var m = l.Medal;
            Medal(m.X + m.W / 2, m.Y + m.H / 2, m.W, s.HasExtra ? s.Extra : s.Main, false, UiSkin.RoleGold, Selected == next);
            Shadowed(l.Detail, detailText, 18, UiSkin.TextOnDark, TextAnchor.MiddleLeft);
        }

        // 오른쪽 위: 목동과 지금 레벨
        private void DrawFrame(ShepherdLevelLayout l)
        {
            GladeGui.Frame(l.Frame);
            float s = MenuDraw.Scale;
            var tex = OutfitIllust.Get(ShepherdArt.Base == ShepherdLookRules.FemaleBase, outfit);
            if (tex != null && Event.current.type == EventType.Repaint)
            {
                // 무릎까지만: 칸 너비에 맞추고 아래쪽은 액자 밖으로 잘린다
                var p = MenuDraw.ToScreen(l.Portrait);
                float shown = Mathf.Min(1f, p.height * tex.width / (p.width * tex.height));
                GUI.DrawTextureWithTexCoords(p, tex, new Rect(0f, 1f - shown, 1f, shown));
            }
            GladeGui.Big(l.Level, levelText, 34, UiSkin.Accent);

            var bar = MenuDraw.ToScreen(l.Bar);
            float r = bar.height / 2;
            UiSkin.Round(bar, r, UiSkin.WoodDark);
            var fill = new Rect(bar.x + 2 * s, bar.y + 2 * s, (bar.width - 4 * s) * barFill, bar.height - 4 * s);
            if (fill.width >= 2 * s) UiSkin.Round(fill, Mathf.Min(fill.height, fill.width) / 2, UiSkin.AccentFill);

            GladeGui.Fit(new UiRect(l.ToNext.X, l.ToNext.Y, leftText != null ? 120 : l.ToNext.W, l.ToNext.H), toText, UiSkin.Text, TextAnchor.MiddleLeft);
            if (leftText != null)
            {
                int tw = Mathf.Min(120, Mathf.CeilToInt(Hud.TextWidth(toText, MenuDraw.Style(1, TextAnchor.MiddleLeft)) / s)) + 7;
                GladeGui.Big(new UiRect(l.ToNext.X + tw, l.ToNext.Y, l.ToNext.W - tw, l.ToNext.H), leftText, 20, UiSkin.Warn);
            }
            VillageGui.Icon(MenuDraw.ToScreen(l.Coin), VillageGui.CoinIcon);
            GladeGui.Fit(l.Income, incomeText, UiSkin.Text, TextAnchor.MiddleLeft);
            GladeGui.Big(l.IncomeValue, incomeValue, 16, UiSkin.Good);
        }

        // 가운데: 레벨 길
        private void DrawPath(ShepherdLevelLayout l)
        {
            float s = MenuDraw.Scale;
            int n = steps.Count, w = MenuDraw.LogicalWidth;
            if (Event.current.type == EventType.Repaint)
            {
                int from = Mathf.Min((int)walked, n - 1), to = Mathf.Min(from + 1, n - 1);
                float gold = Mathf.Lerp(l.NodeX[from], l.NodeX[to], walked - from);
                var a = MenuDraw.ToScreen(new UiRect(l.NodeX[0], l.PathY, 1, 1));
                UiSkin.Fill(new Rect(a.x, a.y - 3 * s, (gold - l.NodeX[0]) * s, 6 * s), UiSkin.AccentFill);
                for (float x = Mathf.Max(gold + 8, 0); x < Mathf.Min(l.Tail.X - 6, w); x += 11)
                    Dot(new Rect(a.x + (x - l.NodeX[0] - 2) * s, a.y - 2 * s, 4 * s, 4 * s), UiSkin.Line);
            }
            for (int i = 0; i < n; i++)
            {
                if (l.NodeX[i] < -60 || l.NodeX[i] > w + 60) continue; // 넘겨 봐야 보이는 자리
                DrawNode(l, i);
            }
            Shadowed(l.Tail, roadEnd, 15, UiSkin.TextOnDark, TextAnchor.MiddleCenter);
            if (!l.Pages) return;
            if (Selected > 0) GladeGui.Arrow(l.ArrowLeft, false);
            if (Selected < n - 1) GladeGui.Arrow(l.ArrowRight, true);
        }

        private void DrawNode(ShepherdLevelLayout l, int i)
        {
            var st = steps[i];
            bool done = st.Level <= level, isNext = i == next, locked = !done && !isNext;
            int d = ShepherdLevelLayout.SizeOf(i, next), cx = l.NodeX[i], cy = l.PathY;
            if (i == Selected && !isNext) Dot(Disc(cx, cy, d + 9), UiSkin.TextOnDark); // 고른 자리: 밝은 테를 한 겹 더
            Medal(cx, cy, d, st.Main, locked, isNext ? UiSkin.RoleGold : UiSkin.WoodLight, isNext);
            if (st.HasExtra)
            {
                int e = isNext ? ShepherdLevelLayout.ExtraSize : 30;
                Medal(cx + d / 2, cy + d / 3, e, st.Extra, locked, isNext ? UiSkin.RoleGold : UiSkin.WoodLight, false);
            }
            if (done) PictureCache.DrawFit(Disc(cx + d / 3 + 1, cy - d / 2 + 5, 20), PictureCache.Get(CheckPath), Color.white);
            else if (locked)
            {
                Dot(Disc(cx + d / 3 + 1, cy - d / 2 + 5, 21), UiSkin.RoleLockEdge);
                Dot(Disc(cx + d / 3 + 1, cy - d / 2 + 5, 19), UiSkin.PanelFill);
                PictureCache.DrawFit(Disc(cx + d / 3 + 1, cy - d / 2 + 5, 13), PictureCache.Get(LockPath), Color.white);
            }
            var chip = l.Chip(i, next);
            Pill(chip, isNext ? UiSkin.Selected : locked ? UiSkin.RoleLock : UiSkin.PanelFill);
            GladeGui.Big(new UiRect(chip.X + 3, chip.Y, chip.W - 6, chip.H), chips[i], 14, locked ? UiSkin.RoleLockText : UiSkin.Text, TextAnchor.MiddleCenter);
        }

        /// <summary>둥근 그림판 하나: 장소는 풍경, 동료 칸·악기는 크림 판 위 그림. glow면 금빛이 번진다.</summary>
        private static void Medal(int cx, int cy, int d, LevelUnlock u, bool locked, Color ring, bool glow)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (glow) ResultFx.Glow(Disc(cx, cy, d * 9 / 5), UiSkin.RoleGold, 2.2f);
            int edge = d >= ShepherdLevelLayout.NextSize ? 4 : 3;
            Dot(Disc(cx, cy, d), locked ? UiSkin.RoleLockEdge : ring);
            var inner = Disc(cx, cy, d - 2 * edge);
            HabitatId place;
            if (ShepherdLevelPath.IsPlace(u, out place))
            {
                UiSkin.RoundPicture(inner, inner.width / 2, PictureCache.Get(PlacePaths[(int)place]), locked ? LockedTint : Color.white);
                return;
            }
            Dot(inner, locked ? UiSkin.RoleLock : UiSkin.PanelFill);
            int grade = GradeOf(u);
            if (grade == 0)
            {
                PictureCache.DrawFit(Disc(cx, cy, d * 64 / 100), PictureCache.Get(SlotPath), locked ? LockedArt : Color.white);
                return;
            }
            UiParts.Icon(UiPart.Flute, Disc(cx, cy - d / 14, d * 66 / 100), locked);
            // 악기 단계: 점 셋 가운데 채운 수
            float s = MenuDraw.Scale, dot = d * 0.13f * s, y = inner.yMax - dot * 1.35f;
            for (int i = 0; i < 3; i++)
            {
                float x = inner.center.x + (i - 1) * dot * 1.3f - dot / 2;
                Dot(new Rect(x, y, dot, dot), UiSkin.WoodDark);
                Dot(new Rect(x + 0.8f * s, y + 0.8f * s, dot - 1.6f * s, dot - 1.6f * s), i >= grade ? UiSkin.PanelFill : locked ? UiSkin.RoleLockEdge : UiSkin.AccentFill);
            }
        }

        // 아래: 경험치 얻는 곳 하나(그림, 이름, 숫자). 오늘 아직 할 수 있는 것에는 금빛 표가 붙는다.
        private void DrawSource(UiRect r, int i)
        {
            var box = MenuDraw.ToScreen(new UiRect(r.X + r.W / 2 - 34, r.Y, 68, 46));
            switch (i)
            {
                case 0: PictureCache.DrawFit(box, PictureCache.Get(friendPath, UnmetFirst), Color.white); break;
                case 1: PictureCache.DrawFit(box, PictureCache.Get(UnmetFirst), Color.white); break;
                case 2: PictureCache.DrawFit(box, PictureCache.Get(fiercePath, UnmetFierce), Color.white); break;
                case 3: DrawStage(box); break;
                case 4: UiParts.Icon(UiPart.Letter, box); break;
                default: DrawNote(box); break;
            }
            Shadowed(new UiRect(r.X + 2, r.Y + 47, r.W - 4, 17), srcNames[i], 0, UiSkin.TextOnDark, TextAnchor.MiddleCenter);
            Shadowed(new UiRect(r.X + 2, r.Y + 63, r.W - 4, 21), srcValues[i], 16, UiSkin.AccentOnDark, TextAnchor.MiddleCenter);
            if (srcTags[i] == null) return;
            int tw = Mathf.Min(r.W - 8, Mathf.CeilToInt(Hud.TextWidth(srcTags[i], GladeGui.Round(srcTags[i], 12, TextAnchor.MiddleCenter)) / MenuDraw.Scale) + 16);
            var tag = new UiRect(r.X + (r.W - tw) / 2, r.Y - 12, tw, 17);
            Pill(tag, UiSkin.Selected);
            GladeGui.Big(new UiRect(tag.X + 4, tag.Y, tag.W - 8, tag.H), srcTags[i], 12, UiSkin.Text, TextAnchor.MiddleCenter);
        }

        // 무대는 매끈한 그림이라 칸에 꽉 차게 그린다(VillageGui.Icon은 정수배로만 키워 화면 크기에 따라 절반으로 작아졌다).
        private static void DrawStage(Rect box)
        {
            var sp = SpriteRegistry.Get(StageIcon);
            if (sp == null || sp.texture == null || Event.current.type != EventType.Repaint) return;
            var tr = sp.textureRect;
            float k = Mathf.Min(box.width / tr.width, box.height / tr.height), w = tr.width * k, h = tr.height * k;
            var tex = sp.texture;
            GUI.DrawTextureWithTexCoords(new Rect(box.center.x - w / 2, box.yMax - h, w, h), tex, new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height));
        }

        private static void DrawNote(Rect box)
        {
            var tex = PictureCache.Get(HelpArtTable.IconFile);
            if (tex == null || Event.current.type != EventType.Repaint) return;
            float w = box.height * NoteUv.width * tex.width / (NoteUv.height * tex.height);
            GUI.DrawTextureWithTexCoords(new Rect(box.center.x - w / 2, box.y, w, box.height), tex, NoteUv);
        }

        // 꽉 찬 원. 크게 그려도 테가 매끈하게 둥근 모서리 그리기를 쓴다.
        private static void Dot(Rect r, Color c) { UiSkin.Round(r, r.width / 2, c); }

        private static Rect Disc(int cx, int cy, int d)
        {
            var c = MenuDraw.ToScreen(new UiRect(cx, cy, 1, 1));
            float size = d * MenuDraw.Scale;
            return new Rect(c.x - size / 2, c.y - size / 2, size, size);
        }

        private static void Pill(UiRect r, Color fill)
        {
            var sr = MenuDraw.ToScreen(r);
            float s = MenuDraw.Scale;
            UiSkin.Round(sr, 7 * s, UiSkin.WoodLight);
            UiSkin.Round(new Rect(sr.x + s, sr.y + s, sr.width - 2 * s, sr.height - 2 * s), 6 * s, fill);
        }

        /// <summary>그림 위에 바로 쓰는 글: 얇은 어두운 테를 둘러 바닥 무늬에 묻히지 않게. 칸보다 길면 글씨를 줄인다. size 0 = 본문 글꼴.</summary>
        private static void Shadowed(UiRect r, string text, int size, Color color, TextAnchor anchor)
        {
            if (string.IsNullOrEmpty(text) || Event.current.type != EventType.Repaint) return;
            var sr = MenuDraw.ToScreen(r);
            if (size == 0)
            {
                GladeGui.Fit(new UiRect(r.X, r.Y + 1, r.W, r.H), text, UiSkin.Outline, anchor);
                GladeGui.Fit(r, text, color, anchor);
                return;
            }
            var st = GladeGui.Round(text, size, anchor);
            while (size > 10 && Hud.TextWidth(text, st) > sr.width) st = GladeGui.Round(text, --size, anchor);
            UiSkin.OutlinedLabel(sr, text, st, color, MenuDraw.Scale * 0.35f);
        }
    }
}
