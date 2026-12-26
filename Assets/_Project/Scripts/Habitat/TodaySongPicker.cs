// 역할: 지도에서 여는 "오늘은 어떤 노래를 부를까요?" 창. 노래 네 곡을 카드로 놓고 하나를 고른다.
// 붙이는 곳: 없음(평범한 클래스). TodaySongDesk가 들고 그리며, 고른 일을 돌려받는다.
using BrambleSong.Art;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.UI;
using BrambleSong.Village;
using UnityEngine;

namespace BrambleSong
{
    public enum TodaySongPick { None = 0, Sing = 1, Orgel = 2, Close = 3 }

    public sealed class TodaySongPicker
    {
        private static readonly Color Shade = new Color(0.03f, 0.05f, 0.04f, 0.62f);
        private static readonly Color LockedTint = new Color(0.55f, 0.55f, 0.55f, 0.75f);

        private int index;
        private bool stickMoved; // 방향키를 누르고 있는 동안 한 번만 옮긴다

        public SongId Song { get { return SongRules.All[index]; } }

        /// <summary>열 때: 오늘 부른 노래, 없으면 악보가 있는 첫 노래를 고른 채 시작한다.</summary>
        public void Open(SaveData save)
        {
            var now = TodaySongRules.Current(save);
            index = 0;
            for (int i = SongRules.All.Length - 1; i >= 0; i--)
                if (now.HasValue ? SongRules.All[i] == now.Value : SongRules.Known(save, SongRules.All[i])) index = i;
            stickMoved = true; // 지도에서 누르고 있던 방향키가 그대로 넘어오지 않게
        }

        public TodaySongPick Update(SaveData save)
        {
            float x = PlayInput.Move.x;
            if (Mathf.Abs(x) < 0.4f) stickMoved = false;
            else if (!stickMoved)
            {
                stickMoved = true;
                Select((index + (x > 0 ? 1 : SongRules.All.Length - 1)) % SongRules.All.Length);
            }
            if (PlayInput.Back || PlayInput.SwitchInstrument) return TodaySongPick.Close;
            if (!TodaySongRules.CanSing(save, Song)) return TodaySongPick.None;
            if (PlayInput.Interact || PlayInput.Confirm) return TodaySongPick.Sing;
            if (PlayInput.Instrument && TodaySongRules.HasOrgel(save)) return TodaySongPick.Orgel;
            return TodaySongPick.None;
        }

        private void Select(int i)
        {
            if (i == index) return;
            index = i;
            AudioService.PlaySfx(SoundKeys.UiTab);
        }

        public void Draw(SaveData save)
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            var l = TodaySongLayout.For(w, h);
            var sung = TodaySongRules.Current(save);
            MenuDraw.Backdrop(Shade);
            GladeGui.Frame(l.Frame);
            GladeGui.Big(l.Title, Hud.Text("todaysong.pick.title", "오늘은 어떤 노래를 부를까요?"), 21, UiSkin.Accent);
            GladeGui.Fit(l.Sub, sung.HasValue ? Hud.Text("todaysong.pick.done", "오늘은 이미 불렀어요. 내일 다시 고를 수 있어요.")
                : Hud.Text("todaysong.pick.sub", "하루에 한 곡만 부를 수 있어요. 효과는 오늘 내내, 모든 서식지에서 이어져요."), sung.HasValue ? UiSkin.Accent : UiSkin.Dim, TextAnchor.MiddleLeft);
            for (int i = 0; i < SongRules.All.Length; i++)
            {
                DrawCard(l.Card[i], save, SongRules.All[i], i == index, sung);
                if (CabinRoomView.Pressed(l.Card[i])) Select(i);
            }

            bool can = TodaySongRules.CanSing(save, Song);
            bool first = !TodaySongRules.Seen(save, TodaySongRules.DemoOf(SingBook.Of(Song).Style));
            bool orgel = TodaySongRules.HasOrgel(save) && !sung.HasValue;
            // 오르골이 없으면 부르기 단추를 가운데에 둔다.
            var go = orgel ? l.Go : new UiRect(l.Frame.X + (l.Frame.W - l.Go.W) / 2, l.Go.Y, l.Go.W, l.Go.H);
            GladeGui.Go(go, first && can ? Hud.Text("todaysong.learn", "부르는 방법 보기") : Hud.Text("todaysong.go", "부르기"), false, can);
            if (can && CabinRoomView.Pressed(go)) PlayInput.Click(ClickAction.Interact);
            if (orgel)
            {
                if (VillageGui.Button(MenuDraw.ToScreen(l.Orgel), Hud.Text("todaysong.orgel", "노래 오르골로 틀기"), can)) PlayInput.Click(ClickAction.Instrument);
                GladeGui.Fit(l.OrgelNote, Hud.Text("todaysong.orgel_note", "놀이 없이 바로 효과가 걸려요"), UiSkin.Dim);
            }
            if (VillageGui.Button(MenuDraw.ToScreen(l.Close), Hud.Text("village.close_short", "닫기"))) PlayInput.Click(ClickAction.Back);

            // 아래 키 안내
            string move = PlayInput.KeyName("Move"), pick = Hud.Text("find.key.move", "옮기기"), sing = Hud.Text("todaysong.go", "부르기"), close = Hud.Text("village.close_short", "닫기");
            string note = Hud.Text("item.song_orgel.name", "노래 오르골");
            int total = GladeGui.KeyWidth(move, pick) + GladeGui.KeyWidth("Esc", close);
            if (can) total += GladeGui.KeyWidth(PlayInput.KeyName("Interact"), sing);
            if (can && orgel) total += GladeGui.KeyWidth(PlayInput.KeyName("Instrument"), note);
            int x = (w - total) / 2, y = h - 27;
            x = GladeGui.Key(x, y, move, pick);
            if (can) x = GladeGui.Key(x, y, PlayInput.KeyName("Interact"), sing);
            if (can && orgel) x = GladeGui.Key(x, y, PlayInput.KeyName("Instrument"), note);
            GladeGui.Key(x, y, "Esc", close);
        }

        private static void DrawCard(UiRect r, SaveData save, SongId id, bool on, SongId? sung)
        {
            bool known = SongRules.Known(save, id);
            GladeGui.Paper(r, on);
            if (Event.current.type != EventType.Repaint) return;
            var pic = new UiRect(r.X + 13, r.Y + 13, r.W - 26, 90);
            var inner = GladeGui.Mount(pic, 1);
            PictureCache.DrawCover(MenuDraw.ToScreen(inner), PictureCache.Get(TodaySongLook.ArtOf(id)), known ? Color.white : LockedTint);
            if (!known) PictureCache.DrawFit(MenuDraw.ToScreen(new UiRect(pic.X + pic.W / 2 - 12, pic.Y + 30, 24, 28)), PictureCache.Get("Cabin/icon_lock"), Color.white);
            int tx = r.X + 14, tw = r.W - 28;
            GladeGui.Big(new UiRect(tx, r.Y + 108, tw, 24), Hud.Text(SongRules.NameKey(id), id.ToString()), 17, UiSkin.Accent);
            string body = known ? Hud.Text(SongRules.EffectKey(id), "") : Hud.Text("todaysong.pick.locked_how", "서식지에서 가락을 들으면 공방에서 만들 수 있어요");
            MenuDraw.Wrapped(new UiRect(tx, r.Y + 134, tw, 66), body, known ? UiSkin.Text : UiSkin.Dim);
            string foot = !known ? Hud.Text("todaysong.pick.locked", "아직 악보가 없어요")
                : sung.HasValue && sung.Value == id ? Hud.Text("sing.result.all_day", "오늘 내내 이어져요")
                : SingBook.Of(id).Style == SingStyle.Pitch ? Hud.Text("todaysong.style.pitch", "음높이 따라가기") : Hud.Text("todaysong.style.breath", "숨 이어 부르기");
            GladeGui.Fit(new UiRect(tx, r.Bottom - 28, tw, 18), foot, known ? UiSkin.Accent : UiSkin.Dim, TextAnchor.MiddleLeft);
        }
    }
}
