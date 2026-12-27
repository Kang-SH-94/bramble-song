// 역할: 지도에서 여는 "나들이 채비" 창. 한 줄에 하나씩 놓인 채비를 목장 부품으로 만들거나 도로 뺀다.
// 붙이는 곳: 없음(평범한 클래스). OutingDesk가 들고 그리며, 고른 일을 돌려받는다.
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.UI;
using BrambleSong.Village;
using UnityEngine;

namespace BrambleSong
{
    public enum OutingPick { None = 0, Make = 1, Close = 2, TakeOut = 3 }

    public sealed class OutingPicker
    {
        private static readonly Color Shade = new Color(0.03f, 0.05f, 0.04f, 0.62f);
        private static readonly Color Asleep = new Color(1f, 1f, 1f, 0.4f); // 아직 못 만드는 도구

        private struct Line
        {
            public OutingItem Item;
            public string Picture, Name, Effect, Part, Count, Made;
            public bool Packed, Unlocked, Enough, CanMake, RanOut;
        }

        private readonly Line[] lines = new Line[OutingRules.All.Length];
        private int index;
        private bool stickMoved, stale = true;
        private Language lang;
        private string titleText, subText, countText, makeText, takeText, messageText;
        private bool messageBad;

        public OutingItem Current { get { return OutingRules.All[index]; } }

        public void Open()
        {
            index = 0;
            stickMoved = true; // 지도에서 누르고 있던 방향키가 그대로 넘어오지 않게
            stale = true;
        }

        public void Refresh() { stale = true; }

        public OutingPick Update(SaveData save)
        {
            if (PlayInput.Back || PlayInput.Party) return OutingPick.Close;
            var move = PlayInput.Move;
            if (Mathf.Abs(move.y) < 0.4f) stickMoved = false;
            else if (!stickMoved)
            {
                stickMoved = true;
                Select(index + (move.y > 0 ? -1 : 1));
            }
            if (PlayInput.SwitchInstrument) return OutingPick.TakeOut;
            return PlayInput.Interact || PlayInput.Confirm ? OutingPick.Make : OutingPick.None;
        }

        private void Select(int i)
        {
            if (i < 0 || i >= lines.Length || i == index) return;
            index = i;
            stale = true;
            AudioService.PlaySfx(SoundKeys.UiTab);
        }

        // 글은 고른 줄·챙긴 것·언어가 바뀔 때만 만든다(매 프레임 글 합치기 금지).
        private void Rebuild(SaveData save)
        {
            var now = BrambleSong.Localization.Loc.Current;
            if (!stale && now == lang) return;
            stale = false;
            lang = now;
            titleText = Hud.Text("outing.title", "나들이 채비");
            subText = Hud.Format("outing.sub", "부품으로 만들어 {0}가지까지 챙겨요. 안 쓴 것은 다음에도 남고, 빼면 부품이 돌아와요.", OutingRules.MaxPacked);
            countText = Hud.Format("outing.count", "챙긴 것 {0}/{1}", OutingRules.List(save).Count, OutingRules.MaxPacked);
            makeText = Hud.Text("outing.make", "하나 만들기");
            takeText = Hud.Text("outing.take", "하나 빼기");
            for (int i = 0; i < lines.Length; i++)
            {
                var item = OutingRules.All[i];
                var cost = OutingRules.CostOf(item);
                int have = RanchWorkRules.PartCount(save, cost.Kind);
                bool packed = OutingRules.Packed(save, item);
                int made = OutingRules.Count(save, item);
                lines[i] = new Line
                {
                    Item = item,
                    Picture = OutingRules.PicturePath(item),
                    Name = Hud.Text(OutingRules.NameKey(item), item.ToString()),
                    Effect = item == OutingItem.Snack
                        ? Hud.Format(OutingRules.EffectKey(item), "이미 친구인 라비를 또 길들이면 재료를 선물 받아요 (하루 {0}번)", OutingRules.SnackPerDay)
                        : Hud.Text(OutingRules.EffectKey(item), ""),
                    Part = OutingText.PartName(cost.Kind),
                    Count = have + "/" + cost.Amount,
                    Packed = packed,
                    Unlocked = OutingRules.Unlocked(save, item),
                    Enough = have >= cost.Amount,
                    CanMake = OutingRules.CanMake(save, item),
                    Made = !packed ? null : made > 0 ? Hud.Format("outing.made", "{0}개 챙김", made) : Hud.Text("outing.ran_out", "다 썼어요"),
                    RanOut = made == 0,
                };
            }
            BuildMessage(save, lines[index]);
        }

        private void BuildMessage(SaveData save, Line l)
        {
            messageBad = true;
            if (OutingRules.NeedsSwamp(save, l.Item))
            {
                messageText = Hud.Text("outing.note.swamp", "늪에서만 써요. 늪이 열리면 챙길 수 있어요.");
                return;
            }
            if (OutingRules.Count(save, l.Item) >= OutingRules.MaxMade)
            {
                messageText = Hud.Format("outing.max", "한 가지는 {0}개까지 만들어 둘 수 있어요.", OutingRules.MaxMade);
                return;
            }
            if (!l.Unlocked || !l.Enough)
            {
                messageText = OutingText.Missing(save, OutingRules.CostOf(l.Item).Kind);
                return;
            }
            if (!OutingRules.HasRoom(save, l.Item))
            {
                messageText = Hud.Format("outing.full", "{0}가지까지 챙길 수 있어요. 챙긴 것 하나를 모두 빼면 이것을 만들 수 있어요.", OutingRules.MaxPacked);
                return;
            }
            if (OutingRules.LeavesWorkersHungry(save, l.Item))
            {
                messageText = Hud.Text("outing.hungry", "더 만들면 내일 아침 일하는 라비가 먹을 먹이가 모자라요. 그래도 만들 수 있어요.");
                return;
            }
            messageBad = false;
            if (l.Item == OutingItem.Snack) messageText = Hud.Format("outing.note.snack", "길들인 뒤 결과 창에서 {0} 키를 누르거나 간식 칸을 누르면 나눠 줘요.", BrambleSong.Controls.GameInput.KeyLabel(BrambleSong.Controls.GameInput.Play[TameResultWindow.SnackNote]));
            else if (l.Item == OutingItem.Lunch) messageText = Hud.Format("outing.note.lunch", "라비가 달아난 자리에 가서 {0} 키를 누르면 놓아요. 한 마리에 한 번이에요.", PlayInput.KeyName("Interact"));
            else if (l.Item == OutingItem.Bridge) messageText = Hud.Format("outing.note.bridge", "늪 물가의 말뚝 앞에서 {0} 키를 누르면 다리를 놓아요. 섬에 있는 것은 직접 주워요.", PlayInput.KeyName("Interact"));
            else messageText = Hud.Format("outing.note.tool", "알맞은 동료가 없을 때 그 앞에서 {0} 키를 누르면 써요. 지역 사이를 막은 길은 못 열어요.", PlayInput.KeyName("Interact"));
        }

        public void Draw(SaveData save)
        {
            Rebuild(save);
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            var l = OutingLayout.For(w, h);
            MenuDraw.Backdrop(Shade);
            GladeGui.Frame(l.Frame);
            GladeGui.Big(l.Title, titleText, 21, UiSkin.Accent);
            GladeGui.Fit(l.Count, countText, UiSkin.Accent, TextAnchor.MiddleRight);
            GladeGui.Fit(l.Sub, subText, UiSkin.Dim, TextAnchor.MiddleLeft);
            if (VillageGui.Button(MenuDraw.ToScreen(l.Close), Hud.Text("village.close_short", "닫기"))) PlayInput.Click(ClickAction.Back);
            for (int i = 0; i < lines.Length; i++) DrawRow(l.Row[i], i);
            if (Event.current.type == EventType.Repaint) MenuDraw.Wrapped(l.Message, messageText, messageBad ? UiSkin.Warn : UiSkin.Dim);
            DrawKeys(w, h);
        }

        private void DrawRow(UiRect r, int i)
        {
            var l = lines[i];
            GladeGui.Paper(r, i == index);
            if (Event.current.type == EventType.Repaint)
            {
                PictureCache.DrawFit(MenuDraw.ToScreen(OutingLayout.Picture(r)), PictureCache.Get(l.Picture), l.Unlocked ? Color.white : Asleep);
                GladeGui.Big(OutingLayout.Name(r), l.Name, 15, l.Unlocked ? UiSkin.Accent : UiSkin.Dim);
                GladeGui.Fit(OutingLayout.Effect(r), l.Effect, l.Unlocked ? UiSkin.Text : UiSkin.Dim, TextAnchor.MiddleLeft);
                WelcomePicker.DrawCost(OutingLayout.Cost(r), OutingRules.CostOf(l.Item).Kind, l.Part, l.Count, l.Enough);
                if (l.Packed)
                {
                    // 고른 줄(금빛)과 챙긴 것이 헷갈리지 않게 수를 글로 적는다. 다 쓴 것은 주황으로 알린다.
                    var n = OutingLayout.Name(r);
                    var col = l.RanOut ? UiSkin.Warn : UiSkin.Good;
                    int tw = Mathf.CeilToInt(Hud.TextWidth(l.Made, MenuDraw.Style(1, TextAnchor.MiddleRight)) / MenuDraw.Scale);
                    GladeGui.Fit(new UiRect(n.Right - tw - 2, n.Y, tw + 2, n.H), l.Made, col, TextAnchor.MiddleRight);
                    if (!l.RanOut) UiSkin.Icon(MenuDraw.ToScreen(new UiRect(n.Right - tw - 20, n.Y + 5, 12, 12)), UiIcon.Check, col);
                }
            }
            if (DrawButton(OutingLayout.Make(r), makeText, l.CanMake, i, ClickAction.Interact)) return;
            if (DrawButton(OutingLayout.Take(r), takeText, l.Packed, i, ClickAction.SwitchInstrument)) return;
            if (CabinRoomView.Pressed(r)) Select(i);
        }

        /// <summary>줄 오른쪽 단추 하나. 누르면 그 줄을 고르고 같은 일을 하는 키를 누른 것으로 친다. 눌렀으면 true.</summary>
        private bool DrawButton(UiRect b, string label, bool on, int row, ClickAction action)
        {
            if (!on)
            {
                GladeGui.ChipOff(b, label);
                return false;
            }
            GladeGui.Chip(b, label, false);
            if (!CabinRoomView.Pressed(b)) return false;
            Select(row);
            PlayInput.Click(action);
            return true;
        }

        private void DrawKeys(int w, int h)
        {
            string move = PlayInput.KeyName("Move"), pick = Hud.Text("find.key.move", "옮기기"), close = Hud.Text("village.close_short", "닫기");
            string go = PlayInput.KeyName("Interact"), back = PlayInput.KeyName("SwitchInstrument");
            bool make = lines[index].CanMake, take = lines[index].Packed;
            int x = (w - GladeGui.KeyWidth(move, pick) - GladeGui.KeyWidth("Esc", close) - (make ? GladeGui.KeyWidth(go, makeText) : 0) - (take ? GladeGui.KeyWidth(back, takeText) : 0)) / 2, y = h - 27;
            x = GladeGui.Key(x, y, move, pick);
            if (make) x = GladeGui.Key(x, y, go, makeText);
            if (take) x = GladeGui.Key(x, y, back, takeText);
            GladeGui.Key(x, y, "Esc", close);
        }
    }
}
