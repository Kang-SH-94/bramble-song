// 역할: 화면 오른쪽 위 음악 플레이어 칸. 작은 칸(그림·제목·진행 줄·멈춤), 펼친 칸(이전·다음·재생 방식·목록), 숨긴 칸(음표 단추)의 세 모습.
// 붙이는 곳: 없음 (마을 VillageScreen·지도 MapScreen·서식지 HabitatScreen이 자기 OnGUI에서 Draw를 부른다).
// 왜 화면마다 부르나: 위쪽 줄 높이가 화면마다 다르고, 창이 열렸을 때 숨기는 조건도 화면이 안다.
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class MusicPlayerHud
    {
        private const float SmallW = 192f, SmallH = 32f, OpenW = 250f, OpenH = 118f, HiddenH = 26f;
        /// <summary>제목이 칸보다 길 때 흐르는 빠르기(논리 픽셀/초)와 처음·끝에서 쉬는 시간(초).</summary>
        private const float ScrollSpeed = 22f, ScrollRest = 2f;

        // 글은 곡·언어·초가 바뀔 때만 만든다(매 프레임 문자열을 만들지 않게, 작업 규칙 1번).
        private BandSongId? shown;
        private Language lang = (Language)(-1);
        private string title, tags, restText, lengthText, timeText;
        private int timeShown = -1;

        /// <summary>오른쪽 위에 칸을 그리고 아래 끝 y를 돌려준다. right·y는 화면 픽셀.</summary>
        public float Draw(float right, float y, float s, SaveData save)
        {
            var player = MusicPlayer.Instance;
            if (player == null || save == null) return y;
            MusicPlayer.NoteHudDrawn();
            Refresh(player);
            var view = player.Current.HasValue ? (PlayerView)save.PlayerView : PlayerView.Hidden;
            if (view == PlayerView.Open) return DrawOpen(player, right, y, s, save);
            if (view == PlayerView.Small) return DrawSmall(player, right, y, s, save);
            return DrawHidden(player, right, y, s, save);
        }

        private float DrawHidden(MusicPlayer player, float right, float y, float s, SaveData save)
        {
            var ks = Hud.Style(11, TextAnchor.MiddleCenter, true);
            string key = PlayInput.KeyName("Music");
            float kw = Mathf.Max(18 * s, Hud.TextWidth(key, ks) + 8 * s);
            float w = kw + 34 * s;
            var r = new Rect(right - w, y, w, HiddenH * s);
            Panel(r, HiddenH / 2 * s, player.Current);
            PlayerIcons.Draw(new Rect(r.x + 9 * s, r.y + 6 * s, 14 * s, 14 * s), PlayerIcon.Note, player.Playing || Hover(r) ? UiSkin.PlayerAccent : UiSkin.PlayerText);
            var kr = new Rect(r.x + 27 * s, r.y + 4 * s, kw, 18 * s);
            UiSkin.Round(kr, 5 * s, UiSkin.PlayerCardOn);
            UiSkin.Label(kr, key, ks, UiSkin.PlayerText);
            // 노래가 나오는 중이면 칸을 다시 펴고, 꺼져 있으면 목록 창을 연다.
            if (Clicked(r))
            {
                if (player.Current.HasValue) SetView(save, PlayerView.Small);
                else MusicPlayerScreen.TryOpen(save);
            }
            return r.yMax;
        }

        private float DrawSmall(MusicPlayer player, float right, float y, float s, SaveData save)
        {
            var r = new Rect(right - SmallW * s, y, SmallW * s, SmallH * s);
            Panel(r, SmallH / 2 * s, player.Current);
            Cover(new Rect(r.x + 4 * s, r.y + 4 * s, 34 * s, 24 * s), 12 * s, player);
            float tx = r.x + 45 * s, tw = r.width - (45 + 32) * s;
            ScrollText(new Rect(tx, r.y + 5 * s, tw, 16 * s), player.Resting ? restText : title, Hud.Style(11, TextAnchor.MiddleLeft), player.Playing ? UiSkin.PlayerText : UiSkin.PlayerDim, s);
            Progress(new Rect(tx, r.y + 23 * s, tw, 3 * s), player, 0f);
            var pause = new Rect(r.xMax - 28 * s, r.y + 6 * s, 20 * s, 20 * s);
            if (IconButton(pause, player.Playing || player.Resting ? PlayerIcon.Pause : PlayerIcon.Play, s, 3, UiSkin.PlayerText)) player.TogglePause();
            else if (Clicked(r)) SetView(save, PlayerView.Open);
            return r.yMax;
        }

        private float DrawOpen(MusicPlayer player, float right, float y, float s, SaveData save)
        {
            var r = new Rect(right - OpenW * s, y, OpenW * s, OpenH * s);
            Panel(r, 14 * s, player.Current);
            var cover = new Rect(r.x + 10 * s, r.y + 10 * s, 86 * s, 59 * s);
            Cover(cover, 7 * s, player);
            float tx = cover.xMax + 10 * s, tw = r.xMax - 12 * s - tx;
            var fold = new Rect(r.xMax - 42 * s, r.y + 8 * s, 16 * s, 16 * s);
            var hide = new Rect(r.xMax - 24 * s, r.y + 8 * s, 16 * s, 16 * s);
            ScrollText(new Rect(tx, r.y + 9 * s, fold.x - 4 * s - tx, 17 * s), title, Hud.Style(12, TextAnchor.MiddleLeft, true), UiSkin.PlayerText, s);
            UiSkin.Label(new Rect(tx, r.y + 27 * s, tw, 16 * s), player.Resting ? restText : tags, Hud.Style(11, TextAnchor.MiddleLeft), UiSkin.PlayerDim);
            var bar = new Rect(tx, r.y + 48 * s, tw, 4 * s);
            Progress(bar, player, 10 * s);
            UiSkin.Label(new Rect(tx, r.y + 54 * s, tw / 2, 16 * s), timeText, Hud.Style(10, TextAnchor.MiddleLeft), UiSkin.PlayerDim);
            UiSkin.Label(new Rect(tx + tw / 2, r.y + 54 * s, tw / 2, 16 * s), lengthText, Hud.Style(10, TextAnchor.MiddleRight), UiSkin.PlayerDim);

            float cy = r.y + 93 * s, cx = r.center.x, b = 26 * s;
            var mode = MusicPlayerRules.ModeOf(save);
            if (IconButton(Around(cx - 80 * s, cy, b), ModeIcon(mode), s, 5, mode == PlayerMode.InOrder ? UiSkin.PlayerText : UiSkin.PlayerAccent)) SetMode(save, MusicPlayerRules.NextMode(mode));
            if (IconButton(Around(cx - 42 * s, cy, b), PlayerIcon.Previous, s, 4, UiSkin.PlayerText)) player.Step(-1);
            var go = Around(cx, cy, 32 * s);
            RoundFace(go, player.Playing || player.Resting ? PlayerIcon.Pause : PlayerIcon.Play, Hover(go));
            if (Clicked(go)) player.TogglePause();
            if (IconButton(Around(cx + 42 * s, cy, b), PlayerIcon.Next, s, 4, UiSkin.PlayerText)) player.Step(1);
            if (IconButton(Around(cx + 80 * s, cy, b), PlayerIcon.List, s, 5, UiSkin.PlayerText)) MusicPlayerScreen.TryOpen(save);
            if (IconButton(fold, PlayerIcon.Fold, s, 2, UiSkin.PlayerDim)) SetView(save, PlayerView.Small);
            if (IconButton(hide, PlayerIcon.Close, s, 3, UiSkin.PlayerDim)) SetView(save, PlayerView.Hidden);
            // 진행 줄은 가늘어서 위아래로 넉넉히 누를 수 있게 한다.
            var e = Event.current;
            var grab = new Rect(bar.x, bar.y - 5 * s, bar.width, 14 * s);
            if (Clicked(grab)) player.Seek((e.mousePosition.x - bar.x) / bar.width);
            else if (Clicked(cover)) SetView(save, PlayerView.Small);
            else Clicked(r); // 칸 빈 자리를 눌러도 아래 세계가 눌리지 않게
            return r.yMax;
        }

        // ---------- 그리기 도구 (목록 창과 같이 쓴다) ----------

        /// <summary>재생 방식 그림. 차례대로일 때는 섞기 그림을 켜지지 않은 색으로 둔다.</summary>
        public static PlayerIcon ModeIcon(PlayerMode mode) { return mode == PlayerMode.RepeatOne ? PlayerIcon.RepeatOne : PlayerIcon.Shuffle; }

        private static void Panel(Rect r, float radius, BandSongId? song)
        {
            HudZones.Mark(r); // 안내 창과 말풍선이 이 칸을 비키게
            UiSkin.RoundPicture(r, radius, PlayerBackdrop.Get(song), Color.white);
        }

        private static void Cover(Rect r, float radius, MusicPlayer player)
        {
            UiSkin.Round(r, radius, UiSkin.PlayerCard);
            UiSkin.RoundPicture(r, radius, PictureCache.Get(SongPickerScreen.PictureOf(player.Current.Value)), player.Playing ? Color.white : new Color(0.7f, 0.7f, 0.74f, 1f));
        }

        /// <summary>진행 줄. knob = 손잡이 지름(0이면 없음).</summary>
        public static void Progress(Rect r, MusicPlayer player, float knob)
        {
            UiSkin.Round(r, r.height / 2, UiSkin.PlayerTrack);
            float v = Mathf.Clamp01((float)(player.Position / MusicPlayerRules.Seconds(player.Current.Value)));
            if (v > 0f) UiSkin.Round(new Rect(r.x, r.y, Mathf.Max(r.height, r.width * v), r.height), r.height / 2, UiSkin.PlayerAccent);
            if (knob > 0f) PlayerIcons.Draw(Around(r.x + r.width * v, r.center.y, knob), PlayerIcon.Dot, UiSkin.PlayerAccent);
        }

        private static Rect Around(float cx, float cy, float size) { return new Rect(cx - size / 2, cy - size / 2, size, size); }

        /// <summary>바탕 없는 그림 단추. 마우스를 올리면 옅은 둥근 판이 깔린다.</summary>
        private static bool IconButton(Rect r, PlayerIcon icon, float s, float inset, Color color)
        {
            bool hover = Hover(r);
            if (hover) UiSkin.Round(r, r.width / 2, UiSkin.PlayerCardOn);
            PlayerIcons.Draw(new Rect(r.x + inset * s, r.y + inset * s, r.width - 2 * inset * s, r.height - 2 * inset * s), icon, hover ? UiSkin.PlayerAccent : color);
            return Clicked(r);
        }

        /// <summary>둥근 재생 단추(플레이어에 하나).</summary>
        public static void RoundFace(Rect r, PlayerIcon icon, bool hover)
        {
            PlayerIcons.Draw(r, PlayerIcon.Dot, hover ? UiSkin.PlayerAccentHover : UiSkin.PlayerAccent);
            float k = r.width * 0.26f;
            PlayerIcons.Draw(new Rect(r.x + k, r.y + k, r.width - 2 * k, r.height - 2 * k), icon, UiSkin.PlayerInk);
        }

        private static bool Hover(Rect r) { return !PauseService.IsPaused && r.Contains(Event.current.mousePosition); }

        private static bool Clicked(Rect r)
        {
            var e = Event.current;
            if (e.type != EventType.MouseDown || e.button != 0 || !Hover(r)) return false;
            e.Use();
            return true;
        }

        /// <summary>한 줄 글. 칸보다 길면 처음에서 쉬었다가 왼쪽으로 천천히 흐르고 끝에서 쉰다.</summary>
        private static void ScrollText(Rect r, string text, GUIStyle style, Color color, float s)
        {
            float over = Hud.TextWidth(text, style) - r.width;
            if (over <= 0f) { UiSkin.Label(r, text, style, color); return; }
            float move = over / (ScrollSpeed * s), t = Mathf.Repeat(Time.unscaledTime, move + ScrollRest * 2) - ScrollRest;
            float x = Mathf.Clamp01(t / move) * over;
            HudZones.BeginAllowEdge(); // 칸 밖은 일부러 잘라 그린다
            GUI.BeginGroup(r);
            UiSkin.Label(new Rect(-Mathf.Round(x), 0, r.width + over + 2, r.height), text, style, color);
            GUI.EndGroup();
            HudZones.EndAllowEdge();
        }

        private static void SetView(SaveData save, PlayerView view)
        {
            save.PlayerView = (int)view;
            UiAudio.Play(UiSfx.Move);
        }

        public static void SetMode(SaveData save, PlayerMode mode)
        {
            save.PlayerMode = (int)mode;
            UiAudio.Play(UiSfx.Change);
        }

        private void Refresh(MusicPlayer player)
        {
            if (!player.Current.HasValue) return;
            if (!shown.HasValue || shown.Value != player.Current.Value || lang != Loc.Current)
            {
                shown = player.Current;
                lang = Loc.Current;
                title = StagePanel.SongName(shown.Value);
                tags = SongPickerScreen.TagsOf(shown.Value);
                restText = Loc.Get("player.resting");
                lengthText = TimeText(MusicPlayerRules.Seconds(shown.Value));
                timeShown = -1;
            }
            int now = (int)player.Position;
            if (now == timeShown) return;
            timeShown = now;
            timeText = TimeText(now);
        }

        public static string TimeText(double seconds)
        {
            int n = (int)seconds;
            return (n / 60) + ":" + (n % 60).ToString("00");
        }
    }
}
