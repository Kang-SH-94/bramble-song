// 역할: 음악 플레이어 목록 창. 왼쪽은 가진 노래(누르면 바로 틀고 +로 담기), 오른쪽은 내 재생 목록(차례 바꾸기·빼기), 아래는 지금 듣는 노래와 단추.
// 붙이는 곳: 없음 (위쪽 칸의 목록 단추나 키(기본 P)로 TryOpen이 UiRoot에 올린다). 규칙은 MusicPlayerRules, 소리는 MusicPlayer.
// 누르는 자리는 그릴 때 적어 둔 표(zones)로 찾는다: 그린 칸과 눌리는 칸이 어긋날 수 없다(FinderScreen과 같은 방식).
// 글은 목록·곡이 바뀔 때만 만든다(매 프레임 문자열을 만들지 않게).
using System.Collections.Generic;
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.UI;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Village
{
    public sealed class MusicPlayerScreen : MenuScreen
    {
        // 논리 픽셀(960×540 기준) 배치
        private const int W = 800, H = 452, KeyBarH = 30, Pad = 16;
        private const int LeftW = 500, RightW = 256, TopY = 46, GridY = 76, BodyBottom = 374, PlayerH = 56;
        private const int Columns = 2, CardH = 54, Gap = 6, CardRows = 5, RowH = 24, ListRows = 10;
        private const float RepeatDelay = 0.35f, RepeatEvery = 0.09f; // 다른 메뉴(MenuScreen)와 같은 빠르기

        private enum Zone { Tab, AddAll, Clear, Card, Add, Row, Up, Down, Remove, Mode, Previous, Pause, Next, Seek, Off, Close }

        private struct Spot { public UiRect Rect; public Zone Kind; public int Index; }

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int closedFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { closedFrame = -1; }

        private readonly SaveData save;
        private readonly List<Spot> zones = new List<Spot>();
        private readonly List<BandSongId> library = new List<BandSongId>(), cards = new List<BandSongId>(), locked = new List<BandSongId>(), list = new List<BandSongId>();
        private readonly List<string> cardNames = new List<string>(), cardTags = new List<string>(), rowNames = new List<string>(), rowNumbers = new List<string>();
        private readonly GUIContent measure = new GUIContent();
        private int tab, picked, topRow, listTop, heldX, heldY, timeShown = -1;
        private float repeatTimer;
        private bool changed;
        private BandSongId? shown;
        private string title, tabAll, tabHeart, addAll, clear, listTitle, listSum, emptyList, emptyHeart, idle, off, resting;
        private string nowName, timeText, lengthText;
        private readonly string[] modeNames = new string[MusicPlayerRules.ModeCount];
        private string keyTab, keyPlay, keyAdd, keyClose, actMove, actTab, actPlay, actAdd, actClose;

        private MusicPlayerScreen(SaveData save) { this.save = save; }

        /// <summary>창을 연다. 닫은 그 프레임의 같은 키로 다시 열리지 않는다(스크립트 순서는 정해져 있지 않다).</summary>
        public static bool TryOpen(SaveData save)
        {
            var ui = UiRoot.Instance;
            if (!MusicPlayerRules.Enabled || save == null || ui == null || ui.Top != null || MusicPlayer.Instance == null || closedFrame == Time.frameCount) return false;
            UiAudio.Play(UiSfx.Open);
            ui.Push(new MusicPlayerScreen(save));
            return true;
        }

        public override int ItemCount { get { return 0; } } // 칸 옮기기를 여기서 직접 한다(두 줄 카드)
        public override UiRect ItemRect(int index) { return new UiRect(); }
        protected override void Activate(int index) { }

        private static UiRect At(int x, int y, int w, int h)
        {
            return new UiRect((MenuDraw.LogicalWidth - W) / 2 + x, (MenuDraw.LogicalHeight - KeyBarH - H) / 2 + y, w, h);
        }

        public override void OnClose()
        {
            closedFrame = Time.frameCount;
            PictureCache.ReleaseAll(); // 곡 그림 수십 장을 들고 있지 않게. 위쪽 칸은 지금 곡 한 장만 다시 읽는다
            if (changed && GameRoot.Instance != null) GameRoot.Instance.StoreSave();
        }

        // ---------- 글과 목록 ----------

        public override void Refresh()
        {
            title = Loc.Get("player.title");
            tabAll = Loc.Get("player.tab.all");
            tabHeart = Loc.Get("find.tab.favorite");
            addAll = Loc.Get("player.add_all");
            clear = Loc.Get("player.clear");
            listTitle = Loc.Get("player.list");
            emptyList = Loc.Get("player.list.empty");
            emptyHeart = Loc.Get("find.none_group");
            idle = Loc.Get("player.idle");
            off = Loc.Get("player.off");
            resting = Loc.Get("player.resting");
            modeNames[0] = Loc.Get("player.mode.order");
            modeNames[1] = Loc.Get("player.mode.shuffle");
            modeNames[2] = Loc.Get("player.mode.one");
            keyTab = GameInput.KeyLabel(GameInput.TabPrev);
            keyAdd = GameInput.KeyLabel(GameInput.TabNext);
            keyPlay = GameInput.KeyLabel(GameInput.Confirm);
            keyClose = GameInput.KeyLabel(GameInput.Cancel);
            actMove = Loc.Get("find.key.move");
            actTab = Loc.Get("find.key.tab");
            actPlay = Loc.Get("player.key.play");
            actAdd = Loc.Get("player.key.add");
            actClose = Loc.Get("journal.key.close");
            shown = null;
            BuildCards();
            BuildList();
        }

        private void BuildCards()
        {
            MusicPlayerRules.Library(save, Loc.Current, library);
            cards.Clear();
            locked.Clear();
            foreach (var id in library)
                if (tab == 0 || save.BandFavorites.Contains((int)BandSongVersions.BaseOf(id))) cards.Add(id);
            if (tab == 0) MusicPlayerRules.Locked(save, locked);
            cardNames.Clear();
            cardTags.Clear();
            foreach (var id in cards) { cardNames.Add(StagePanel.SongName(id)); cardTags.Add(SongPickerScreen.TagsOf(id)); }
            foreach (var id in locked) { cardNames.Add(StagePanel.SongName(id)); cardTags.Add(Loc.Get("player.locked")); }
            picked = Mathf.Clamp(picked, 0, Mathf.Max(0, cardNames.Count - 1));
            ClampTop();
        }

        private void BuildList()
        {
            MusicPlayerRules.Playlist(save, list);
            rowNames.Clear();
            rowNumbers.Clear();
            for (int i = 0; i < list.Count; i++)
            {
                rowNames.Add(StagePanel.SongName(list[i]));
                rowNumbers.Add((i + 1).ToString());
            }
            int minutes = Mathf.Max(1, Mathf.RoundToInt((float)MusicPlayerRules.TotalSeconds(list) / 60f));
            listSum = list.Count > 0 ? Loc.Format("player.list.sum", list.Count, minutes) : "";
            listTop = Mathf.Clamp(listTop, 0, Mathf.Max(0, list.Count - ListRows));
        }

        private int CardRowCount { get { return (cardNames.Count + Columns - 1) / Columns; } }

        private void ClampTop() { topRow = Mathf.Clamp(topRow, 0, Mathf.Max(0, CardRowCount - CardRows)); }

        // ---------- 하는 일 ----------

        private void SetTab(int i)
        {
            if (tab == i) return;
            tab = i;
            picked = topRow = 0;
            UiAudio.Play(UiSfx.Move);
            BuildCards();
        }

        private void PlayCard(int i)
        {
            if (i >= cards.Count) { UiAudio.Play(UiSfx.Denied); return; }
            MusicPlayer.Instance.Play(cards[i]);
        }

        private void ToggleCard(int i)
        {
            if (i >= cards.Count) { UiAudio.Play(UiSfx.Denied); return; }
            bool added = MusicPlayerRules.Toggle(save, cards[i]);
            ListChanged();
            if (added) listTop = Mathf.Max(0, list.Count - ListRows); // 방금 담은 곡이 보이게
        }

        private void ListChanged()
        {
            changed = true;
            UiAudio.Play(UiSfx.Change);
            BuildList();
        }

        private void Do(Zone kind, int i, float part)
        {
            var player = MusicPlayer.Instance;
            switch (kind)
            {
                case Zone.Tab: SetTab(i); break;
                case Zone.AddAll: MusicPlayerRules.AddAll(save, cards); ListChanged(); break;
                case Zone.Clear: save.PlayerSongs.Clear(); ListChanged(); break;
                case Zone.Card: picked = i; PlayCard(i); break;
                case Zone.Add: picked = i; ToggleCard(i); break;
                case Zone.Row: player.Play(list[i]); break;
                case Zone.Up: MusicPlayerRules.Move(save, list[i], -1); ListChanged(); break;
                case Zone.Down: MusicPlayerRules.Move(save, list[i], 1); ListChanged(); break;
                case Zone.Remove: MusicPlayerRules.Toggle(save, list[i]); ListChanged(); break;
                case Zone.Mode: MusicPlayerHud.SetMode(save, MusicPlayerRules.NextMode(MusicPlayerRules.ModeOf(save))); changed = true; break;
                case Zone.Previous: player.Step(-1); break;
                case Zone.Pause: player.TogglePause(); break;
                case Zone.Next: player.Step(1); break;
                case Zone.Seek: player.Seek(part); break;
                case Zone.Off: player.TurnOff(); UiAudio.Play(UiSfx.Back); break;
                case Zone.Close: Back(); break;
            }
        }

        // ---------- 입력 ----------

        public override void Tick()
        {
            if (PlayInput.Music || GameInput.Cancel.WasPressedThisFrame()) { Back(); return; }
            if (GameInput.TabPrev.WasPressedThisFrame()) { SetTab(1 - tab); return; }
            if (cardNames.Count == 0) return;
            if (GameInput.TabNext.WasPressedThisFrame()) { ToggleCard(picked); return; }
            if (GameInput.Confirm.WasPressedThisFrame()) { PlayCard(picked); return; }
            var nav = GameInput.Navigate.ReadValue<Vector2>();
            int dy = nav.y > 0.5f ? -1 : nav.y < -0.5f ? 1 : 0, dx = nav.x > 0.5f ? 1 : nav.x < -0.5f ? -1 : 0;
            if (dx != heldX || dy != heldY) { heldX = dx; heldY = dy; repeatTimer = RepeatDelay; }
            else
            {
                if (dx == 0 && dy == 0) return;
                repeatTimer -= Time.unscaledDeltaTime;
                if (repeatTimer > 0) return;
                repeatTimer = RepeatEvery;
            }
            int to = FinderLayout.Move(picked, dx, dy, Columns, cardNames.Count);
            if (to == picked) return;
            picked = to;
            int row = picked / Columns;
            if (row < topRow) topRow = row;
            if (row >= topRow + CardRows) topRow = row - CardRows + 1;
            UiAudio.Play(UiSfx.Move);
        }

        public override void HandleMouse(Event e)
        {
            var p = MenuDraw.ToLogical(e.mousePosition);
            if (e.type == EventType.ScrollWheel)
            {
                int d = e.delta.y > 0 ? 1 : -1;
                if (p.x >= At(Pad + LeftW + Gap, 0, 0, 0).X) listTop = Mathf.Clamp(listTop + d, 0, Mathf.Max(0, list.Count - ListRows));
                else { topRow += d; ClampTop(); }
                e.Use();
                return;
            }
            if (e.type != EventType.MouseDown) return;
            bool left = e.button == 0;
            e.Use();
            if (!left) return;
            for (int i = zones.Count - 1; i >= 0; i--) // 나중에 그린 것이 위에 있다(카드 위 담기 단추)
            {
                if (!zones[i].Rect.Contains(p.x, p.y)) continue;
                Do(zones[i].Kind, zones[i].Index, (p.x - zones[i].Rect.X) / zones[i].Rect.W);
                return;
            }
            if (!At(0, 0, W, H).Contains(p.x, p.y)) Back(); // 창 밖을 누르면 닫는다
        }

        private void Add(UiRect r, Zone kind, int index = 0) { zones.Add(new Spot { Rect = r, Kind = kind, Index = index }); }

        // ---------- 그리기 ----------

        public override void Draw()
        {
            zones.Clear();
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            MenuDraw.Panel(At(0, 0, W, H));
            MenuDraw.Text(At(Pad + 6, 12, 400, 26), title, MenuDraw.Style(2, TextAnchor.MiddleLeft), UiSkin.Accent);
            var close = At(W - Pad - 22, 14, 22, 22);
            IconButton(close, PlayerIcon.Close, 4, Zone.Close, 0);
            DrawLibrary();
            DrawPlaylist();
            DrawPlayer();
            DrawKeys();
        }

        private void DrawLibrary()
        {
            int x = Pad;
            x = Button(x, TopY, tabAll, tab == 0 ? StageGui.Look.Selected : StageGui.Look.Normal, Zone.Tab, 0);
            Button(x, TopY, tabHeart, tab == 1 ? StageGui.Look.Selected : StageGui.Look.Normal, Zone.Tab, 1);
            if (cards.Count > 0) Button(Pad + LeftW - ButtonW(addAll), TopY, addAll, StageGui.Look.Normal, Zone.AddAll, 0);
            if (cardNames.Count == 0)
            {
                MenuDraw.Text(At(Pad, GridY + 100, LeftW, 20), emptyHeart, MenuDraw.Style(1, TextAnchor.MiddleCenter), UiSkin.Dim);
                return;
            }
            int cw = (LeftW - 10 - Gap) / Columns;
            for (int s = 0; s < CardRows * Columns; s++)
            {
                int i = topRow * Columns + s;
                if (i >= cardNames.Count) break;
                DrawCard(At(Pad + s % Columns * (cw + Gap), GridY + s / Columns * (CardH + Gap), cw, CardH), i);
            }
            Scroll(At(Pad + LeftW - 5, GridY, 4, CardRows * (CardH + Gap) - Gap), topRow, CardRows, CardRowCount);
        }

        private void DrawCard(UiRect r, int i)
        {
            bool open = i < cards.Count, playing = open && MusicPlayer.Instance.Current == cards[i];
            if (i == picked) MenuDraw.Fill(new UiRect(r.X - 2, r.Y - 2, r.W + 4, r.H + 4), UiSkin.AccentFill);
            StageGui.Card(MenuDraw.ToScreen(r), playing ? UiSkin.Selected : UiSkin.NoteFill, UiSkin.Line);
            SongPickerScreen.DrawPicture(new UiRect(r.X + 4, r.Y + 4, 67, 46), open ? SongPickerScreen.PictureOf(cards[i]) : null, !open);
            int tx = r.X + 78, tw = r.W - 78 - 32;
            MenuDraw.Text(new UiRect(tx, r.Y + 9, tw, 17), cardNames[i], MenuDraw.Style(1, TextAnchor.MiddleLeft), !open ? UiSkin.RoleLockText : playing ? UiSkin.Accent : UiSkin.Text);
            MenuDraw.Text(new UiRect(tx, r.Y + 27, tw, 17), cardTags[i], MenuDraw.Style(1, TextAnchor.MiddleLeft), open ? UiSkin.Dim : UiSkin.RoleLockText);
            Add(r, Zone.Card, i);
            if (!open) return;
            bool inList = MusicPlayerRules.InList(save, cards[i]);
            var b = new UiRect(r.Right - 30, r.Y + (r.H - 22) / 2, 22, 22);
            PlayerIcons.Draw(MenuDraw.ToScreen(b), PlayerIcon.Dot, inList ? UiSkin.RoleSwitchOn : UiSkin.RoleWood);
            PlayerIcons.Draw(MenuDraw.ToScreen(new UiRect(b.X + 5, b.Y + 5, 12, 12)), inList ? PlayerIcon.Check : PlayerIcon.Plus, inList ? UiSkin.TextOnDark : UiSkin.Text);
            Add(new UiRect(b.X - 4, r.Y, r.Right - b.X + 4, r.H), Zone.Add, i);
        }

        private void DrawPlaylist()
        {
            var box = At(W - Pad - RightW, TopY, RightW, BodyBottom - TopY);
            StageGui.Card(MenuDraw.ToScreen(box), UiSkin.SectionFill, UiSkin.Line);
            MenuDraw.Text(new UiRect(box.X + 10, box.Y + 6, 140, 18), listTitle, MenuDraw.Style(1, TextAnchor.MiddleLeft), UiSkin.Accent);
            MenuDraw.Text(new UiRect(box.Right - 120, box.Y + 6, 110, 18), listSum, MenuDraw.Style(1, TextAnchor.MiddleRight), UiSkin.Dim);
            if (list.Count == 0)
            {
                MenuDraw.Wrapped(new UiRect(box.X + 16, box.Y + 110, box.W - 32, 100), emptyList, UiSkin.Dim);
                return;
            }
            for (int s = 0; s < ListRows && listTop + s < list.Count; s++)
            {
                int i = listTop + s;
                var r = new UiRect(box.X + 6, box.Y + 28 + s * (RowH + 2), box.W - 18, RowH);
                bool playing = MusicPlayer.Instance.Current == list[i];
                MenuDraw.Fill(r, playing ? UiSkin.Selected : UiSkin.NoteFill);
                Add(r, Zone.Row, i);
                if (playing) PlayerIcons.Draw(MenuDraw.ToScreen(new UiRect(r.X + 5, r.Y + 6, 12, 12)), PlayerIcon.Note, UiSkin.Accent);
                else MenuDraw.Text(new UiRect(r.X + 2, r.Y, 18, r.H), rowNumbers[i], MenuDraw.Style(1, TextAnchor.MiddleCenter), UiSkin.Dim);
                MenuDraw.Text(new UiRect(r.X + 23, r.Y, r.W - 23 - 58, r.H), rowNames[i], MenuDraw.Style(1, TextAnchor.MiddleLeft), playing ? UiSkin.Accent : UiSkin.Text);
                if (i > 0) IconButton(new UiRect(r.Right - 56, r.Y + 3, 18, 18), PlayerIcon.Up, 5, Zone.Up, i);
                if (i < list.Count - 1) IconButton(new UiRect(r.Right - 38, r.Y + 3, 18, 18), PlayerIcon.Down, 5, Zone.Down, i);
                IconButton(new UiRect(r.Right - 20, r.Y + 3, 18, 18), PlayerIcon.Close, 5, Zone.Remove, i);
            }
            Scroll(new UiRect(box.Right - 9, box.Y + 28, 4, ListRows * (RowH + 2) - 2), listTop, ListRows, list.Count);
            int bw = ButtonW(clear);
            Button(box.Right - 8 - bw - At(0, 0, 0, 0).X, BodyBottom - 30, clear, StageGui.Look.Normal, Zone.Clear, 0);
        }

        private void DrawPlayer()
        {
            var player = MusicPlayer.Instance;
            var r = At(Pad, BodyBottom + 8, W - Pad * 2, PlayerH);
            StageGui.Card(MenuDraw.ToScreen(r), UiSkin.NoteFill, UiSkin.Line);
            bool on = player.Current.HasValue;
            if (on && shown != player.Current)
            {
                shown = player.Current;
                nowName = StagePanel.SongName(shown.Value);
                lengthText = MusicPlayerHud.TimeText(MusicPlayerRules.Seconds(shown.Value));
                timeShown = -1;
            }
            int tx = r.X + 80;
            if (on)
            {
                int now = (int)player.Position;
                if (now != timeShown) { timeShown = now; timeText = MusicPlayerHud.TimeText(now); }
                SongPickerScreen.DrawPicture(new UiRect(r.X + 5, r.Y + 5, 67, 46), SongPickerScreen.PictureOf(player.Current.Value), false);
                MenuDraw.Text(new UiRect(tx, r.Y + 8, 210, 18), nowName, MenuDraw.Style(1, TextAnchor.MiddleLeft), UiSkin.Accent);
                if (player.Resting) MenuDraw.Text(new UiRect(tx, r.Y + 28, 210, 18), resting, MenuDraw.Style(1, TextAnchor.MiddleLeft), UiSkin.Dim);
                else
                {
                    var bar = new UiRect(tx + 34, r.Y + 35, 138, 4);
                    MenuDraw.Text(new UiRect(tx, r.Y + 28, 32, 18), timeText, MenuDraw.Style(1, TextAnchor.MiddleLeft), UiSkin.Dim);
                    MenuDraw.Text(new UiRect(bar.Right + 6, r.Y + 28, 34, 18), lengthText, MenuDraw.Style(1, TextAnchor.MiddleLeft), UiSkin.Dim);
                    MenuDraw.Fill(bar, UiSkin.BarEmpty);
                    float v = Mathf.Clamp01((float)(player.Position / MusicPlayerRules.Seconds(shown.Value)));
                    var full = MenuDraw.ToScreen(bar);
                    UiSkin.Fill(new Rect(full.x, full.y, full.width * v, full.height), UiSkin.AccentFill);
                    float k = 10 * MenuDraw.Scale;
                    PlayerIcons.Draw(new Rect(full.x + full.width * v - k / 2, full.center.y - k / 2, k, k), PlayerIcon.Dot, UiSkin.Accent);
                    Add(new UiRect(bar.X, bar.Y - 7, bar.W, 18), Zone.Seek);
                }
            }
            else MenuDraw.Text(new UiRect(r.X + 16, r.Y, 290, r.H), idle, MenuDraw.Style(1, TextAnchor.MiddleLeft), UiSkin.Dim);

            int cx = r.X + r.W / 2 + 24, cy = r.Y + r.H / 2;
            IconButton(new UiRect(cx - 58, cy - 13, 26, 26), PlayerIcon.Previous, 5, Zone.Previous, 0);
            var pause = new UiRect(cx - 19, cy - 19, 38, 38);
            MusicPlayerHud.RoundFace(MenuDraw.ToScreen(pause), player.Playing || player.Resting ? PlayerIcon.Pause : PlayerIcon.Play, Over(pause));
            Add(pause, Zone.Pause);
            IconButton(new UiRect(cx + 32, cy - 13, 26, 26), PlayerIcon.Next, 5, Zone.Next, 0);

            // 재생 방식: 그림만으로는 뜻을 외워야 해서 이름을 같이 적는다.
            var mode = MusicPlayerRules.ModeOf(save);
            var m = new UiRect(cx + 82, cy - 13, 140, 26);
            bool over = Over(m);
            StageGui.Card(MenuDraw.ToScreen(m), over ? UiSkin.Selected : UiSkin.SectionFill, UiSkin.Line);
            PlayerIcons.Draw(MenuDraw.ToScreen(new UiRect(m.X + 8, m.Y + 5, 16, 16)), MusicPlayerHud.ModeIcon(mode), UiSkin.Accent);
            MenuDraw.Text(new UiRect(m.X + 30, m.Y, m.W - 34, m.H), modeNames[(int)mode], MenuDraw.Style(1, TextAnchor.MiddleLeft), UiSkin.Text);
            Add(m, Zone.Mode);
            if (on) Button(r.Right - 10 - ButtonW(off) - At(0, 0, 0, 0).X, BodyBottom + 8 + (PlayerH - 24) / 2, off, StageGui.Look.Normal, Zone.Off, 0);
        }

        private void DrawKeys()
        {
            var bar = MenuLayout.BottomBar(MenuDraw.LogicalWidth, MenuDraw.LogicalHeight);
            MenuDraw.KeyStrip(bar);
            const string arrows = "↑↓←→";
            int total = MenuDraw.KeyHintWidth(arrows, actMove) + MenuDraw.KeyHintWidth(keyPlay, actPlay) + MenuDraw.KeyHintWidth(keyAdd, actAdd)
                + MenuDraw.KeyHintWidth(keyTab, actTab) + MenuDraw.KeyHintWidth(keyClose, actClose);
            int x = bar.X + (bar.W - total) / 2;
            x = MenuDraw.KeyHint(x, bar.Y, arrows, actMove);
            x = MenuDraw.KeyHint(x, bar.Y, keyPlay, actPlay);
            x = MenuDraw.KeyHint(x, bar.Y, keyAdd, actAdd);
            x = MenuDraw.KeyHint(x, bar.Y, keyTab, actTab);
            int end = MenuDraw.KeyHint(x, bar.Y, keyClose, actClose);
            Add(new UiRect(x, bar.Y, end - x, bar.H), Zone.Close);
        }

        // ---------- 그리기 도구 ----------

        private int ButtonW(string label)
        {
            measure.text = label;
            return Mathf.CeilToInt(MenuDraw.Style(1, TextAnchor.MiddleLeft).CalcSize(measure).x / MenuDraw.Scale) + 42; // 나무 단추 양 끝의 못 자리
        }

        /// <summary>글 단추. 창 안 x·y에 그리고 다음 단추의 x를 돌려준다.</summary>
        private int Button(int x, int y, string label, StageGui.Look look, Zone kind, int index)
        {
            var r = At(x, y, ButtonW(label), 24);
            StageGui.Button(MenuDraw.ToScreen(r), label, look);
            Add(r, kind, index);
            return x + r.W + 4;
        }

        private static bool Over(UiRect r)
        {
            var p = MenuDraw.ToLogical(Event.current.mousePosition);
            return r.Contains(p.x, p.y);
        }

        private void IconButton(UiRect r, PlayerIcon icon, int inset, Zone kind, int index)
        {
            bool over = Over(r);
            if (over) MenuDraw.Fill(r, UiSkin.Selected);
            PlayerIcons.Draw(MenuDraw.ToScreen(new UiRect(r.X + inset, r.Y + inset, r.W - inset * 2, r.H - inset * 2)), icon, over ? UiSkin.Accent : UiSkin.Text);
            Add(r, kind, index);
        }

        private static void Scroll(UiRect t, int top, int rows, int count)
        {
            if (count <= rows) return;
            MenuDraw.Fill(t, UiSkin.BarEmpty);
            int len = Mathf.Max(16, t.H * rows / count);
            MenuDraw.Fill(new UiRect(t.X, t.Y + (t.H - len) * top / (count - rows), t.W, len), UiSkin.WoodLight);
        }
    }
}
