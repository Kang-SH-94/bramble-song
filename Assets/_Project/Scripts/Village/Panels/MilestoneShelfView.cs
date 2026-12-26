// 역할: 수집 기록 화면(화면 전체). 기록마다 메달 하나를 진열장에 걸고, 한 만큼 금빛 테가 차오른다. 고른 기록 하나만 오른쪽 액자에 설명한다.
// 붙이는 곳: 없음 (일반 C# 클래스). RequestPanel이 그리고, 눌린 일을 받아 처리한다. 배치는 MilestoneShelfLayout, 규칙은 MilestoneRules.
// 왜: 기록 18줄을 글로 굴려 읽어야 했다(사용자 지적). 한 화면에 모두 놓아 무엇이 얼마나 남았는지 눈으로 보이게 한다.
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Village
{
    public enum ShelfAction { None = 0, Claim = 1, ClaimAll = 2, Board = 3 }

    public sealed class MilestoneShelfView
    {
        private static readonly int Count = MilestoneRules.All.Length;
        private const int RingColumns = 5; // rings 그림: 가로 5 × 세로 5칸, 0칸부터 24칸까지 찬 고리
        private static readonly Color PickGlow = new Color(1f, 0.86f, 0.5f, 1f), WaitTint = new Color(0.9f, 0.88f, 0.86f, 1f);

        private MilestoneShelfLayout layout;
        private int layoutW, layoutH;
        // 놓는 차례는 화면을 열 때 한 번만 정한다: 받을 때마다 메달이 자리를 바꾸면 다음 것을 잘못 누른다
        private readonly int[] order = new int[Count];
        private int selected;

        // 글은 저장 값이 바뀔 때만 다시 만든다(OnGUI는 한 프레임에 여러 번 불린다).
        private readonly string[] shorts = new string[Count], names = new string[Count], progress = new string[Count];
        private readonly bool[] claimable = new bool[Count], claimed = new bool[Count];
        private readonly int[] fill = new int[Count];
        private readonly float[] ratio = new float[Count];
        private readonly RewardCell[][] rewards = new RewardCell[Count][];
        private readonly int[] rewardCount = new int[Count];
        private int ready;
        private string title, coins, threads, leaveText, backText, claimText, claimedText, allText, rewardHead, gotHead;

        /// <summary>고른 기록(MilestoneRules.All의 번호).</summary>
        public int SelectedIndex { get { return order[selected]; } }

        public void Open(SaveData save)
        {
            MilestoneRules.DisplayOrder(save, order);
            selected = 0;
            Rebuild(save);
        }

        public void Rebuild(SaveData save)
        {
            title = VillageText.Get("village.tab.milestones", "수집 기록");
            coins = save.Coins.ToString();
            threads = save.Threads.ToString();
            leaveText = VillageText.Get("village.expand.back", "돌아가기");
            backText = VillageText.Get("village.board.back", "게시판으로");
            claimText = VillageText.Get("village.board.claim", "받기");
            claimedText = VillageText.Get("village.board.claimed", "받았어요");
            rewardHead = VillageText.Get("village.board.rewards", "받는 것");
            gotHead = VillageText.Get("village.board.got", "받은 것");
            ready = MilestoneRules.ClaimableCount(save);
            allText = VillageText.Format("village.board.all_claim", "한번에 받기 ({0})", ready);
            for (int i = 0; i < Count; i++)
            {
                var d = MilestoneRules.All[i];
                int target = MilestoneRules.TargetOf(d), have = Mathf.Min(MilestoneRules.Progress(save, d), target);
                names[i] = RequestPanel.MilestoneName(d.Id, target);
                shorts[i] = ShortName(d.Id, target);
                progress[i] = have + "/" + target;
                claimed[i] = MilestoneRules.IsClaimed(save, d.Id);
                claimable[i] = MilestoneRules.CanClaim(save, d);
                fill[i] = claimed[i] ? MilestoneShelfLayout.RingSteps : MilestoneShelfLayout.RingFill(have, target);
                ratio[i] = claimed[i] || target <= 0 ? 1f : (float)have / target;
                var cells = rewards[i] ?? (rewards[i] = new RewardCell[3]);
                int n = 0;
                cells[n++] = BoardPictures.Coins(d.RewardCoins);
                if (d.RewardAmount > 0) cells[n++] = BoardPictures.Material(d.RewardMaterial, d.RewardAmount);
                if (d.RewardThreads > 0) cells[n++] = new RewardCell { Picture = "Market/thread", Text = VillageText.Format("wardrobe.threads", "실타래 {0}", d.RewardThreads) };
                rewardCount[i] = n;
            }
        }

        private static string ShortName(MilestoneId id, int target)
        {
            switch (id)
            {
                case MilestoneId.FirstFierce: return VillageText.Get("milestone.short.fierce", "사나운 라비");
                case MilestoneId.FirstVariant: return VillageText.Get("milestone.short.variant", "루미");
                case MilestoneId.AllInstruments: return VillageText.Get("milestone.short.instruments", "악기 셋");
                case MilestoneId.Serenades10: return VillageText.Get("milestone.short.serenades", "저녁 연주");
                case MilestoneId.FriendsAll: return VillageText.Get("milestone.short.friends_all", "이웃 넷");
                case MilestoneId.BestFriend: return VillageText.Get("milestone.short.best_friend", "단짝 이웃");
                case MilestoneId.Requests5:
                case MilestoneId.Requests15: return VillageText.Format("milestone.short.requests", "의뢰 {0}개", target);
                case MilestoneId.SpeciesAll: return VillageText.Get("milestone.short.species_all", "순한 라비");
                default: return VillageText.Format("milestone.short.species", "{0}종", target);
            }
        }

        /// <summary>메달 그림에 쓰는 라비. 라비가 아닌 기록이면 null.</summary>
        private static string SpeciesOf(MilestoneId id)
        {
            switch (id)
            {
                case MilestoneId.Species3: return "mouse";
                case MilestoneId.Species5: return "fox";
                case MilestoneId.Species7: return "bear";
                case MilestoneId.Species10: return "sheep";
                case MilestoneId.Species20: return "deer";
                case MilestoneId.Species30: return "otter";
                case MilestoneId.Species50: return "owl";
                case MilestoneId.Species75: return "elk";
                case MilestoneId.Species100: return "hawk";
                case MilestoneId.SpeciesAll: return "snail";
                case MilestoneId.FirstFierce: return "boar";
                case MilestoneId.FirstVariant: return "mouse";
                default: return null;
            }
        }

        private static Texture2D PictureOf(MilestoneId id, bool big)
        {
            string species = SpeciesOf(id);
            if (species != null)
            {
                string path = big ? LabiPickerScreen.HappyPath(species) : LabiPickerScreen.FrontPath(species);
                if (id == MilestoneId.FirstVariant) return PictureCache.GetLumi(big ? "lumi.shelf.big" : "lumi.shelf", path, species);
                var tex = PictureCache.Get(path);
                return tex != null || !big ? tex : PictureCache.Get(LabiPickerScreen.FrontPath(species)); // 큰 그림을 읽는 동안에는 메달과 같은 그림
            }
            switch (id)
            {
                case MilestoneId.AllInstruments: return PictureCache.Get("Workshop/item_harp");
                case MilestoneId.Serenades10: return PictureCache.Get("Workshop/item_flute");
                case MilestoneId.FriendsAll: return PictureCache.Get(big ? "Market/soso" : "Market/face_soso");
                case MilestoneId.BestFriend: return PictureCache.Get(big ? "Market/daon" : "Market/face_daon");
                default: return UiParts.Texture(UiPart.Letter);
            }
        }

        private static bool IsFace(MilestoneId id) { return id == MilestoneId.FriendsAll || id == MilestoneId.BestFriend; }

        public ShelfAction Draw()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            if (layout == null || layoutW != w || layoutH != h) layout = MilestoneShelfLayout.For(layoutW = w, layoutH = h, Count);
            var l = layout;
            RanchMeadowView.DrawBack(0.72f);
            WorkshopWallView.DrawBoard(l.Board, MilestoneShelfLayout.FirstSeam, MilestoneShelfLayout.StepX);
            for (int k = 0; k < Count; k++) DrawMedal(l, k);
            GladeGui.Sign(l.SignX, l.SignY, title);
            WorkshopWallView.DrawCoins(l.Coins, coins);
            DrawThreads(l.Threads);
            CabinRoomView.IconButton(l.BackToBoard, backText, null, 0, UiPart.Button, 16);
            bool all = ready >= 2; // 하나뿐이면 액자의 받기와 같다
            if (all) CabinRoomView.IconButton(l.ClaimAll, allText, null, 0, UiPart.Button, 16);
            DrawPicked(l);
            if (CabinRoomView.BackKey(w, h, leaveText) || CabinRoomView.Pressed(l.BackToBoard)) return ShelfAction.Board;
            for (int k = 0; k < Count; k++)
                if (CabinRoomView.Pressed(l.Hits[k]) && k != selected)
                {
                    selected = k;
                    AudioService.PlaySfx(SoundKeys.UiTab);
                }
            if (all && CabinRoomView.Pressed(l.ClaimAll)) return ShelfAction.ClaimAll;
            return claimable[SelectedIndex] && CabinRoomView.Pressed(l.Go) ? ShelfAction.Claim : ShelfAction.None;
        }

        private void DrawThreads(UiRect r)
        {
            GladeGui.Paper(r, false);
            HudZones.Mark(MenuDraw.ToScreen(r));
            PictureCache.DrawFit(MenuDraw.ToScreen(new UiRect(r.X + 12, r.Y + 5, 18, 18)), PictureCache.Get("Market/thread"), Color.white);
            GladeGui.Fit(new UiRect(r.X + 36, r.Y, r.W - 46, r.H), threads, UiSkin.Text, TextAnchor.MiddleLeft);
        }

        private void DrawMedal(MilestoneShelfLayout l, int k)
        {
            if (Event.current.type != EventType.Repaint) return;
            int i = order[k];
            var id = MilestoneRules.All[i].Id;
            float s = MenuDraw.Scale;
            var r = MenuDraw.ToScreen(l.Medals[k]);
            bool on = k == selected, hover = MenuDraw.ToScreen(l.Hits[k]).Contains(Event.current.mousePosition);
            if (on || hover) ResultFx.Glow(new Rect(r.x - 34 * s, r.y - 34 * s, r.width + 68 * s, r.height + 68 * s), PickGlow, on ? 2.6f : 1.1f);
            if (on) UiSkin.Round(r, r.width / 2, UiSkin.Selected);
            UiSkin.Round(new Rect(r.x + 3 * s, r.y + 7 * s, r.width - 6 * s, r.height - 6 * s), r.width / 2 - 3 * s, UiSkin.ShelfShade);
            var rings = PictureCache.Get("Market/rings");
            if (rings != null)
            {
                const float cell = 1f / RingColumns;
                GUI.DrawTextureWithTexCoords(r, rings, new Rect(fill[i] % RingColumns * cell, 1f - (fill[i] / RingColumns + 1) * cell, cell, cell));
            }
            bool done = claimable[i] || claimed[i];
            float pad = (IsFace(id) ? 10.5f : SpeciesOf(id) != null ? 9f : 16f) * s; // 라비 그림은 둘레에 빈 자리가 있다. 얼굴 그림은 이미 동그랗게 잘려 있어 안쪽을 꽉 채운다
            PictureCache.DrawFit(new Rect(r.x + pad, r.y + pad, r.width - 2 * pad, r.height - 2 * pad), PictureOf(id, false), done ? Color.white : WaitTint);
            if (claimable[i]) DrawBadge(r, s, UiSkin.RoleGo, true);
            else if (claimed[i]) DrawBadge(r, s, UiSkin.SwitchOnEdge, false);
            GladeGui.Fit(l.Texts[k], shorts[i], done ? UiSkin.AccentOnDark : UiSkin.TextOnDark);
        }

        // 받을 수 있으면 주홍 느낌표, 받았으면 초록 체크
        private static void DrawBadge(Rect medal, float s, Color fillColor, bool call)
        {
            var b = new Rect(medal.xMax - 24 * s, medal.y - 2 * s, 22 * s, 22 * s);
            UiSkin.Round(b, 11 * s, UiSkin.Selected);
            b = new Rect(b.x + 1.5f * s, b.y + 1.5f * s, 19 * s, 19 * s);
            UiSkin.Round(b, 9.5f * s, fillColor);
            if (call)
            {
                UiSkin.Round(new Rect(b.center.x - 1.5f * s, b.y + 3.5f * s, 3 * s, 7.5f * s), 1.5f * s, UiSkin.TextOnDark);
                UiSkin.Round(new Rect(b.center.x - 1.6f * s, b.y + 12.5f * s, 3.2f * s, 3.2f * s), 1.6f * s, UiSkin.TextOnDark);
            }
            else UiSkin.Icon(new Rect(b.x + 3.5f * s, b.y + 3.5f * s, 12 * s, 12 * s), UiIcon.Check, UiSkin.TextOnDark);
        }

        private void DrawPicked(MilestoneShelfLayout l)
        {
            int i = SelectedIndex;
            float s = MenuDraw.Scale;
            GladeGui.Frame(l.Frame);
            var p = MenuDraw.ToScreen(l.Picture);
            ResultFx.Glow(new Rect(p.x - 30 * s, p.y - 14 * s, p.width + 60 * s, p.height + 28 * s), PickGlow, 1.8f);
            PictureCache.DrawFit(p, PictureOf(MilestoneRules.All[i].Id, true), Color.white);
            GladeGui.Big(l.Name, names[i], 19, UiSkin.Accent, TextAnchor.MiddleCenter);
            var b = MenuDraw.ToScreen(l.Bar);
            UiSkin.Round(b, b.height / 2, UiSkin.SwitchOffEdge);
            var inner = new Rect(b.x + 1.5f * s, b.y + 1.5f * s, b.width - 3 * s, b.height - 3 * s);
            UiSkin.Round(inner, inner.height / 2, UiSkin.BarEmpty);
            if (ratio[i] > 0f) UiSkin.Round(new Rect(inner.x, inner.y, Mathf.Max(inner.height, inner.width * ratio[i]), inner.height), inner.height / 2, claimable[i] || claimed[i] ? UiSkin.SwitchOn : UiSkin.AccentFill);
            GladeGui.Fit(l.Bar, progress[i], UiSkin.Text);
            GladeGui.Head(l.RewardHead.X, l.RewardHead.Y, l.RewardHead.W, claimed[i] ? gotHead : rewardHead);
            for (int c = 0; c < rewardCount[i]; c++) BoardPictures.DrawReward(l.Reward(c, rewardCount[i]), rewards[i][c]);
            if (claimed[i])
            {
                var g = new UiRect(l.Go.X + 30, l.Go.Y + 8, l.Go.W - 60, 30);
                UiSkin.Round(MenuDraw.ToScreen(g), 14 * s, UiSkin.SwitchOnEdge);
                GladeGui.Fit(new UiRect(g.X + 8, g.Y, g.W - 16, g.H), claimedText, UiSkin.TextOnDark);
            }
            else CabinRoomView.IconButton(l.Go, claimText, null, 0, claimable[i] ? UiPart.ButtonGo : UiPart.ButtonLock, 21);
        }
    }
}
