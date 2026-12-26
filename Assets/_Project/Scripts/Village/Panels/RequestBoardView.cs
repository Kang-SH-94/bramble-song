// 역할: 의뢰 게시판 화면(화면 전체). 이웃 사진이 붙은 의뢰 쪽지를 코르크판에 꽂아 두고, 고른 의뢰 하나만 오른쪽 액자에 크게 보여 준다.
//       건네고 나면 같은 액자에서 이웃이 고맙다고 하고, 하트가 하나 차오르고, 받은 것이 보인다.
// 붙이는 곳: 없음 (일반 C# 클래스). RequestPanel이 그리고, 눌린 일을 받아 처리한다. 배치는 RequestBoardLayout, 규칙은 RequestRules·FriendshipRules.
// 왜: 누가 무엇을 부탁하는지가 작은 글줄이라 읽지 않게 된다(사용자 지적). 얼굴과 물건 그림, 모은 수만으로 알 수 있게 한다.
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Village
{
    public enum BoardAction { None = 0, Give = 1, Swap = 2, Friends = 3, Records = 4, Leave = 5 }

    public sealed class RequestBoardView
    {
        private const int Slots = RequestBoardLayout.Notes;
        private const float PopSeconds = 0.5f; // 새 하트가 커졌다 자리 잡는 시간
        private static readonly Color PickGlow = new Color(1f, 0.86f, 0.5f, 1f), PaperShade = new Color(0.1f, 0.05f, 0.02f, 0.28f);
        private static readonly string[] HappyPictures = { "mouse", "bird" }; // 기분 좋은 라비 의뢰 그림: 처음 만나는 두 종

        private RequestBoardLayout layout;
        private int layoutW, layoutH;
        private int count;
        private bool swapArmed;

        /// <summary>고른 쪽지. -1이면 아무것도 고르지 않았다(건넨 뒤 인사를 보는 중이거나 의뢰가 없다).</summary>
        public int Selected { get; private set; }

        // 글은 저장 값이 바뀔 때만 다시 만든다(OnGUI는 한 프레임에 여러 번 불린다).
        private readonly RequestData[] shown = new RequestData[Slots];
        private readonly string[] people = new string[Slots], shorts = new string[Slots], goals = new string[Slots], counts = new string[Slots];
        private readonly bool[] ready = new bool[Slots];
        private readonly RewardCell[][] rewards = new RewardCell[Slots][];
        private readonly int[] rewardCount = new int[Slots];
        private string title, coins, leaveText, giveText, swapText, swapAsk, swapNote, swapUsed, readyText, emptyText, friendsText, recordsText, newRecords, rewardHead, gotHead;
        private bool swappedToday;

        // 건넨 뒤 인사
        private int thanksOf = -1, thanksHearts, thanksCount;
        private bool thanksGrew;
        private float thanksAt;
        private string thanksName, thanksText, thanksUp;
        private readonly RewardCell[] thanksCells = new RewardCell[RequestBoardLayout.MaxRewards];

        public RequestBoardView()
        {
            for (int i = 0; i < Slots; i++) rewards[i] = new RewardCell[RequestBoardLayout.MaxRewards];
        }

        /// <summary>창을 열 때: 건넬 수 있는 의뢰를 먼저 골라 둔다.</summary>
        public void Open(SaveData save)
        {
            thanksOf = -1;
            swapArmed = false;
            Rebuild(save);
            Pick();
        }

        private void Pick()
        {
            Selected = count > 0 ? 0 : -1;
            for (int i = count - 1; i >= 0; i--) if (ready[i]) Selected = i;
        }

        public void Rebuild(SaveData save)
        {
            title = VillageText.Get("village.board.name", "의뢰 게시판");
            coins = save.Coins.ToString();
            leaveText = VillageText.Get("cabin.leave", "나가기");
            giveText = VillageText.Get("village.board.give", "건네기");
            swapText = VillageText.Get("village.board.change_to", "다른 의뢰로 바꾸기");
            swapAsk = VillageText.Get("village.board.change_ask", "한 번 더 누르면 바꿔요");
            swapNote = VillageText.Get("village.board.change_note", "이 의뢰가 사라지고 새 의뢰가 붙어요. 하루에 한 번만 할 수 있어요");
            swapUsed = VillageText.Get("village.board.change_done", "내일 또 바꿀 수 있어요");
            readyText = VillageText.Get("village.board.ready_tag", "다 됐어요");
            emptyText = VillageText.Get("village.board.empty", "붙은 의뢰가 없어요. 내일 아침에 새 의뢰가 붙어요");
            friendsText = VillageText.Get("village.tab.friends", "이웃 친밀도");
            recordsText = VillageText.Get("village.tab.milestones", "수집 기록");
            rewardHead = VillageText.Get("village.board.rewards", "받는 것");
            gotHead = VillageText.Get("village.board.got", "받은 것");
            int claim = MilestoneRules.ClaimableCount(save);
            newRecords = claim > 0 ? claim.ToString() : null;
            swappedToday = RequestRules.SwappedToday(save);
            count = Mathf.Min(Slots, save.Requests.Count);
            for (int i = 0; i < count; i++) BuildNote(save, i);
            if (Selected >= count) Selected = count - 1;
        }

        private void BuildNote(SaveData save, int i)
        {
            var r = shown[i] = save.Requests[i];
            people[i] = VillageText.Get("request.giver." + r.Giver, "마을 사람");
            shorts[i] = VillageText.Get("request.short." + r.Giver, people[i]);
            goals[i] = RequestPanel.Goal(r);
            counts[i] = Mathf.Min(RequestRules.Progress(save, r), r.Amount) + "/" + r.Amount;
            ready[i] = RequestRules.CanComplete(save, r);
            var cells = rewards[i];
            int n = 0;
            cells[n++] = BoardPictures.Coins(r.RewardCoins);
            if (r.RewardMaterialAmount > 0) cells[n++] = BoardPictures.Material(r.RewardMaterial, r.RewardMaterialAmount);
            FriendGift gift;
            int left = FriendshipRules.LeftToGift(save, (NeighborId)r.Giver, out gift);
            if (left > 0) cells[n++] = Friendship(); // 친밀도가 다 찬 이웃은 더 오르지 않는다
            if (left == 1) cells[n++] = new RewardCell { Mark = UiIcon.Gift, MarkColor = UiSkin.AccentFill, Text = VillageText.Get("village.board.gift", "선물") };
            rewardCount[i] = n;
        }

        private static RewardCell Friendship()
        {
            return new RewardCell { Picture = "Ranch/heart", Text = VillageText.Format("village.friend.up", "친밀도 +{0}", FriendshipRules.HeartsPerRequest) };
        }

        /// <summary>의뢰를 건넨 직후 부른다. grew = 이번에 친밀도가 올랐는지, tier &gt; 0 = 선물도 받음.</summary>
        public void Thank(SaveData save, RequestData r, bool grew, int tier, FriendGift gift)
        {
            swapArmed = false;
            if (BoardPictures.Person(r.Giver) == null) { Rebuild(save); Pick(); return; } // 옛 저장의 모르는 의뢰인
            var id = (NeighborId)r.Giver;
            thanksOf = r.Giver;
            thanksGrew = grew;
            thanksAt = Time.unscaledTime;
            thanksHearts = FriendshipRules.Hearts(save, id);
            thanksName = NeighborText.Name(id);
            thanksText = VillageText.Get("village.board.thanks", "고마워요!");
            thanksUp = grew ? VillageText.Format("village.friend.up", "친밀도 +{0}", FriendshipRules.HeartsPerRequest)
                : VillageText.Format("village.friend.value", "친밀도 {0}/{1}", thanksHearts, FriendshipRules.MaxHearts);
            thanksCount = 0;
            int giftCoins = tier > 0 ? gift.Coins : 0;
            thanksCells[thanksCount++] = BoardPictures.Coins(r.RewardCoins + giftCoins);
            if (r.RewardMaterialAmount > 0) thanksCells[thanksCount++] = BoardPictures.Material(r.RewardMaterial, r.RewardMaterialAmount);
            if (tier > 0 && gift.Amount > 0) thanksCells[thanksCount++] = BoardPictures.Material(gift.Material, gift.Amount);
            Selected = -1;
        }

        public BoardAction Draw()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (layout == null || layoutW != w || layoutH != h) layout = RequestBoardLayout.For(layoutW = w, layoutH = h);
            var l = layout;
            RanchMeadowView.DrawBack(0.72f);
            DrawCork(l.Board);
            for (int i = 0; i < count; i++) if (i != Selected) DrawNote(l, i);
            if (Selected >= 0) DrawNote(l, Selected); // 고른 쪽지를 맨 위에
            if (count == 0) DrawEmpty(l.Empty);
            GladeGui.Sign(l.SignX, l.SignY, title);
            WorkshopWallView.DrawCoins(l.Coins, coins);
            CabinRoomView.IconButton(l.Friends, friendsText, "Ranch/heart", 18, UiPart.Button, 16);
            CabinRoomView.IconButton(l.Records, recordsText, "Market/medal", 20, UiPart.Button, 16);
            if (newRecords != null) GladeGui.NewTag(l.Records.Right - 34, l.Records.Y - 5, newRecords, 16);
            if (Selected >= 0) DrawPicked(l);
            else if (thanksOf >= 0) DrawThanks(l);
            if (CabinRoomView.BackKey(w, h, leaveText)) return BoardAction.Leave;

            for (int i = 0; i < count; i++)
                if (CabinRoomView.Pressed(l.Note[i]) && i != Selected)
                {
                    Selected = i;
                    swapArmed = false;
                    AudioService.PlaySfx(SoundKeys.UiTab);
                }
            if (CabinRoomView.Pressed(l.Friends)) return BoardAction.Friends;
            if (CabinRoomView.Pressed(l.Records)) return BoardAction.Records;
            if (Selected < 0) return BoardAction.None;
            if (ready[Selected] && CabinRoomView.Pressed(l.Go)) return BoardAction.Give;
            if (!swappedToday && CabinRoomView.Pressed(l.Swap))
            {
                if (swapArmed) { swapArmed = false; return BoardAction.Swap; }
                swapArmed = true; // 의뢰가 사라지는 일이라 두 번 눌러야 한다
                AudioService.PlaySfx(SoundKeys.UiArm);
            }
            return BoardAction.None;
        }

        // ---------- 코르크판과 쪽지 ----------

        private static void DrawCork(UiRect c)
        {
            HudZones.Mark(MenuDraw.ToScreen(c));
            MenuDraw.Fill(new UiRect(c.X - 13, c.Y - 13, c.W + 26, c.H + 26), UiSkin.Outline);
            MenuDraw.Fill(new UiRect(c.X - 12, c.Y - 12, c.W + 24, c.H + 24), UiSkin.Wood);
            MenuDraw.Fill(new UiRect(c.X - 12, c.Y - 12, c.W + 24, 2), UiSkin.WoodLight);
            MenuDraw.Fill(new UiRect(c.X - 1, c.Y - 1, c.W + 2, c.H + 2), UiSkin.WoodDark);
            MenuDraw.Fill(c, UiSkin.Cork);
            // 코르크 알갱이: 자리는 늘 같다(번호에서 셈한다)
            for (int i = 0; i < 90; i++) MenuDraw.Fill(new UiRect(c.X + 4 + i * 197 % (c.W - 10), c.Y + 6 + i * 131 % (c.H - 12), 2 + i % 3, 1), i % 3 == 0 ? UiSkin.CorkLight : UiSkin.CorkDark);
            MenuDraw.Fill(new UiRect(c.X, c.Y, c.W, 5), UiSkin.ShelfShade);
        }

        private void DrawNote(RequestBoardLayout l, int i)
        {
            if (Event.current.type != EventType.Repaint) return;
            float s = MenuDraw.Scale;
            var u = l.Note[i];
            var r = MenuDraw.ToScreen(u);
            bool on = i == Selected, hover = r.Contains(Event.current.mousePosition);
            if (on || hover) ResultFx.Glow(new Rect(r.x - 34 * s, r.y - 40 * s, r.width + 68 * s, r.height + 80 * s), PickGlow, on ? 2.4f : 1.1f);
            var before = GUI.matrix;
            GUIUtility.RotateAroundPivot(RequestBoardLayout.Tilt[i], new Vector2(r.center.x, r.y)); // 핀을 가운데로 기운다
            UiSkin.Fill(new Rect(r.x + 3 * s, r.y + 6 * s, r.width, r.height), PaperShade);
            float edge = (on ? 2.4f : 1.2f) * s;
            UiSkin.Fill(new Rect(r.x - edge, r.y - edge, r.width + 2 * edge, r.height + 2 * edge), on ? UiSkin.AccentFill : UiSkin.Line);
            UiSkin.Fill(r, UiSkin.PaperNote);
            var photo = new Rect(r.x + 14 * s, r.y + 16 * s, r.width - 28 * s, 112 * s);
            UiSkin.Fill(new Rect(photo.x - 1.5f * s, photo.y - 1.5f * s, photo.width + 3 * s, photo.height + 3 * s), UiSkin.Line);
            UiSkin.Fill(photo, UiSkin.PhotoMeadow);
            BoardPictures.DrawBust(photo, shown[i].Giver);
            GladeGui.Big(new UiRect(u.X + 10, u.Y + 132, u.W - 20, 24), shorts[i], 17, UiSkin.Accent, TextAnchor.MiddleCenter);
            DrawWish(new Rect(r.x + 28 * s, r.y + 160 * s, r.width - 56 * s, 58 * s), shown[i]);
            DrawCount(new Rect(r.x + 14 * s, r.y + 226 * s, r.width - 28 * s, 24 * s), ready[i] ? readyText : counts[i], ready[i]);
            // 빨간 핀
            UiSkin.Round(new Rect(r.center.x - 8.5f * s, r.y - 8 * s, 17 * s, 17 * s), 8.5f * s, UiSkin.PinEdge);
            UiSkin.Round(new Rect(r.center.x - 7 * s, r.y - 6.5f * s, 14 * s, 14 * s), 7 * s, UiSkin.RoleGo);
            UiSkin.Round(new Rect(r.center.x - 4.5f * s, r.y - 4.5f * s, 5 * s, 5 * s), 2.5f * s, UiSkin.PinShine);
            GUI.matrix = before;
        }

        /// <summary>부탁한 것의 그림: 재료, 보고 싶은 라비, 먹이, 기분 좋은 라비들.</summary>
        private static void DrawWish(Rect r, RequestData q)
        {
            switch (q.Kind)
            {
                case RequestKind.DeliverMaterial:
                    VillageGui.Icon(r, VillageGui.MaterialIcon(q.Material), 8);
                    break;
                case RequestKind.ShowMonster:
                    PictureCache.DrawFit(r, PictureCache.Get(LabiPickerScreen.FrontPath(q.SpeciesId), LabiPickerScreen.AlertPath(q.SpeciesId)), Color.white);
                    break;
                case RequestKind.FeedMonsters:
                    PictureCache.DrawFit(r, PictureCache.Get("Ranch/food_berry"), Color.white);
                    break;
                default:
                    float half = r.width / 2;
                    for (int i = 0; i < HappyPictures.Length; i++)
                        PictureCache.DrawFit(new Rect(r.x + i * half, r.y, half, r.height), PictureCache.Get(LabiPickerScreen.HappyPath(HappyPictures[i])), Color.white);
                    break;
            }
        }

        private static void DrawCount(Rect at, string text, bool done)
        {
            float s = MenuDraw.Scale;
            var st = MenuDraw.Style(1, TextAnchor.MiddleLeft);
            float tw = Mathf.Min(Hud.TextWidth(text, st), at.width - 24 * s), w = tw + 24 * s;
            var t = new Rect(at.center.x - w / 2, at.y, w, at.height);
            UiSkin.Round(t, 11 * s, done ? UiSkin.SwitchOnEdge : UiSkin.Line);
            if (!done) UiSkin.Round(new Rect(t.x + 1.3f * s, t.y + 1.3f * s, t.width - 2.6f * s, t.height - 2.6f * s), 9.7f * s, UiSkin.PanelFill);
            WorkshopWallView.FitScreen(new Rect(t.x + 12 * s, t.y, tw + 3 * s, t.height), text, done ? UiSkin.TextOnDark : UiSkin.Text);
        }

        private void DrawEmpty(UiRect r)
        {
            GladeGui.Paper(r, false);
            HudZones.Mark(MenuDraw.ToScreen(r));
            UiParts.Draw(UiPart.Letter, MenuDraw.ToScreen(new UiRect(r.X + r.W / 2 - 32, r.Y + 12, 64, 46)), MenuDraw.Scale);
            GladeGui.TwoLines(new UiRect(r.X + 20, r.Y + 68, r.W - 40, 40), emptyText, UiSkin.Text);
        }

        // ---------- 고른 의뢰 ----------

        private void DrawPicked(RequestBoardLayout l)
        {
            int i = Selected;
            GladeGui.Frame(l.Frame);
            GladeGui.Big(l.Name, people[i], 21, UiSkin.Accent, TextAnchor.MiddleCenter);
            PictureCache.DrawFit(MenuDraw.ToScreen(l.Person), PictureCache.Get(BoardPictures.Person(shown[i].Giver)), Color.white);
            DrawWish(MenuDraw.ToScreen(l.Item), shown[i]);
            GladeGui.Big(l.Count, counts[i], 20, ready[i] ? UiSkin.Good : UiSkin.Accent, TextAnchor.MiddleCenter);
            GladeGui.Fit(l.Goal, goals[i], UiSkin.Text);
            if (!swapArmed) GladeGui.Head(l.RewardHead.X, l.RewardHead.Y, l.RewardHead.W, rewardHead);
            if (swapArmed) GladeGui.TwoLines(l.SwapNote, swapNote, UiSkin.Warn);
            else for (int k = 0; k < rewardCount[i]; k++) BoardPictures.DrawReward(l.Reward(k, rewardCount[i], false), rewards[i][k]);
            CabinRoomView.IconButton(l.Go, giveText, null, 0, ready[i] ? UiPart.ButtonGo : UiPart.ButtonLock, 20);
            CabinRoomView.IconButton(l.Swap, swappedToday ? swapUsed : swapArmed ? swapAsk : swapText, null, 0, swappedToday ? UiPart.ButtonLock : swapArmed ? UiPart.ButtonOn : UiPart.Button, 14);
        }

        private void DrawThanks(RequestBoardLayout l)
        {
            float s = MenuDraw.Scale;
            GladeGui.Frame(l.Frame);
            GladeGui.Big(l.Name, thanksName, 21, UiSkin.Accent, TextAnchor.MiddleCenter);
            var p = MenuDraw.ToScreen(l.ThanksPerson);
            ResultFx.Glow(new Rect(p.x - 20 * s, p.y - 10 * s, p.width + 40 * s, p.height + 20 * s), PickGlow, 1.8f);
            PictureCache.DrawFit(p, PictureCache.Get(BoardPictures.Person(thanksOf)), Color.white);
            GladeGui.Big(l.ThanksText, thanksText, 20, UiSkin.Good, TextAnchor.MiddleCenter);
            float t = Mathf.Clamp01((Time.unscaledTime - thanksAt) / PopSeconds);
            var h = MenuDraw.ToScreen(l.Hearts);
            FriendshipBoard.Hearts(h.x, h.y, thanksHearts, thanksGrew ? thanksHearts - 1 : -1, t);
            GladeGui.Fit(l.HeartText, thanksUp, UiSkin.Text);
            GladeGui.Head(l.ThanksHead.X, l.ThanksHead.Y, l.ThanksHead.W, gotHead);
            for (int k = 0; k < thanksCount; k++) BoardPictures.DrawReward(l.Reward(k, thanksCount, true), thanksCells[k]);
        }
    }
}
