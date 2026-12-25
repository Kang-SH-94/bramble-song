// 역할: 음악 플레이어 목록 창. 왼쪽은 가진 노래(누르면 바로 틀고 +로 담기), 오른쪽은 내 재생 목록(끌어서 차례 바꾸기·빼기), 아래는 지금 듣는 노래와 단추.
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
        private const int W = 810, H = 468, KeyBarH = 30, Pad = 18, Radius = 18;
        private const int GridY = 82, GridW = 500, FootH = 75, GridBottom = H - FootH - 6;
        private const int Columns = 4, CardW = 118, PicH = 79, CardGap = 9, RowPitch = 128, FullRows = 2; // 셋째 줄은 윗부분만 보여 아래에 더 있음을 알린다
        private const int ListX = W - Pad - 248, ListW = 248, ListY = 44, ListBottom = H - FootH - 12, RowH = 31, RowsY = ListY + 36, ListRows = 9;
        private const float DragStart = 4f;     // 이만큼(논리 픽셀) 끌어야 옮기기로 본다. 그 전에 떼면 그 곡을 튼다
        private const float GlideSpeed = 14f;   // 목록이 새 줄로 미끄러지는 빠르기
        private const float RepeatDelay = 0.35f, RepeatEvery = 0.09f; // 다른 메뉴(MenuScreen)와 같은 빠르기

        private enum Zone { Tab, AddAll, Clear, Card, Add, Row, Remove, Shuffle, RepeatOne, Previous, Pause, Next, Seek, Close }

        private struct Spot { public UiRect Rect; public Zone Kind; public int Index; }

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int closedFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { closedFrame = -1; }

        private readonly SaveData save;
        // 끌어서 차례 바꾸기: 누른 줄(-1 = 없음), 누른 곳, 지금 마우스, 놓으면 들어갈 자리
        private int pressedRow = -1, dropAt;
        private bool dragging;
        private Vector2 pressedAt, mouse;
        private float grabY, scrollY;
        private readonly List<Spot> zones = new List<Spot>();
        private readonly List<BandSongId> library = new List<BandSongId>(), cards = new List<BandSongId>(), locked = new List<BandSongId>(), list = new List<BandSongId>();
        private readonly List<string> cardNames = new List<string>(), cardTags = new List<string>(), rowNames = new List<string>();
        private readonly GUIContent measure = new GUIContent();
        private int tab, picked, topRow, listTop, heldX, heldY, timeShown = -1;
        private float repeatTimer;
        private bool changed;
        private BandSongId? shown;
        private string title, tabAll, tabHeart, addAll, clear, listTitle, listSum, emptyList, emptyHeart, idle, resting;
        private string nowName, nowTags, timeText, lengthText;
        private readonly string[] modeNames = new string[MusicPlayerRules.ModeCount];
        private string keyTab, keyPlay, keyAdd, keyClose, actMove, actTab, actPlay, actAdd, actClose;

        private MusicPlayerScreen(SaveData save)
        {
            this.save = save;
            changed = StarterHearts.Give(save.BandFavorites, save.BandHeartsGiven); // 새 노래는 처음부터 하트. 닫을 때 저장한다
        }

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
            foreach (var id in cards) { cardNames.Add(Fit(StagePanel.SongName(id), CardW)); cardTags.Add(Fit(SongPickerScreen.TagsOf(id), CardW)); }
            foreach (var id in locked) { cardNames.Add(Fit(StagePanel.SongName(id), CardW)); cardTags.Add(Fit(Loc.Get("player.locked"), CardW)); }
            picked = Mathf.Clamp(picked, 0, Mathf.Max(0, cardNames.Count - 1));
            ClampTop();
        }

        private void BuildList()
        {
            MusicPlayerRules.Playlist(save, list);
            rowNames.Clear();
            for (int i = 0; i < list.Count; i++)
            {
                rowNames.Add(Fit(StagePanel.SongName(list[i]), RowNameW));
            }
            int minutes = Mathf.Max(1, Mathf.RoundToInt((float)MusicPlayerRules.TotalSeconds(list) / 60f));
            listSum = list.Count > 0 ? Loc.Format("player.list.sum", list.Count, minutes) : "";
            listTop = Mathf.Clamp(listTop, 0, Mathf.Max(0, list.Count - ListRows));
        }

        private int CardRowCount { get { return (cardNames.Count + Columns - 1) / Columns; } }

        private void ClampTop() { topRow = Mathf.Clamp(topRow, 0, Mathf.Max(0, CardRowCount - FullRows)); }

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
                case Zone.Row: break; // 누르고 떼기·끌기는 HandleMouse가 따로 본다
                case Zone.Remove: MusicPlayerRules.Toggle(save, list[i]); ListChanged(); break;
                case Zone.Shuffle: ToggleMode(PlayerMode.Shuffle); break;
                case Zone.RepeatOne: ToggleMode(PlayerMode.RepeatOne); break;
                case Zone.Previous: player.Step(-1); break;
                case Zone.Pause: player.TogglePause(); break;
                case Zone.Next: player.Step(1); break;
                case Zone.Seek: player.Seek(part); break;
                case Zone.Close: Back(); break;
            }
        }

        private void ToggleMode(PlayerMode mode)
        {
            MusicPlayerHud.SetMode(save, MusicPlayerRules.ModeOf(save) == mode ? PlayerMode.InOrder : mode);
            changed = true;
        }

        private void Drop()
        {
            var song = list[pressedRow];
            var before = dropAt < list.Count ? list[dropAt] : (BandSongId?)null;
            EndPress();
            if (MusicPlayerRules.MoveBefore(save, song, before)) ListChanged();
        }

        private void EndPress()
        {
            pressedRow = -1;
            dragging = false;
        }

        // ---------- 입력 ----------

        public override void Tick()
        {
            if (PauseService.Has(PauseReason.FocusLost)) EndPress(); // 끌던 중에 다른 창으로 가면 손을 놓은 것으로 본다
            if (dragging && GameInput.Cancel.WasPressedThisFrame()) { EndPress(); return; } // 끌기만 그만둔다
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
            if (row >= topRow + FullRows) topRow = row - FullRows + 1;
            UiAudio.Play(UiSfx.Move);
        }

        public override void HandleMouse(Event e)
        {
            var p = MenuDraw.ToLogical(e.mousePosition);
            mouse = p;
            switch (e.type)
            {
                case EventType.ScrollWheel:
                    int d = e.delta.y > 0 ? 1 : -1;
                    if (p.x >= At(ListX, 0, 0, 0).X) ScrollList(d);
                    else { topRow += d; ClampTop(); }
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (pressedRow < 0) break;
                    if (!dragging && (p - pressedAt).magnitude < DragStart) break;
                    if (!dragging) UiAudio.Play(UiSfx.Move);
                    dragging = true;
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (pressedRow < 0) break;
                    if (dragging) Drop();
                    else
                    {
                        var song = list[pressedRow];
                        EndPress();
                        MusicPlayer.Instance.Play(song);
                    }
                    e.Use();
                    break;
                case EventType.MouseDown:
                    bool left = e.button == 0;
                    e.Use();
                    if (left) Press(p);
                    break;
            }
        }

        private void ScrollList(int d) { listTop = Mathf.Clamp(listTop + d, 0, Mathf.Max(0, list.Count - ListRows)); }

        private void Press(Vector2 p)
        {
            EndPress();
            for (int i = zones.Count - 1; i >= 0; i--) // 나중에 그린 것이 위에 있다(카드 위 담기 단추)
            {
                var z = zones[i];
                if (!z.Rect.Contains(p.x, p.y)) continue;
                if (z.Kind == Zone.Row)
                {
                    pressedRow = dropAt = z.Index;
                    pressedAt = p;
                    grabY = p.y - z.Rect.Y;
                }
                else Do(z.Kind, z.Index, (p.x - z.Rect.X) / z.Rect.W);
                return;
            }
            if (!At(0, 0, W, H).Contains(p.x, p.y)) Back(); // 창 밖을 누르면 닫는다
        }

        private void Add(UiRect r, Zone kind, int index = 0) { zones.Add(new Spot { Rect = r, Kind = kind, Index = index }); }

        // ---------- 그리기 ----------
        // 카드 목록은 창 안에 잘라 그린다(GUI.BeginGroup). 그 안에서는 좌표가 칸 왼쪽 위부터라 clip만큼 뺀다.

        private Vector2 clip;

        private Rect S(UiRect r)
        {
            var sr = MenuDraw.ToScreen(r);
            sr.position -= clip;
            return sr;
        }

        private void Text(UiRect r, string text, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, int step = 1)
        {
            UiSkin.Label(S(r), text, MenuDraw.Style(step, anchor), color);
        }

        public override void Draw()
        {
            zones.Clear();
            clip = Vector2.zero;
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            var win = S(At(0, 0, W, H));
            HudZones.Mark(win);
            float px = MenuDraw.Scale;
            var player = MusicPlayer.Instance;
            UiSkin.RoundPicture(win, Radius * px, PlayerBackdrop.Get(player.Current), Color.white);
            Text(At(Pad, 14, 380, 28), title, UiSkin.PlayerText, TextAnchor.MiddleLeft, 2);
            IconButton(At(W - Pad - 24, 12, 24, 24), PlayerIcon.Close, 5, UiSkin.PlayerText, Zone.Close, 0);
            DrawLibrary(px);
            DrawPlaylist(px);
            DrawPlayer(px);
            DrawKeys();
        }

        private void DrawLibrary(float px)
        {
            int x = Pad;
            x = Tab(x, tabAll, 0);
            Tab(x, tabHeart, 1);
            if (cards.Count > 0) TextButton(Pad + GridW, 48, addAll, Zone.AddAll);
            if (cardNames.Count == 0)
            {
                Text(At(Pad, GridY + 110, GridW, 20), emptyHeart, UiSkin.PlayerDim, TextAnchor.MiddleCenter);
                return;
            }
            // 휠·화살표로 한 줄씩 미끄러진다. 멈춘 프레임 뒤 한꺼번에 튀지 않게 시간은 끝을 둔다.
            float goal = topRow * RowPitch;
            scrollY = Mathf.Abs(goal - scrollY) < 0.5f ? goal : Mathf.Lerp(scrollY, goal, Mathf.Min(1f, Time.unscaledDeltaTime * GlideSpeed));
            const int edge = 5; // 고른 카드의 테가 잘리지 않을 만큼
            var view = At(Pad - edge, GridY - edge, GridW + edge * 2, GridBottom - GridY + edge);
            var vr = MenuDraw.ToScreen(view);
            HudZones.BeginAllowEdge(); // 셋째 줄은 일부러 잘라 그린다
            GUI.BeginGroup(vr);
            clip = vr.position;
            int first = Mathf.Max(0, (int)(scrollY / RowPitch));
            for (int i = first * Columns; i < cardNames.Count && i < (first + FullRows + 2) * Columns; i++)
            {
                var r = At(Pad + i % Columns * (CardW + CardGap), GridY + i / Columns * RowPitch - Mathf.RoundToInt(scrollY), CardW, RowPitch - 10);
                if (r.Y < view.Bottom) DrawCard(r, i, view, px);
            }
            clip = Vector2.zero;
            GUI.EndGroup();
            HudZones.EndAllowEdge();
            Scroll(At(Pad + GridW + 7, GridY, 4, GridBottom - GridY - 6), topRow, FullRows, CardRowCount);
        }

        private void DrawCard(UiRect r, int i, UiRect view, float px)
        {
            bool open = i < cards.Count, playing = open && MusicPlayer.Instance.Current == cards[i];
            var pic = new UiRect(r.X, r.Y, r.W, PicH);
            var pr = S(pic);
            if (playing) UiSkin.Round(S(new UiRect(pic.X - 4, pic.Y - 4, pic.W + 8, pic.H + 8)), 11 * px, UiSkin.PlayerAccent);
            else if (i == picked) UiSkin.Round(S(new UiRect(pic.X - 3, pic.Y - 3, pic.W + 6, pic.H + 6)), 10 * px, UiSkin.PlayerDim);
            if (playing || i == picked) UiSkin.Round(S(new UiRect(pic.X - 1, pic.Y - 1, pic.W + 2, pic.H + 2)), 9 * px, UiSkin.PlayerBottom);
            UiSkin.Round(pr, 8 * px, UiSkin.PlayerCard);
            if (open) UiSkin.RoundPicture(pr, 8 * px, PictureCache.Get(SongPickerScreen.PictureOf(cards[i])), Color.white);
            else StageGui.Lock(Mathf.Round(pr.center.x - 9 * px), Mathf.Round(pr.center.y - 10 * px), 3, UiSkin.PlayerDim); // 그림이 단서를 흘리지 않게 자물쇠만
            Text(new UiRect(r.X, pic.Bottom + 4, r.W, 17), cardNames[i], !open ? UiSkin.PlayerDim : playing ? UiSkin.PlayerAccent : UiSkin.PlayerText);
            Text(new UiRect(r.X, pic.Bottom + 21, r.W, 16), cardTags[i], UiSkin.PlayerDim);
            AddInside(r, view, Zone.Card, i);
            if (!open) return;
            bool inList = MusicPlayerRules.InList(save, cards[i]);
            var b = new UiRect(pic.Right - 25, pic.Bottom - 25, 20, 20);
            bool over = Over(b) && view.Contains(mouse.x, mouse.y);
            PlayerIcons.Draw(S(b), PlayerIcon.Dot, over ? UiSkin.PlayerAccentHover : inList ? UiSkin.PlayerAccent : UiSkin.PlayerChip);
            PlayerIcons.Draw(S(new UiRect(b.X + 4, b.Y + 4, 12, 12)), inList ? PlayerIcon.Check : PlayerIcon.Plus, over || inList ? UiSkin.PlayerInk : Color.white);
            AddInside(new UiRect(b.X - 4, b.Y - 4, 28, 28), view, Zone.Add, i);
        }

        // 잘려서 안 보이는 부분은 눌리지 않게 보이는 만큼만 적는다.
        private void AddInside(UiRect r, UiRect view, Zone kind, int index)
        {
            int top = Mathf.Max(r.Y, view.Y), bottom = Mathf.Min(r.Bottom, view.Bottom);
            if (bottom > top) Add(new UiRect(r.X, top, r.W, bottom - top), kind, index);
        }

        private const int RowNameW = ListW - 16 - 62 - 24;

        private void DrawPlaylist(float px)
        {
            var box = At(ListX, ListY, ListW, ListBottom - ListY);
            UiSkin.Round(S(box), 12 * px, UiSkin.PlayerCard);
            Text(new UiRect(box.X + 12, box.Y + 9, 130, 20), listTitle, UiSkin.PlayerText);
            Text(new UiRect(box.Right - 132, box.Y + 9, 120, 20), listSum, UiSkin.PlayerDim, TextAnchor.MiddleRight);
            if (list.Count == 0)
            {
                // 여러 줄 글은 위에서부터 그린다(메뉴 글 모양은 맞춤을 같이 써서 MenuDraw.Wrapped로만).
                MenuDraw.Wrapped(new UiRect(box.X + 20, box.Y + 116, box.W - 40, 110), emptyList, UiSkin.PlayerDim);
                return;
            }
            if (dragging) UpdateDrop(box);
            for (int s = 0; s < ListRows && listTop + s < list.Count; s++)
            {
                int i = listTop + s;
                var r = RowRect(s);
                Add(r, Zone.Row, i);
                if (dragging && i == pressedRow) UiSkin.Round(S(r), 7 * px, UiSkin.PlayerCard); // 들어 올린 자리는 비워 둔다
                else DrawRow(r, i, px, !dragging && Over(r));
            }
            Scroll(new UiRect(box.Right - 7, box.Y + 36, 3, ListRows * RowH - 2), listTop, ListRows, list.Count);
            if (dragging)
            {
                int line = RowRect(dropAt - listTop).Y - 2;
                UiSkin.Round(S(new UiRect(box.X + 10, line, box.W - 20, 3)), 1.5f * px, UiSkin.PlayerAccent);
                // 들고 있는 곡은 마우스를 따라온다. 목록 밖으로는 나가지 않는다.
                int y = Mathf.Clamp(Mathf.RoundToInt(mouse.y - grabY), box.Y + 30, box.Bottom - RowH);
                var lifted = new UiRect(box.X + 2, y, ListW - 16, RowH - 1);
                UiSkin.Round(S(new UiRect(lifted.X + 1, lifted.Y + 4, lifted.W, lifted.H)), 7 * px, UiSkin.PlayerChip);
                UiSkin.Round(S(lifted), 7 * px, UiSkin.PlayerLifted);
                UiSkin.RoundLine(S(lifted), 7 * px, Mathf.Max(1f, 1.5f * px), UiSkin.PlayerAccent);
                DrawRow(lifted, pressedRow, px, false);
            }
            else TextButton(W - Pad - 12, ListBottom - 27, clear, Zone.Clear);
        }

        private static UiRect RowRect(int shownIndex) { return At(ListX + 8, RowsY + shownIndex * RowH, ListW - 16, RowH - 2); }

        private void DrawRow(UiRect r, int i, float px, bool over)
        {
            bool playing = MusicPlayer.Instance.Current == list[i], held = dragging && i == pressedRow;
            if (playing && !held) UiSkin.Round(S(r), 7 * px, UiSkin.PlayerCardOn);
            else if (over) UiSkin.Round(S(r), 7 * px, UiSkin.PlayerCard);
            PlayerIcons.Draw(S(new UiRect(r.X + 5, r.Y + 8, 13, 13)), PlayerIcon.Grip, held || over ? UiSkin.PlayerAccent : UiSkin.PlayerDim);
            var pic = S(new UiRect(r.X + 24, r.Y + 4, 30, 21));
            UiSkin.Round(pic, 4 * px, UiSkin.PlayerCard);
            UiSkin.RoundPicture(pic, 4 * px, PictureCache.Get(SongPickerScreen.PictureOf(list[i])), Color.white);
            Text(new UiRect(r.X + 62, r.Y, RowNameW, r.H), rowNames[i], playing ? UiSkin.PlayerAccent : UiSkin.PlayerText);
            if (over) IconButton(new UiRect(r.Right - 23, r.Y + 5, 19, 19), PlayerIcon.Close, 4, UiSkin.PlayerDim, Zone.Remove, i);
        }

        // 놓을 자리. 목록 위아래 끝에 대고 있으면 천천히 굴린다.
        private float nextAutoScroll;

        private void UpdateDrop(UiRect box)
        {
            int top = box.Y + 36, bottom = top + ListRows * RowH;
            if (Time.unscaledTime >= nextAutoScroll && (mouse.y < top || mouse.y > bottom))
            {
                nextAutoScroll = Time.unscaledTime + RepeatEvery;
                ScrollList(mouse.y < top ? -1 : 1);
            }
            int shownRows = Mathf.Min(ListRows, list.Count - listTop);
            dropAt = listTop + Mathf.Clamp(Mathf.RoundToInt((mouse.y - top) / RowH), 0, shownRows);
        }

        private void DrawPlayer(float px)
        {
            var player = MusicPlayer.Instance;
            var r = At(0, H - FootH, W, FootH);
            // 창의 둥근 아래 모서리를 넘지 않게: 둥근 판을 그리고 윗부분은 잘라 낸다.
            var fr = MenuDraw.ToScreen(r);
            GUI.BeginGroup(fr);
            UiSkin.Round(new Rect(0, -Radius * 2 * px, fr.width, fr.height + Radius * 2 * px), Radius * px, UiSkin.PlayerFoot);
            GUI.EndGroup();
            bool on = player.Current.HasValue;
            if (on && shown != player.Current)
            {
                shown = player.Current;
                nowName = Fit(StagePanel.SongName(shown.Value), 170);
                nowTags = SongPickerScreen.TagsOf(shown.Value);
                lengthText = MusicPlayerHud.TimeText(MusicPlayerRules.Seconds(shown.Value));
                timeShown = -1;
            }
            int barW = 264, cx = r.X + 433, cy = r.Y + 28;
            if (on)
            {
                int now = (int)player.Position;
                if (now != timeShown) { timeShown = now; timeText = MusicPlayerHud.TimeText(now); }
                var pic = S(new UiRect(r.X + Pad, r.Y + 11, 76, 53));
                UiSkin.Round(pic, 6 * px, UiSkin.PlayerCard);
                UiSkin.RoundPicture(pic, 6 * px, PictureCache.Get(SongPickerScreen.PictureOf(shown.Value)), Color.white);
                Text(new UiRect(r.X + 106, r.Y + 18, 170, 19), nowName, UiSkin.PlayerText);
                Text(new UiRect(r.X + 106, r.Y + 38, 170, 17), player.Resting ? resting : nowTags, UiSkin.PlayerDim);
                var bar = new UiRect(cx - barW / 2, r.Y + 57, barW, 4);
                Text(new UiRect(bar.X - 42, bar.Y - 7, 34, 18), timeText, UiSkin.PlayerDim, TextAnchor.MiddleRight);
                Text(new UiRect(bar.Right + 8, bar.Y - 7, 34, 18), lengthText, UiSkin.PlayerDim);
                MusicPlayerHud.Progress(S(bar), player, 10 * px);
                Add(new UiRect(bar.X, bar.Y - 7, bar.W, 18), Zone.Seek);
            }
            else
            {
                Text(new UiRect(r.X + Pad, r.Y, 260, r.H), idle, UiSkin.PlayerDim);
                cy = r.Y + r.H / 2;
            }
            IconButton(new UiRect(cx - 58, cy - 13, 26, 26), PlayerIcon.Previous, 4, UiSkin.PlayerText, Zone.Previous, 0);
            var pause = new UiRect(cx - 18, cy - 18, 36, 36);
            MusicPlayerHud.RoundFace(S(pause), player.Playing || player.Resting ? PlayerIcon.Pause : PlayerIcon.Play, Over(pause));
            Add(pause, Zone.Pause);
            IconButton(new UiRect(cx + 32, cy - 13, 26, 26), PlayerIcon.Next, 4, UiSkin.PlayerText, Zone.Next, 0);

            // 재생 방식: 그림만으로는 뜻을 외워야 해서 지금 방식의 이름을 같이 적는다.
            var mode = MusicPlayerRules.ModeOf(save);
            int my = r.Y + r.H / 2 - 14;
            Text(new UiRect(r.Right - Pad - 172, my, 104, 28), modeNames[(int)mode], mode == PlayerMode.InOrder ? UiSkin.PlayerDim : UiSkin.PlayerAccent, TextAnchor.MiddleRight);
            IconButton(new UiRect(r.Right - Pad - 60, my, 28, 28), PlayerIcon.Shuffle, 5, mode == PlayerMode.Shuffle ? UiSkin.PlayerAccent : UiSkin.PlayerDim, Zone.Shuffle, 0);
            IconButton(new UiRect(r.Right - Pad - 28, my, 28, 28), PlayerIcon.RepeatOne, 5, mode == PlayerMode.RepeatOne ? UiSkin.PlayerAccent : UiSkin.PlayerDim, Zone.RepeatOne, 0);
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

        private int WidthOf(string text)
        {
            measure.text = text;
            return Mathf.CeilToInt(MenuDraw.Style(1, TextAnchor.MiddleLeft).CalcSize(measure).x / MenuDraw.Scale);
        }

        /// <summary>칸보다 긴 이름은 끝을 "..."으로 줄인다(목록을 만들 때 한 번).</summary>
        private string Fit(string text, int width)
        {
            if (WidthOf(text) <= width) return text;
            int n = text.Length - 1;
            while (n > 1 && WidthOf(text.Substring(0, n).TrimEnd() + "...") > width) n--;
            return text.Substring(0, n).TrimEnd() + "...";
        }

        private int Tab(int x, string label, int index)
        {
            var r = At(x, 47, WidthOf(label) + 2, 24);
            bool on = tab == index;
            Text(r, label, on ? UiSkin.PlayerText : Over(r) ? UiSkin.PlayerAccent : UiSkin.PlayerDim);
            if (on) UiSkin.Round(S(new UiRect(r.X, r.Bottom, r.W, 3)), 1.5f * MenuDraw.Scale, UiSkin.PlayerAccent);
            Add(new UiRect(r.X - 6, r.Y, r.W + 12, r.H + 4), Zone.Tab, index);
            return x + r.W + 18;
        }

        /// <summary>글자만 있는 단추. right = 오른쪽 끝(창 안 좌표).</summary>
        private void TextButton(int right, int y, string label, Zone kind)
        {
            int w = WidthOf(label) + 2;
            var r = At(right - w, y, w, 22);
            var hit = new UiRect(r.X - 8, r.Y, r.W + 16, r.H);
            if (Over(hit)) UiSkin.Round(S(hit), 11 * MenuDraw.Scale, UiSkin.PlayerCardOn);
            Text(r, label, UiSkin.PlayerAccent);
            Add(hit, kind);
        }

        private bool Over(UiRect r) { return r.Contains(mouse.x, mouse.y); }

        private void IconButton(UiRect r, PlayerIcon icon, int inset, Color color, Zone kind, int index)
        {
            bool over = Over(r);
            if (over) UiSkin.Round(S(r), r.W / 2f * MenuDraw.Scale, UiSkin.PlayerCardOn);
            PlayerIcons.Draw(S(new UiRect(r.X + inset, r.Y + inset, r.W - inset * 2, r.H - inset * 2)), icon, over ? UiSkin.PlayerAccent : color);
            Add(r, kind, index);
        }

        private void Scroll(UiRect t, int top, int rows, int count)
        {
            if (count <= rows) return;
            float radius = t.W / 2f * MenuDraw.Scale;
            UiSkin.Round(S(t), radius, UiSkin.PlayerCard);
            int len = Mathf.Max(16, t.H * rows / count);
            UiSkin.Round(S(new UiRect(t.X, t.Y + (t.H - len) * top / (count - rows), t.W, len)), radius, UiSkin.PlayerTrack);
        }
    }
}
