// 역할: 이야기 수첩(퀘스트 창). 펼친 책 왼쪽에 이야기 목록(진행 중·끝낸 이야기), 오른쪽에 고른 이야기의 그림·지금 할 일·들은 소문·지나온 이야기를 보여 준다.
// 붙이는 곳: 없음 (마을·서식지에서 N을 누르면 TryOpen이 UiRoot에 올린다). 규칙은 StoryJournalRules, 책 그림은 UiParts.
// 왜(사용자 결정 12-22): 시안 "펼친 수첩". 다음 단계는 "? ? ?"로만 두어 직접 찾는 재미를 남긴다.
// 글자는 고른 이야기가 바뀔 때 한 번 만들고 Draw는 그리기만 한다(매 프레임 할당 없음).
using System.Collections.Generic;
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.UI;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public sealed class JournalScreen : MenuScreen
    {
        // 논리 픽셀(960×540 기준) 배치. 책 안쪽 여백은 책등 그림자와 종이 가장자리를 비킨 값.
        private const int BookW = 770, BookH = 440, KeyBarH = 30;
        private const int LeftX = 44, LeftW = 296, RightX = 424, RightW = 308;
        private const int TabY = 84, TabH = 26, CardY = 120, CardH = 62, CardGap = 5, CardsShown = 4;
        private const int ArtY = 34, ArtH = 106, PinH = 28, Bottom = 402;

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int closedFrame = -1;
        /// <summary>수첩을 닫은 횟수. 화면 구석 칸이 닫은 직후 다시 읽는 데 쓴다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static int CloseCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            closedFrame = -1;
            CloseCount = 0;
        }

        private readonly SaveData save;
        private readonly List<QuestStatus> list = new List<QuestStatus>();
        private readonly List<QuestStatus> pinBuffer = new List<QuestStatus>();
        private readonly List<string> pastKeys = new List<string>();
        private readonly List<string> pastTexts = new List<string>();
        private readonly List<string> cardTitles = new List<string>(), cardTodos = new List<string>();
        private readonly List<bool> cardNew = new List<bool>();
        private int tab, first;
        private string pinnedId; // 화면 구석에 떠 있는 이야기 번호 글자. 없으면 null
        private bool pinnedHere, canReplay;
        private string replayText, actReplay;
        private string title, tabGoing, tabDone, headTodo, headRumor, headPast, newText, newDoneText, pinText, pinnedText, emptyText;
        private string qTitle, qFrom, qTodo, qCount, qRumor;
        private string keyTab, keyPin, keyClose, actPick, actTab, actPin, actClose;
        private StoryInfo info;
        private bool roundTitle, roundQuest;

        private JournalScreen(SaveData save) { this.save = save; }

        /// <summary>수첩을 연다. 열었으면 true. 닫은 그 프레임의 같은 키로 다시 열리지 않는다(스크립트 순서는 정해져 있지 않다).</summary>
        public static bool TryOpen(SaveData save)
        {
            var ui = UiRoot.Instance;
            if (!StoryJournalRules.Enabled || save == null || ui == null || ui.Top != null || closedFrame == Time.frameCount) return false;
            UiAudio.Play(UiSfx.Open);
            ui.Push(new JournalScreen(save));
            return true;
        }

        public override int ItemCount { get { return list.Count; } }
        protected override bool HoverSelects { get { return false; } } // 오른쪽 쪽의 단추로 가는 길에 다른 이야기로 넘어가지 않게

        private static int OriginX { get { return (MenuDraw.LogicalWidth - BookW) / 2; } }
        private static int OriginY { get { return (MenuDraw.LogicalHeight - KeyBarH - BookH) / 2; } }

        private static UiRect At(int x, int y, int w, int h) { return new UiRect(OriginX + x, OriginY + y, w, h); }

        public override UiRect ItemRect(int index)
        {
            int row = index - first;
            // 굴려서 안 보이는 칸은 마우스에 걸리지 않게 빈 칸으로 둔다.
            return row < 0 || row >= CardsShown ? new UiRect(0, 0, 0, 0) : At(LeftX, CardY + row * (CardH + CardGap), LeftW, CardH);
        }

        private static UiRect TabRect(int i) { return At(LeftX + i * (LeftW / 2 + 2), TabY, LeftW / 2 - 2, TabH); }
        private static UiRect PinRect { get { return At(RightX + RightW - 170, Bottom - PinH, 170, PinH); } }

        public override void OnOpen()
        {
            // 화면 구석에 띄운 이야기부터 펼친다.
            QuestStatus q;
            StoryJournalRules.List(save, false, list);
            if (StoryJournalRules.Pinned(save, pinBuffer, out q))
                for (int i = 0; i < list.Count; i++) if (list[i].Id == q.Id) Cursor.Set(i);
            base.OnOpen();
        }

        public override void OnClose()
        {
            closedFrame = Time.frameCount;
            CloseCount++;
        }

        public override void Refresh()
        {
            title = Loc.Get("journal.title");
            tabGoing = Loc.Get("journal.tab.going");
            tabDone = Loc.Get("journal.tab.done");
            replayText = Loc.Get("journal.replay");
            actReplay = Loc.Get("journal.key.replay");
            headTodo = Loc.Get("journal.todo");
            headRumor = Loc.Get("journal.rumor");
            headPast = Loc.Get("journal.past");
            newText = Loc.Get("journal.new");
            newDoneText = Loc.Get("journal.new_done"); // 끝난 이야기에는 찾을 단서가 없다
            keyTab = GameInput.KeyLabel(GameInput.TabPrev) + " " + GameInput.KeyLabel(GameInput.TabNext);
            keyPin = GameInput.KeyLabel(GameInput.Confirm);
            keyClose = GameInput.KeyLabel(GameInput.Cancel);
            actPick = Loc.Get("journal.key.pick");
            actTab = Loc.Get("journal.key.tab");
            pinnedText = Loc.Get("journal.pinned");
            actClose = Loc.Get("journal.key.close");
            roundTitle = ResultFx.CanRound(title);
            BuildList();
        }

        private void BuildList()
        {
            StoryJournalRules.List(save, tab == 1, list);
            Cursor.Clamp(list.Count, Selectable);
            cardTitles.Clear();
            cardTodos.Clear();
            cardNew.Clear();
            foreach (var q in list)
            {
                cardTitles.Add(Loc.Get(q.TitleKey));
                cardTodos.Add(QuestText.Todo(q));
                cardNew.Add(StoryJournalRules.IsNew(save, q));
            }
            emptyText = Loc.Get(tab == 1 ? "journal.empty.done" : "journal.empty.going");
            BuildDetail();
        }

        private void BuildDetail()
        {
            info = null;
            canReplay = false;
            if (list.Count == 0) return;
            int i = Cursor.Index;
            if (i < first) first = i;
            if (i >= first + CardsShown) first = i - CardsShown + 1;
            var q = list[i];
            info = StoryJournalRules.Info(q.Id);
            canReplay = tab == 1 && StoryJournalRules.CanReplay(save, q);
            qTitle = cardTitles[i];
            roundQuest = ResultFx.CanRound(qTitle);
            qFrom = Loc.Format("journal.from", Loc.Get(info.GiverKey));
            var root = GameRoot.Instance; // 왼쪽 카드는 두 줄뿐이라 할 일만, 펼친 쪽에는 언제 가면 되는지까지 적는다
            qTodo = root == null ? cardTodos[i] : QuestText.TodoWithTime(save, q, root.Day.NextSlot, root.Current == GameScreen.Habitat);
            qCount = q.Need > 0 ? Loc.Format("journal.count", q.Count, q.Need) : null;
            qRumor = QuestText.Rumor(save, q);
            StoryJournalRules.Past(save, q, pastKeys);
            pastTexts.Clear();
            foreach (var k in pastKeys) pastTexts.Add(Loc.Get(k));
            StoryJournalRules.MarkSeen(save, q); // 펼쳐 봤으니 "새 단서"는 다음에 열 때부터 사라진다(지금은 목록에 남아 무엇이 새 것인지 보인다)
            RefreshPin();
        }

        private void RefreshPin()
        {
            QuestStatus p;
            pinnedId = StoryJournalRules.Pinned(save, pinBuffer, out p) ? p.Id : null;
            pinnedHere = list.Count > 0 && pinnedId == list[Cursor.Index].Id;
            // 단추와 키 안내에는 지금 상태가 아니라 누르면 일어날 일을 적는다(이미 떠 있는데 "화면에 띄움"이라 이상하다는 지적). 상태는 pinnedText와 목록의 핀이 알린다.
            pinText = Loc.Get(pinnedHere ? "journal.unpin" : "journal.pin");
            actPin = Loc.Get(pinnedHere ? "journal.key.unpin" : "journal.key.pin");
        }

        protected override void OnCursorMoved() { BuildDetail(); }

        /// <summary>Enter: 고른 이야기를 화면 구석에 띄우거나 내린다.</summary>
        protected override void Activate(int index)
        {
            if (tab == 1)
            {
                if (canReplay) BrambleSong.Story.StoryDirector.Replay(save, list[index].Id);
                return;
            }
            StoryJournalRules.TogglePin(save, list[index].Id, pinBuffer);
            UiAudio.Play(UiSfx.Confirm);
            RefreshPin();
        }

        protected override void OnMouseClick(int index, Vector2 logical)
        {
            UiAudio.Play(UiSfx.Move);
            BuildDetail();
        }

        protected override bool OnMouseClickOutside(Vector2 p)
        {
            for (int i = 0; i < 2; i++)
                if (TabRect(i).Contains(p.x, p.y)) { SetTab(i); return true; }
            if ((tab == 0 || canReplay) && list.Count > 0 && PinRect.Contains(p.x, p.y)) { Activate(Cursor.Index); return true; }
            // 책 밖을 누르면 닫는다.
            if (!At(0, 0, BookW, BookH).Contains(p.x, p.y)) { Back(); return true; }
            return false;
        }

        private void SetTab(int i)
        {
            if (tab == i) return;
            tab = i;
            first = 0;
            Cursor.Set(0);
            UiAudio.Play(UiSfx.Move);
            BuildList();
        }

        public override void Tick()
        {
            if (PlayInput.Journal) { Back(); return; }
            if (GameInput.TabPrev.WasPressedThisFrame()) { SetTab(0); return; }
            if (GameInput.TabNext.WasPressedThisFrame()) { SetTab(1); return; }
            base.Tick();
        }

        // ---------- 그리기 ----------

        public override void Draw()
        {
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            float s = MenuDraw.Scale;
            Rect left = MenuDraw.ToScreen(At(0, 0, BookW / 2, BookH)), right = MenuDraw.ToScreen(At(BookW / 2, 0, BookW - BookW / 2, BookH));
            right.xMin = left.xMax; // 두 쪽 사이에 실금이 보이지 않게
            var book = Rect.MinMaxRect(left.x, left.y, right.xMax, right.yMax);
            HudZones.Mark(book);
            if (!UiParts.Draw(UiPart.PageLeft, left, s) || !UiParts.Draw(UiPart.PageRight, right, s)) UiSkin.Frame(book, s);

            DrawLeft(s);
            if (info != null) DrawRight(s);
            DrawKeys();
        }

        private void DrawLeft(float s)
        {
            var band = MenuDraw.ToScreen(At(LeftX + 28, 26, LeftW - 56, 50));
            UiParts.Draw(UiPart.Banner, band, s);
            var ts = ResultFx.RoundStyle(roundTitle ? 22 : 18, TextAnchor.MiddleCenter, roundTitle);
            band.y += 3 * s; // 양 끝 말뚝이 위로 솟아 있어 천의 가운데는 그림 가운데보다 조금 아래다
            UiSkin.OutlinedLabel(band, title, ts, UiSkin.TextOnDark, s * 0.5f);

            for (int i = 0; i < 2; i++)
            {
                var r = MenuDraw.ToScreen(TabRect(i));
                bool on = tab == i;
                if (!UiParts.Draw(i == 0 ? UiPart.TabGreen : UiPart.TabBlue, r, s, 1f, on ? 1f : 0.45f)) UiSkin.ThinFrame(r, s, on ? UiSkin.Selected : UiSkin.NoteFill);
                UiSkin.Label(r, i == 0 ? tabGoing : tabDone, Hud.Style(12, TextAnchor.MiddleCenter, on), on ? UiSkin.TextOnDark : UiSkin.Text);
            }

            if (list.Count == 0)
            {
                Wrapped(MenuDraw.ToScreen(At(LeftX + 10, CardY + 14, LeftW - 20, 80)), emptyText, UiSkin.Dim, TextAnchor.UpperCenter);
            }
            int last = Mathf.Min(list.Count, first + CardsShown);
            for (int i = first; i < last; i++) DrawCard(i, s);
            // 목록이 짧으면 남은 자리에 덩굴 장식을 둔다.
            if (last - first <= 2) UiParts.Icon(UiPart.Vine, MenuDraw.ToScreen(At(LeftX + 40, Bottom - 74, LeftW - 80, 66)));
            else if (first > 0 || last < list.Count) UiSkin.Label(MenuDraw.ToScreen(At(LeftX, Bottom - 16, LeftW, 16)), "▲ ▼", Hud.Style(10, TextAnchor.MiddleCenter), UiSkin.Dim);
        }

        private void DrawCard(int i, float s)
        {
            var r = MenuDraw.ToScreen(ItemRect(i));
            bool on = i == Cursor.Index;
            if (!UiParts.Draw(on ? UiPart.NoteOn : UiPart.Note, r, s)) UiSkin.ThinFrame(r, s, on ? UiSkin.Selected : UiSkin.NoteFill);
            var card = StoryJournalRules.Info(list[i].Id);
            UiParts.Icon(card.Icon, new Rect(r.x + 9 * s, r.y + 14 * s, 32 * s, 32 * s));
            float x = r.x + 50 * s, w = r.xMax - 12 * s - x;
            if (list[i].Id == pinnedId) UiSkin.Icon(new Rect(r.x + 7 * s, r.y + 7 * s, 12 * s, 12 * s), UiIcon.Pin, UiSkin.Good); // 화면 구석에 떠 있는 이야기
            float badge = 0f;
            if (cardNew[i])
            {
                var ns = Hud.Style(10, TextAnchor.MiddleRight, true);
                string mark = list[i].Done ? newDoneText : newText;
                badge = Hud.TextWidth(mark, ns) + 4 * s;
                UiSkin.Label(new Rect(x + w - badge, r.y + 8 * s, badge, 16 * s), mark, ns, UiSkin.Warn);
            }
            var ts = Hud.Style(12, TextAnchor.MiddleLeft, true);
            if (Hud.TextWidth(cardTitles[i], ts) > w - badge) ts = Hud.Style(10, TextAnchor.MiddleLeft, true);
            UiSkin.Label(new Rect(x, r.y + 8 * s, w - badge, 16 * s), cardTitles[i], ts, UiSkin.Text);
            Wrapped(new Rect(x, r.y + 25 * s, w, 32 * s), cardTodos[i], UiSkin.Dim, TextAnchor.UpperLeft);
        }

        private void DrawRight(float s)
        {
            var q = list[Cursor.Index];
            var art = MenuDraw.ToScreen(At(RightX, ArtY, RightW, ArtH));
            UiSkin.Fill(new Rect(art.x - s, art.y - s, art.width + 2 * s, art.height + 2 * s), UiSkin.WoodLight);
            var tex = UiParts.Texture(info.Art);
            if (tex != null) GUI.DrawTexture(art, tex, ScaleMode.ScaleAndCrop);
            if (q.Done) UiParts.Icon(UiPart.Done, new Rect(info.DoneOnLeft ? art.x + 8 * s : art.xMax - 78 * s, art.y + 14 * s, 70 * s, 78 * s));

            float x = art.x, w = art.width, y = art.yMax + 5 * s;
            var qs = ResultFx.RoundStyle(roundQuest ? 20 : 16, TextAnchor.MiddleLeft, roundQuest);
            UiSkin.Label(new Rect(x, y, w, 24 * s), qTitle, qs, UiSkin.Text);
            y += 24 * s;
            UiSkin.Label(new Rect(x, y, w, 16 * s), qFrom, Hud.Style(11, TextAnchor.MiddleLeft), UiSkin.Dim);
            if (tab == 0 && pinnedHere)
            {
                // 떠 있다는 상태는 단추가 아니라 제목 아래 줄 오른쪽에 적는다(단추는 늘 같은 나무색). 단추 옆은 글이 긴 언어에서 "? ? ?" 줄과 겹친다.
                var st = Hud.Style(11, TextAnchor.MiddleRight);
                float tw = Hud.TextWidth(pinnedText, st) + 2 * s;
                UiSkin.Icon(new Rect(x + w - tw - 15 * s, y + 2 * s, 12 * s, 12 * s), UiIcon.Pin, UiSkin.Good);
                UiSkin.Label(new Rect(x + w - tw, y, tw, 16 * s), pinnedText, st, UiSkin.Good);
            }
            y += 19 * s;

            float end = MenuDraw.ToScreen(PinRect).y - 4 * s;
            if (!q.Done)
            {
                // 지금 할 일: 금빛 쪽지. 글 높이에 맞춰 늘어난다.
                float iw = w - 20 * s;
                float th = Height(qTodo, 12, iw);
                var box = new Rect(x, y, w, 28 * s + th);
                if (!UiParts.Draw(UiPart.NoteOn, box, s)) UiSkin.ThinFrame(box, s, UiSkin.Selected);
                UiSkin.Label(new Rect(x + 10 * s, y + 6 * s, iw, 14 * s), headTodo, Hud.Style(10, TextAnchor.MiddleLeft, true), UiSkin.Accent);
                Wrapped(new Rect(x + 10 * s, y + 21 * s, iw, th), qTodo, UiSkin.Text, TextAnchor.UpperLeft, 12);
                y = box.yMax + 5 * s;
                if (qCount != null)
                {
                    float sx = x;
                    for (int i = 0; i < q.Need; i++)
                    {
                        var slot = new Rect(sx, y, 28 * s, 28 * s);
                        if (!UiParts.Draw(UiPart.Slot, slot, s, 0.7f)) UiSkin.ThinFrame(slot, s, UiSkin.NoteFill);
                        UiParts.Icon(info.Icon, new Rect(slot.x + 4 * s, slot.y + 4 * s, 20 * s, 20 * s), i >= q.Count);
                        sx += 32 * s;
                    }
                    UiSkin.Label(new Rect(sx + 4 * s, y, 80 * s, 28 * s), qCount, Hud.Style(12, TextAnchor.MiddleLeft, true), UiSkin.Text);
                    y += 33 * s;
                }
            }
            if (qRumor != null)
            {
                UiSkin.Label(new Rect(x, y, w, 14 * s), headRumor, Hud.Style(10, TextAnchor.MiddleLeft, true), UiSkin.Accent);
                float rh = Height(qRumor, 11, w - 10 * s);
                UiSkin.Fill(new Rect(x + 1 * s, y + 16 * s, 2 * s, rh), UiSkin.Line); // 들은 말은 왼쪽 줄로 인용처럼
                Wrapped(new Rect(x + 10 * s, y + 16 * s, w - 10 * s, rh), qRumor, UiSkin.Text, TextAnchor.UpperLeft);
                y += 20 * s + rh;
            }

            // 지나온 이야기: 자리가 모자라면 가장 오래된 줄부터 뺀다(쪽 아래 단추를 덮지 않게).
            UiSkin.Label(new Rect(x, y, w, 14 * s), headPast, Hud.Style(10, TextAnchor.MiddleLeft, true), UiSkin.Accent);
            y += 15 * s;
            float row = 16 * s;
            int fit = Mathf.Max(1, Mathf.FloorToInt((end - y) / row) - (q.Done ? 0 : 1));
            var ps = Hud.Style(11, TextAnchor.MiddleLeft);
            for (int i = Mathf.Max(0, pastTexts.Count - fit); i < pastTexts.Count; i++)
            {
                UiSkin.Icon(new Rect(x, y + 2 * s, 12 * s, 12 * s), UiIcon.Check, UiSkin.Good);
                UiSkin.Label(new Rect(x + 17 * s, y, w - 17 * s, row), pastTexts[i], ps, UiSkin.Text);
                y += row;
            }
            if (!q.Done) UiSkin.Label(new Rect(x + 17 * s, y, w - 17 * s, row), "? ? ?", ps, UiSkin.Dim);

            if (tab == 0 || canReplay)
            {
                var pr = MenuDraw.ToScreen(PinRect);
                bool hover = pr.Contains(Event.current.mousePosition);
                if (!UiSkin.Plank(pr, s, hover ? UiPart.ButtonHover : UiPart.Button)) UiSkin.ThinFrame(pr, s, UiSkin.RoleWood);
                UiSkin.Label(pr, canReplay ? replayText : pinText, Hud.Style(12, TextAnchor.MiddleCenter, true), UiSkin.TextOnDark);
            }
        }

        private void DrawKeys()
        {
            int h = MenuDraw.LogicalHeight;
            MenuDraw.KeyStrip(new UiRect(0, h - KeyBarH, MenuDraw.LogicalWidth, KeyBarH));
            int x = 12, y = h - KeyBarH + 6;
            x = MenuDraw.KeyHint(x, y, "↑↓", actPick);
            x = MenuDraw.KeyHint(x, y, keyTab, actTab);
            if (tab == 0 && list.Count > 0) x = MenuDraw.KeyHint(x, y, keyPin, actPin);
            else if (canReplay) x = MenuDraw.KeyHint(x, y, keyPin, actReplay);
            MenuDraw.KeyHint(x, y, keyClose, actClose);
        }

        private static float Height(string text, int size, float w)
        {
            var st = Hud.Style(size, TextAnchor.UpperLeft);
            bool wrap = st.wordWrap;
            st.wordWrap = true;
            float h = Hud.TextHeight(text, st, w);
            st.wordWrap = wrap;
            return h;
        }

        private static void Wrapped(Rect r, string text, Color color, TextAnchor anchor, int size = 11)
        {
            var st = Hud.Style(size, anchor);
            bool wrap = st.wordWrap;
            st.wordWrap = true;
            UiSkin.Label(r, text, st, color);
            st.wordWrap = wrap; // 스타일은 여러 화면이 같이 쓴다
        }
    }
}
