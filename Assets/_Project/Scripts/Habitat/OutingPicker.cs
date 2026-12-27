// 역할: 지도에서 여는 "나들이 채비" 창. 목장 부품으로 쓰는 도구를 한 줄씩 놓고, 두 가지를 챙기거나 뺀다.
// 붙이는 곳: 없음(평범한 클래스). OutingDesk가 들고 그리며, 고른 일을 돌려받는다.
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.UI;
using BrambleSong.Village;
using UnityEngine;

namespace BrambleSong
{
    public enum OutingPick { None = 0, Toggle = 1, Close = 2 }

    public sealed class OutingPicker
    {
        private static readonly Color Shade = new Color(0.03f, 0.05f, 0.04f, 0.62f);
        private static readonly Color Asleep = new Color(1f, 1f, 1f, 0.4f); // 아직 못 만드는 도구

        private struct Line
        {
            public OutingItem Item;
            public string Picture, Name, Effect, Part, Count, Button;
            public bool Packed, Unlocked, Enough;
        }

        private readonly Line[] lines = new Line[OutingRules.All.Length];
        private int index;
        private bool stickMoved, stale = true;
        private Language lang;
        private string titleText, subText, countText, packedText, messageText;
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
            return PlayInput.Interact || PlayInput.Confirm ? OutingPick.Toggle : OutingPick.None;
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
            subText = Hud.Format("outing.sub", "{0}가지를 챙기면 필요할 때 도와줘요. 부품은 쓰는 순간에만 줄고, 고른 것은 다음에도 그대로예요.", OutingRules.MaxPacked);
            countText = Hud.Format("outing.count", "챙긴 것 {0}/{1}", OutingRules.List(save).Count, OutingRules.MaxPacked);
            packedText = Hud.Text("outing.packed", "챙겼어요");
            for (int i = 0; i < lines.Length; i++)
            {
                var item = OutingRules.All[i];
                var cost = OutingRules.CostOf(item);
                int have = RanchWorkRules.PartCount(save, cost.Kind);
                bool packed = OutingRules.Packed(save, item);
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
                    Button = packed ? Hud.Text("outing.unpack", "빼기") : Hud.Text("outing.pack", "챙기기"),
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
            if (!l.Unlocked || !l.Enough)
            {
                messageText = OutingText.Missing(save, OutingRules.CostOf(l.Item).Kind);
                return;
            }
            if (!l.Packed && OutingRules.List(save).Count >= OutingRules.MaxPacked)
            {
                messageText = Hud.Format("outing.full", "{0}가지까지 챙길 수 있어요. 하나를 빼면 이것을 챙길 수 있어요.", OutingRules.MaxPacked);
                return;
            }
            messageBad = false;
            if (l.Item == OutingItem.Snack) messageText = Hud.Format("outing.note.snack", "저절로 나눠 먹어요. 먹이 {0}개는 다른 데 쓰도록 남겨 둬요.", OutingRules.FoodKept);
            else if (l.Item == OutingItem.Lunch) messageText = Hud.Text("outing.note.lunch", "라비가 달아나려는 순간 저절로 써요. 한 마리에 한 번이에요.");
            else if (l.Item == OutingItem.Bridge) messageText = Hud.Format("outing.note.bridge", "늪 물가의 말뚝 앞에서 {0} 키를 누르면 다리를 놓아요. 섬에 있는 것은 직접 주워요.", PlayInput.KeyName("Interact"));
            else messageText = Hud.Format("outing.note.tool", "알맞은 동료가 없을 때 그 앞에서 {0} 키를 누르면 써요. 지역 사이를 막은 길은 못 열어요.", PlayInput.KeyName("Interact"));
        }

        /// <summary>누르면 바뀌는 줄인지. 못 바꾸는 줄은 까닭이 아래에 적혀 있다.</summary>
        private bool CanToggle(SaveData save, Line l)
        {
            return l.Packed || l.Unlocked && OutingRules.List(save).Count < OutingRules.MaxPacked;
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
            for (int i = 0; i < lines.Length; i++) DrawRow(l.Row[i], save, i);
            if (Event.current.type == EventType.Repaint) MenuDraw.Wrapped(l.Message, messageText, messageBad ? UiSkin.Warn : UiSkin.Dim);
            DrawKeys(w, h, save);
        }

        private void DrawRow(UiRect r, SaveData save, int i)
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
                    // 고른 줄(금빛)과 챙긴 것이 헷갈리지 않게 글로도 적는다
                    var n = OutingLayout.Name(r);
                    int tw = Mathf.CeilToInt(Hud.TextWidth(packedText, MenuDraw.Style(1, TextAnchor.MiddleRight)) / MenuDraw.Scale);
                    GladeGui.Fit(new UiRect(n.Right - tw - 2, n.Y, tw + 2, n.H), packedText, UiSkin.Good, TextAnchor.MiddleRight);
                    UiSkin.Icon(MenuDraw.ToScreen(new UiRect(n.Right - tw - 20, n.Y + 5, 12, 12)), UiIcon.Check, UiSkin.Good);
                }
            }
            var b = OutingLayout.Button(r);
            if (CanToggle(save, l))
            {
                GladeGui.Chip(b, l.Button, false);
                if (CabinRoomView.Pressed(b))
                {
                    Select(i);
                    PlayInput.Click(ClickAction.Interact);
                    return;
                }
            }
            else GladeGui.ChipOff(b, l.Button);
            if (CabinRoomView.Pressed(r)) Select(i);
        }

        private void DrawKeys(int w, int h, SaveData save)
        {
            string move = PlayInput.KeyName("Move"), pick = Hud.Text("find.key.move", "옮기기"), close = Hud.Text("village.close_short", "닫기"), go = PlayInput.KeyName("Interact");
            bool act = CanToggle(save, lines[index]);
            string label = lines[index].Button;
            int x = (w - GladeGui.KeyWidth(move, pick) - GladeGui.KeyWidth("Esc", close) - (act ? GladeGui.KeyWidth(go, label) : 0)) / 2, y = h - 27;
            x = GladeGui.Key(x, y, move, pick);
            if (act) x = GladeGui.Key(x, y, go, label);
            GladeGui.Key(x, y, "Esc", close);
        }
    }
}
