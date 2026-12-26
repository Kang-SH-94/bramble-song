// 역할: 마을 의뢰 게시판 창. 붙은 의뢰(최대 3개)를 카드로 보여 주고, 다 한 의뢰는 "건네기"로 보상을 받는다.
//       이웃 친밀도 탭과 감사 띠 그리기는 FriendshipBoard가 맡는다.
// 붙이는 곳: 없음 (일반 C# 클래스). VillageScreen이 게시판 앞에서 E를 누르면 연다. 규칙은 RequestRules(엔진 없는 코드).
using BrambleSong.Audio;
using BrambleSong.Logic.Sound;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class RequestPanel : VillagePanel
    {
        private const int Slots = RequestRules.MaxOpen;
        private const float CardH = 60, ButtonW = 96;

        private const int TabRequests = 0, TabFriends = 1, TabMilestones = 2;
        private readonly FriendshipBoard friends = new FriendshipBoard();

        public RequestPanel(VillageContext ctx) : base(ctx) { }

        /// <summary>처음 열 때 한 번 뜨는 도움말(TutorialFlow).</summary>
        public override TutorialSignal HelpSignal { get { return TutorialSignal.BoardOpened; } }

        public override string Title { get { return SceneEnabled && Tab == TabFriends ? VillageText.Get("village.tab.friends", "이웃 친밀도") : VillageText.Get("village.board.name", "의뢰 게시판"); } }

        protected override string HeaderThumb { get { return "village.board"; } }

        protected override string[] Tabs
        {
            // 새 화면에서는 탭 대신 아래 나무 단추로 여니 탭 줄이 없다.
            get { return SceneEnabled ? null : tabNames ?? (tabNames = new[] { VillageText.Get("village.tab.requests", "의뢰"), VillageText.Get("village.tab.friends", "이웃 친밀도"), VillageText.Get("village.tab.milestones", "수집 기록") }); }
        }

        // 탭 이름은 창을 열 때마다 다시 만든다(언어가 바뀌었을 수 있다). 그리기마다 새 배열을 만들지 않게 담아 둔다.
        private string[] tabNames;

        public override void Open()
        {
            base.Open();
            tabNames = null;
            friends.Clear();
            stamp = int.MinValue;
            sceneStamp = int.MinValue; // 언어를 바꾸고 다시 열어도 새 글이 나오게
            if (SceneEnabled) board.Open(Ctx.Save);
        }

        // ---------- 게시판 화면 ----------

        /// <summary>코르크판·메달 화면 스위치. 끄면 예전 탭 창(의뢰·친밀도·수집 기록)으로 돌아간다.</summary>
        public static readonly bool SceneEnabled = true;
        private const float SubBackBright = 0.4f; // 이웃 친밀도 창 뒤의 같은 풀밭은 어둡게
        private readonly RequestBoardView board = new RequestBoardView();
        private readonly MilestoneShelfView shelf = new MilestoneShelfView();
        private int sceneStamp = int.MinValue; // 예전 창의 stamp와 따로 둔다: 창 높이를 잴 때 그쪽이 먼저 바뀐다

        public override bool FullScreen { get { return SceneEnabled; } }

        public override void OnClosed()
        {
            base.OnClosed();
            if (SceneEnabled) PictureCache.ReleaseAll(); // 큰 그림(풀밭, 이웃, 라비)을 메모리에서 내린다
        }

        public override bool StepBack()
        {
            if (!SceneEnabled || Tab == TabRequests) return false;
            ShowTab(TabRequests);
            return true;
        }

        private void ShowTab(int tab)
        {
            if (tab == TabMilestones) shelf.Open(Ctx.Save);
            SelectTab(tab);
        }

        public override void Draw(Rect area, out bool closeRequested)
        {
            if (!SceneEnabled) { base.Draw(area, out closeRequested); return; }
            closeRequested = false;
            // 일시정지 메뉴가 위에 떠 있으면 그 메뉴의 빈 곳을 눌러도 뒤의 쪽지가 눌리지 않게 한다.
            var ui = BrambleSong.UI.UiRoot.Instance;
            if (ui != null && ui.Top != null && (Event.current.isMouse || Event.current.type == EventType.ScrollWheel)) return;
            if (Tab == TabFriends)
            {
                RanchMeadowView.DrawBack(SubBackBright);
                bool back;
                base.Draw(area, out back);
                if (back) StepBack();
                return;
            }
            int now = Stamp(Ctx.Save);
            if (now != sceneStamp) { sceneStamp = now; board.Rebuild(Ctx.Save); shelf.Rebuild(Ctx.Save); }
            if (Tab == TabMilestones) DrawShelf();
            else DrawBoard(out closeRequested);
        }

        private void DrawBoard(out bool closeRequested)
        {
            closeRequested = false;
            switch (board.Draw())
            {
                case BoardAction.Give: Rebuild(); Complete(board.Selected); break;
                case BoardAction.Swap: Rebuild(); Swap(board.Selected); break;
                case BoardAction.Friends: ShowTab(TabFriends); break;
                case BoardAction.Records: ShowTab(TabMilestones); break;
                case BoardAction.Leave: closeRequested = true; break;
            }
        }

        private void DrawShelf()
        {
            switch (shelf.Draw())
            {
                case ShelfAction.Claim: Claim(shelf.SelectedIndex); break;
                case ShelfAction.ClaimAll: ClaimAll(); break;
                case ShelfAction.Board: StepBack(); break;
            }
        }

        private static int Stamp(SaveData save)
        {
            int fed = 0, caught = 0;
            foreach (var m in save.Ranch) if (m.LastFedDay == save.Day) fed++;
            foreach (var e in save.Dex) if (e.Caught) caught++;
            unchecked { return (((((VillageGui.Stamp(save) * 31 + save.Requests.Count) * 31 + save.RequestsDone) * 31 + fed) * 31 + caught) * 31 + save.ClaimedMilestones.Count) * 31 + save.Threads; }
        }

        // 카드 글은 저장 값이 바뀔 때만 다시 만든다(OnGUI는 한 프레임에 여러 번 불린다).
        private int stamp = int.MinValue;
        private int count;
        private readonly RequestData[] shown = new RequestData[Slots];
        private readonly string[] givers = new string[Slots], goals = new string[Slots], progress = new string[Slots], icons = new string[Slots];
        private readonly string[] rewardMatTexts = new string[Slots], rewardMatIcons = new string[Slots], rewardCoinTexts = new string[Slots], rewardFriendTexts = new string[Slots];
        private readonly bool[] ready = new bool[Slots];
        private string emptyText, doneText, giveText, dropText, dropConfirmText, swapNote;
        private bool swappedToday;

        // 수집 기록 탭
        private const float MileH = 38;
        private readonly string[] mileNames = new string[MilestoneRules.All.Length], mileProgress = new string[MilestoneRules.All.Length];
        private readonly string[] mileIcons = new string[MilestoneRules.All.Length], mileRewardCoins = new string[MilestoneRules.All.Length];
        private readonly string[] mileRewardMat = new string[MilestoneRules.All.Length], mileRewardMatIcon = new string[MilestoneRules.All.Length];
        private readonly bool[] mileClaimable = new bool[MilestoneRules.All.Length], mileClaimed = new bool[MilestoneRules.All.Length];
        private string claimText, claimedText, claimAllText;
        // 보일 차례(받을 수 있는 것 맨 위, 받은 것 맨 아래). 저장 값이 바뀔 때만 다시 채운다.
        private readonly int[] mileOrder = new int[MilestoneRules.All.Length];
        private int mileClaimableCount;
        private const float ClaimAllH = 26;

        private void Rebuild()
        {
            var save = Ctx.Save;
            int now = Stamp(save);
            if (now == stamp) return;
            stamp = now;
            friends.Rebuild(save);
            count = Mathf.Min(Slots, save.Requests.Count);
            for (int i = 0; i < count; i++)
            {
                var r = save.Requests[i];
                shown[i] = r;
                givers[i] = VillageText.Get("request.giver." + r.Giver, "마을 사람");
                // 이번 의뢰로 선물까지 받게 되면 칩에 미리 알린다. 친밀도가 다 찬 이웃은 오르지 않으니 칩을 비운다.
                FriendGift nextGift;
                int left = FriendshipRules.LeftToGift(save, (NeighborId)r.Giver, out nextGift);
                rewardFriendTexts[i] = left <= 0 ? null : left == 1
                    ? VillageText.Format("village.friend.up_gift", "친밀도 +{0} · 선물도 받아요", FriendshipRules.HeartsPerRequest)
                    : VillageText.Format("village.friend.up", "친밀도 +{0}", FriendshipRules.HeartsPerRequest);
                goals[i] = Goal(r);
                icons[i] = Icon(r);
                int have = Mathf.Min(RequestRules.Progress(save, r), r.Amount);
                progress[i] = have + "/" + r.Amount;
                ready[i] = RequestRules.CanComplete(save, r);
                rewardCoinTexts[i] = r.RewardCoins.ToString();
                if (r.RewardMaterialAmount > 0)
                {
                    rewardMatIcons[i] = VillageGui.MaterialIcon(r.RewardMaterial);
                    rewardMatTexts[i] = VillageText.MaterialName(r.RewardMaterial) + " " + r.RewardMaterialAmount;
                }
                else
                {
                    rewardMatIcons[i] = null;
                    rewardMatTexts[i] = null;
                }
            }
            emptyText = VillageText.Get("village.board.empty", "붙은 의뢰가 없어요. 내일 아침에 새 의뢰가 붙어요");
            doneText = VillageText.Format("village.board.done", "지금까지 마친 의뢰 {0}개", save.RequestsDone);
            giveText = VillageText.Get("village.board.give", "건네기");
            dropText = VillageText.Get("village.board.swap", "다른 의뢰");
            swappedToday = RequestRules.SwappedToday(save);
            swapNote = swappedToday
                ? VillageText.Get("village.board.swap_used", "오늘은 의뢰를 바꿨어요. 내일 다시 바꿀 수 있어요")
                : VillageText.Get("village.board.swap_help", "\"다른 의뢰\"는 하루에 한 번, 의뢰 하나를 바로 바꿔 줘요");
            dropConfirmText = VillageText.Get("village.board.drop_confirm", "다시 누르기");
            claimText = VillageText.Get("village.board.claim", "받기");
            claimedText = VillageText.Get("village.board.claimed", "받았어요");
            MilestoneRules.DisplayOrder(save, mileOrder);
            mileClaimableCount = MilestoneRules.ClaimableCount(save);
            claimAllText = VillageText.Format("village.board.all_claim", "한번에 받기 ({0})", mileClaimableCount);
            for (int i = 0; i < MilestoneRules.All.Length; i++)
            {
                var d = MilestoneRules.All[i];
                int target = MilestoneRules.TargetOf(d);
                mileNames[i] = MilestoneName(d.Id, target);
                mileProgress[i] = Mathf.Min(MilestoneRules.Progress(save, d), target) + "/" + target;
                mileIcons[i] = MilestoneIcon(d.Id);
                mileClaimed[i] = MilestoneRules.IsClaimed(save, d.Id);
                mileClaimable[i] = MilestoneRules.CanClaim(save, d);
                mileRewardCoins[i] = d.RewardCoins.ToString();
                // 수집 기록은 재료 대신 실타래(옷장 꾸밈 재화)를 준다. 옛 표처럼 재료가 있으면 재료를 보여 준다.
                if (d.RewardAmount > 0)
                {
                    mileRewardMat[i] = VillageText.MaterialName(d.RewardMaterial) + " " + d.RewardAmount;
                    mileRewardMatIcon[i] = VillageGui.MaterialIcon(d.RewardMaterial);
                }
                else
                {
                    mileRewardMat[i] = d.RewardThreads > 0 ? VillageText.Format("wardrobe.threads", "실타래 {0}", d.RewardThreads) : null;
                    mileRewardMatIcon[i] = d.RewardThreads > 0 ? VillageGui.ThreadIcon : null;
                }
            }
        }

        internal static string MilestoneName(MilestoneId id, int target)
        {
            switch (id)
            {
                case MilestoneId.FirstFierce: return VillageText.Get("milestone.fierce", "사나운 라비 길들이기");
                case MilestoneId.AllInstruments: return VillageText.Get("milestone.instruments", "악기 셋 모두 갖기");
                case MilestoneId.Serenades10: return VillageText.Format("milestone.serenades", "저녁 연주 {0}번 하기", target);
                case MilestoneId.FriendsAll: return VillageText.Format("milestone.friends_all", "이웃 넷 모두와 친밀도 {0}", FriendshipRules.HeartsPerGift);
                case MilestoneId.BestFriend: return VillageText.Format("milestone.best_friend", "이웃 한 명과 친밀도 {0}", target);
                case MilestoneId.FirstVariant: return VillageText.Get("milestone.variant", "루미 라비 키우기");
                case MilestoneId.Requests5:
                case MilestoneId.Requests15: return VillageText.Format("milestone.requests", "의뢰 {0}개 마치기", target);
                case MilestoneId.SpeciesAll: return VillageText.Format("milestone.species_all", "순한 라비 {0}종 모두와 친해지기", target);
                default: return VillageText.Format("milestone.species", "라비 {0}종과 친해지기", target);
            }
        }

        private static string MilestoneIcon(MilestoneId id)
        {
            switch (id)
            {
                case MilestoneId.FirstFierce: return "monster.boar.idle.0";
                case MilestoneId.AllInstruments: return "icon.harp";
                case MilestoneId.Serenades10: return "icon.flute";
                case MilestoneId.FriendsAll: return "neighbor.soso.idle.0";
                case MilestoneId.BestFriend: return "neighbor.daon.idle.0";
                case MilestoneId.FirstVariant: return "monster.mouse.variant.idle.0";
                case MilestoneId.Requests5:
                case MilestoneId.Requests15: return "village.board";
                case MilestoneId.SpeciesAll: return "monster.deer.idle.0";
                case MilestoneId.Species7:
                case MilestoneId.Species10:
                case MilestoneId.Species20: return "monster.bear.idle.0";
                case MilestoneId.Species30:
                case MilestoneId.Species50:
                case MilestoneId.Species75:
                case MilestoneId.Species100: return "monster.deer.idle.0";
                case MilestoneId.Species5: return "monster.fox.idle.0";
                default: return "monster.mouse.idle.0";
            }
        }

        internal static string Goal(RequestData r)
        {
            switch (r.Kind)
            {
                case RequestKind.DeliverMaterial:
                    return VillageText.Format("request.deliver", "{0} {1}개 가져다주기", VillageText.MaterialName(r.Material), r.Amount);
                case RequestKind.ShowMonster:
                    return VillageText.Format("request.show", "목장에 {0} 데려오기", VillageText.MonsterName(r.SpeciesId));
                case RequestKind.FeedMonsters:
                    return VillageText.Format("request.feed", "오늘 라비 {0}마리에게 먹이 주기", r.Amount);
                default:
                    return VillageText.Format("request.happy", "기분 좋은 라비 {0}마리 키우기", r.Amount);
            }
        }

        private static string Icon(RequestData r)
        {
            switch (r.Kind)
            {
                case RequestKind.DeliverMaterial: return VillageGui.MaterialIcon(r.Material);
                case RequestKind.ShowMonster: return "monster." + r.SpeciesId + ".idle.0";
                case RequestKind.FeedMonsters: return "icon.berry";
                default: return "icon.sun";
            }
        }

        protected override float ContentHeight(float width)
        {
            Rebuild();
            float s = VillageGui.S;
            if (Tab == TabFriends) return friends.Height(width);
            if (Tab == TabMilestones) return (4 + (mileClaimableCount >= 2 ? ClaimAllH : 0) + MilestoneRules.All.Length * (MileH + 4)) * s;
            int rows = Mathf.Max(1, count);
            return (4 + (friends.HasThanks ? FriendshipBoard.ThanksH + 4 : 0) + rows * (CardH + 4) + 22 + 18) * s;
        }

        protected override void DrawContent(Rect r)
        {
            Rebuild();
            if (Tab == TabFriends)
            {
                friends.Draw(r);
                return;
            }
            if (Tab == TabMilestones)
            {
                DrawMilestones(r);
                return;
            }
            float s = VillageGui.S;
            float y = r.y + 4 * s;
            if (friends.HasThanks)
            {
                friends.DrawThanks(new Rect(r.x + 6 * s, y, r.width - 12 * s, FriendshipBoard.ThanksH * s));
                y += (FriendshipBoard.ThanksH + 4) * s;
            }
            if (count == 0)
            {
                var card = new Rect(r.x + 6 * s, y, r.width - 12 * s, CardH * s);
                VillageGui.Card(card);
                VillageGui.Label(new Rect(card.x + 10 * s, card.y, card.width - 20 * s, card.height), emptyText, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
                y = card.yMax + 4 * s;
            }
            for (int i = 0; i < count; i++)
            {
                var card = new Rect(r.x + 6 * s, y, r.width - 12 * s, CardH * s);
                VillageGui.Card(card, ready[i]);
                var well = new Rect(card.x + 8 * s, card.y + 8 * s, 44 * s, 44 * s);
                VillageGui.Well(well);
                VillageGui.Icon(well, icons[i], 2);

                float tx = well.xMax + 10 * s;
                var give = new Rect(card.xMax - (ButtonW + 8) * s, card.y + 8 * s, ButtonW * s, 22 * s);
                float tw = give.x - tx - 8 * s;
                VillageGui.Label(new Rect(tx, card.y + 4 * s, tw, 16 * s), givers[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Gold);
                // 목표 글 + 지금 얼마나 했는지(4/5). 다 하면 초록, 아니면 흐린 주황.
                float pw = VillageGui.TextWidth(progress[i], VillageGui.BodySize, true) + 6 * s;
                VillageGui.Label(new Rect(tx, card.y + 21 * s, tw - pw, 18 * s), goals[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true);
                VillageGui.Label(new Rect(tx + tw - pw, card.y + 21 * s, pw, 18 * s), progress[i], VillageGui.BodySize, TextAnchor.MiddleRight, true, ready[i] ? VillageGui.Good : VillageGui.Short);
                // 보상: 멜 + 덤 재료
                var row = new Rect(tx, card.y + 40 * s, tw, 16 * s);
                float cx = VillageGui.Chip(tx, row, VillageGui.CoinIcon, rewardCoinTexts[i]);
                if (rewardMatTexts[i] != null) cx = VillageGui.Chip(cx, row, rewardMatIcons[i], rewardMatTexts[i]);
                if (rewardFriendTexts[i] != null) FriendshipBoard.HeartChip(cx, row, rewardFriendTexts[i]);

                if (VillageGui.Button(give, giveText, ready[i]))
                {
                    Complete(i);
                    return; // 목록이 바뀌었다: 이번 그리기는 여기서 끝낸다(지운 의뢰를 이어 그리지 않게).
                }
                // 다른 의뢰로 바꾸기는 실수로 누르지 않게 두 번 누른다(확인 글도 버튼 칸에 들어가는 짧은 글). 하루 한 번.
                var drop = new Rect(give.x, card.y + 34 * s, give.width, 18 * s);
                if (ConfirmButton(drop, DropId(i), dropText, dropConfirmText, !swappedToday))
                {
                    Swap(i);
                    return;
                }
                y = card.yMax + 4 * s;
            }
            VillageGui.Label(new Rect(r.x + 10 * s, y + 2 * s, r.width - 20 * s, 16 * s), doneText, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            VillageGui.Label(new Rect(r.x + 10 * s, y + 20 * s, r.width - 20 * s, 16 * s), swapNote, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
        }

        private void DrawMilestones(Rect r)
        {
            float s = VillageGui.S;
            float y = r.y + 4 * s;
            // 받을 기록이 둘 이상이면 맨 위에 "한번에 받기"를 둔다(하나뿐이면 그 카드의 받기와 같다).
            if (mileClaimableCount >= 2)
            {
                float bw = 180 * s;
                var all = new Rect(r.xMax - 6 * s - bw, y, bw, 22 * s);
                if (VillageGui.Button(all, claimAllText, true))
                {
                    ClaimAll();
                    return; // 목록 차례가 바뀌었다: 이번 그리기는 여기서 끝낸다.
                }
                y += ClaimAllH * s;
            }
            for (int k = 0; k < MilestoneRules.All.Length; k++)
            {
                int i = mileOrder[k];
                var card = new Rect(r.x + 6 * s, y, r.width - 12 * s, MileH * s);
                VillageGui.Card(card, mileClaimable[i]);
                var well = new Rect(card.x + 5 * s, card.y + 5 * s, 28 * s, 28 * s);
                VillageGui.Well(well);
                VillageGui.Icon(well, mileIcons[i], 1);
                float tx = well.xMax + 8 * s;
                var btn = new Rect(card.xMax - (ButtonW + 8) * s, card.y + 8 * s, ButtonW * s, 22 * s);
                float tw = btn.x - tx - 8 * s;
                float pw = VillageGui.TextWidth(mileProgress[i], VillageGui.BodySize, true) + 6 * s;
                VillageGui.Label(new Rect(tx, card.y + 2 * s, tw - pw, 18 * s), mileNames[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true, mileClaimed[i] ? VillageGui.Dim : (Color?)null);
                VillageGui.Label(new Rect(tx + tw - pw, card.y + 2 * s, pw, 18 * s), mileProgress[i], VillageGui.BodySize, TextAnchor.MiddleRight, true, mileClaimable[i] || mileClaimed[i] ? VillageGui.Good : VillageGui.Dim);
                var row = new Rect(tx, card.y + 20 * s, tw, 16 * s);
                float cx = VillageGui.Chip(tx, row, VillageGui.CoinIcon, mileRewardCoins[i]);
                if (mileRewardMat[i] != null) VillageGui.Chip(cx, row, mileRewardMatIcon[i], mileRewardMat[i]);
                if (mileClaimed[i])
                    VillageGui.Label(btn, claimedText, VillageGui.BodySize, TextAnchor.MiddleCenter, false, VillageGui.Good);
                else if (VillageGui.Button(btn, claimText, mileClaimable[i]))
                {
                    Claim(i);
                    return;
                }
                y = card.yMax + 4 * s;
            }
        }

        private void Swap(int i)
        {
            if (RequestRules.Swap(Ctx.Save, shown[i]))
                Ctx.Toast(VillageText.Get("village.toast.request_swapped", "다른 의뢰로 바꿨어요"));
            AudioService.PlaySfx(SoundKeys.UiTab);
            stamp = sceneStamp = int.MinValue;
            Ctx.Commit();
        }

        // 실타래를 한 번도 받은 적이 없는지: 처음 받을 때만 어디에 쓰는지 한 줄 알린다(처음 보는 물건은 한 줄 설명, 작업 규칙 10번)
        private bool NoThreadsYet { get { return Ctx.Save.Threads == 0 && Ctx.Save.OwnedOutfits.Count == 0 && Ctx.Save.OwnedOutfitSets.Count == 0; } }

        private void ClaimAll()
        {
            bool first = NoThreadsYet;
            int n = MilestoneRules.ClaimAll(Ctx.Save, out int coins, out int threads);
            if (n <= 0) return;
            AudioService.PlaySfx(SoundKeys.Coin);
            Ctx.Toast(VillageText.Format("village.toast.milestone_all", "수집 기록 보상 {0}개: +{1}멜, 실타래 +{2}", n, coins, threads));
            ThreadsHelp(first && threads > 0);
        }

        private void Claim(int i)
        {
            var d = MilestoneRules.All[i];
            bool first = NoThreadsYet;
            if (!MilestoneRules.Claim(Ctx.Save, d.Id)) return;
            AudioService.PlaySfx(SoundKeys.Coin);
            Ctx.Toast(VillageText.Format("village.toast.milestone_threads", "수집 기록 보상: {0} (+{1}멜, 실타래 +{2})", MilestoneName(d.Id, MilestoneRules.TargetOf(d)), d.RewardCoins, d.RewardThreads));
            ThreadsHelp(first);
        }

        private void ThreadsHelp(bool first)
        {
            if (first && WardrobeRules.Enabled)
                Ctx.Toast(VillageText.Get("village.toast.threads_first", "실타래는 오두막 옷장에서 옷 색을 바꿀 때 써요"));
            stamp = sceneStamp = int.MinValue;
            Ctx.Commit();
        }

        // 확인 버튼 표시 이름. 칸마다 미리 만든 글을 써서 그리기마다 글을 새로 만들지 않는다.
        private readonly string[] dropIds = { "drop0", "drop1", "drop2" };
        private string DropId(int i) { return dropIds[i]; }

        /// <summary>친밀도가 3 오를 때마다 주는 선물 알림. 미루는 처음 선물 때 드문 괴물 소문도 열린다고 알린다.</summary>
        private void ToastFriendGift(NeighborId id, int tier, FriendGift gift)
        {
            AudioService.PlaySfx(SoundKeys.Coin);
            string who = NeighborText.Name(id);
            int hearts = tier * FriendshipRules.HeartsPerGift;
            string what = VillageText.MaterialName(gift.Material);
            Ctx.Toast(gift.Coins > 0
                ? VillageText.Format("village.toast.friend_gift_coins", "{0}의 선물(친밀도 {1}): {2} {3}개, +{4}멜", who, hearts, what, gift.Amount, gift.Coins)
                : VillageText.Format("village.toast.friend_gift", "{0}의 선물(친밀도 {1}): {2} {3}개", who, hearts, what, gift.Amount));
            if (id == NeighborId.Miru && hearts == FriendshipRules.MiruRareRumorHearts)
                Ctx.Toast(VillageText.Get("village.toast.miru_rare", "약초꾼 미루가 이제 드문 라비 소문도 알려 줘요"));
        }

        private void Complete(int i)
        {
            var r = shown[i];
            string goal = goals[i];
            int giftTier;
            FriendGift gift;
            bool grows = FriendshipRules.CanGrow(Ctx.Save, (NeighborId)r.Giver);
            if (!RequestRules.Complete(Ctx.Save, r, out giftTier, out gift)) return;
            AudioService.PlaySfx(SoundKeys.Coin);
            Ctx.Toast(VillageText.Format("village.toast.request_done", "의뢰 완료: {0} (+{1}멜)", goal, r.RewardCoins));
            if (r.RewardMaterialAmount > 0)
                Ctx.Toast(VillageText.Format("village.toast.request_bonus", "덤으로 {0} {1}개를 받았어요", VillageText.MaterialName(r.RewardMaterial), r.RewardMaterialAmount));
            if (giftTier > 0) ToastFriendGift((NeighborId)r.Giver, giftTier, gift);
            friends.Thank(Ctx.Save, (NeighborId)r.Giver, grows, giftTier, gift);
            if (SceneEnabled) board.Thank(Ctx.Save, r, grows, giftTier, gift);
            stamp = sceneStamp = int.MinValue;
            Ctx.Commit();
        }
    }
}
