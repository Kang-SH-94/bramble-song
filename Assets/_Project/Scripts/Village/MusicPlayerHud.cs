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
        private const float SmallW = 178f, SmallH = 30f, OpenW = 244f, OpenH = 104f, HiddenH = 24f;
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
            float w = kw + 28 * s;
            var r = new Rect(right - w, y, w, HiddenH * s);
            Hud.Box(r, 0.75f);
            PlayerIcons.Draw(new Rect(r.x + 6 * s, r.y + 5 * s, 14 * s, 14 * s), PlayerIcon.Note, player.Playing ? UiSkin.Accent : UiSkin.Dim);
            var kr = new Rect(r.x + 24 * s, r.y + 3 * s, kw, 18 * s);
            UiSkin.KeyFaceRect(kr, s, Hover(r));
            UiSkin.Label(new Rect(kr.x, kr.y - s, kr.width, kr.height), key, ks, UiSkin.KeyText);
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
            Hud.Box(r, 0.8f);
            Cover(new Rect(r.x + 5 * s, r.y + 5 * s, 28 * s, 20 * s), player);
            float tx = r.x + 38 * s, tw = r.width - (38 + 26) * s;
            ScrollText(new Rect(tx, r.y + 4 * s, tw, 16 * s), player.Resting ? restText : title, Hud.Style(11, TextAnchor.MiddleLeft), player.Playing ? UiSkin.Text : UiSkin.Dim, s);
            Progress(new Rect(tx, r.y + 22 * s, tw, 2 * s), player);
            var pause = new Rect(r.xMax - 24 * s, r.y + 6 * s, 18 * s, 18 * s);
            if (IconButton(pause, player.Playing || player.Resting ? PlayerIcon.Pause : PlayerIcon.Play, s, 3)) player.TogglePause();
            else if (Clicked(r)) SetView(save, PlayerView.Open);
            return r.yMax;
        }

        private float DrawOpen(MusicPlayer player, float right, float y, float s, SaveData save)
        {
            var r = new Rect(right - OpenW * s, y, OpenW * s, OpenH * s);
            Hud.Box(r, 0.86f);
            var cover = new Rect(r.x + 10 * s, r.y + 10 * s, 76 * s, 52 * s);
            Cover(cover, player);
            float tx = cover.xMax + 8 * s, tw = r.xMax - 10 * s - tx;
            // 제목 오른쪽에 접기·숨기기
            var fold = new Rect(r.xMax - 44 * s, r.y + 8 * s, 16 * s, 16 * s);
            var hide = new Rect(r.xMax - 26 * s, r.y + 8 * s, 16 * s, 16 * s);
            ScrollText(new Rect(tx, r.y + 8 * s, fold.x - 4 * s - tx, 17 * s), title, Hud.Style(12, TextAnchor.MiddleLeft, true), UiSkin.Accent, s);
            UiSkin.Label(new Rect(tx, r.y + 26 * s, tw, 16 * s), player.Resting ? restText : tags, Hud.Style(11, TextAnchor.MiddleLeft), UiSkin.Dim);
            var bar = new Rect(tx, r.y + 45 * s, tw, 3 * s);
            Progress(bar, player);
            var ts = Hud.Style(10, TextAnchor.MiddleLeft);
            UiSkin.Label(new Rect(tx, r.y + 49 * s, tw / 2, 14 * s), timeText, ts, UiSkin.Dim);
            UiSkin.Label(new Rect(tx + tw / 2, r.y + 49 * s, tw / 2, 14 * s), lengthText, Hud.Style(10, TextAnchor.MiddleRight), UiSkin.Dim);

            float by = r.y + 70 * s, b = 24 * s;
            var mode = MusicPlayerRules.ModeOf(save);
            if (IconButton(new Rect(r.x + 10 * s, by, b, b), ModeIcon(mode), s, 5)) SetMode(save, MusicPlayerRules.NextMode(mode));
            float cx = r.center.x;
            if (IconButton(new Rect(cx - b * 0.5f - 36 * s, by, b, b), PlayerIcon.Previous, s, 5)) player.Step(-1);
            if (RoundButton(new Rect(cx - 14 * s, by - 2 * s, 28 * s, 28 * s), player.Playing || player.Resting ? PlayerIcon.Pause : PlayerIcon.Play, s)) player.TogglePause();
            if (IconButton(new Rect(cx - b * 0.5f + 36 * s, by, b, b), PlayerIcon.Next, s, 5)) player.Step(1);
            if (IconButton(new Rect(r.xMax - 10 * s - b, by, b, b), PlayerIcon.List, s, 4)) MusicPlayerScreen.TryOpen(save);
            if (IconButton(fold, PlayerIcon.Fold, s, 2)) SetView(save, PlayerView.Small);
            if (IconButton(hide, PlayerIcon.Close, s, 3)) SetView(save, PlayerView.Hidden);
            // 진행 줄은 가늘어서 위아래로 넉넉히 누를 수 있게 한다.
            var e = Event.current;
            var grab = new Rect(bar.x, bar.y - 4 * s, bar.width, 11 * s);
            if (Clicked(grab)) player.Seek((e.mousePosition.x - bar.x) / bar.width);
            else if (Clicked(cover)) SetView(save, PlayerView.Small);
            else Clicked(r); // 칸 빈 자리를 눌러도 아래 세계가 눌리지 않게
            return r.yMax;
        }

        // ---------- 그리기 도구 (목록 창과 같이 쓴다) ----------

        public static PlayerIcon ModeIcon(PlayerMode mode)
        {
            return mode == PlayerMode.Shuffle ? PlayerIcon.Shuffle : mode == PlayerMode.RepeatOne ? PlayerIcon.RepeatOne : PlayerIcon.InOrder;
        }

        private static void Cover(Rect r, MusicPlayer player)
        {
            UiSkin.Fill(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), UiSkin.WoodDark);
            UiSkin.Fill(r, UiSkin.BarEmpty);
            PictureCache.DrawCover(r, PictureCache.Get(SongPickerScreen.PictureOf(player.Current.Value)), player.Playing ? Color.white : new Color(0.75f, 0.72f, 0.68f, 1f));
        }

        private static void Progress(Rect r, MusicPlayer player)
        {
            UiSkin.Fill(r, UiSkin.BarEmpty);
            float v = Mathf.Clamp01((float)(player.Position / MusicPlayerRules.Seconds(player.Current.Value)));
            UiSkin.Fill(new Rect(r.x, r.y, r.width * v, r.height), UiSkin.AccentFill);
        }

        /// <summary>바탕 없는 그림 단추. 마우스를 올리면 옅은 판이 깔린다.</summary>
        private static bool IconButton(Rect r, PlayerIcon icon, float s, float inset)
        {
            bool hover = Hover(r);
            if (hover) UiSkin.Fill(r, UiSkin.Selected);
            PlayerIcons.Draw(new Rect(r.x + inset * s, r.y + inset * s, r.width - 2 * inset * s, r.height - 2 * inset * s), icon, hover ? UiSkin.Accent : UiSkin.Text);
            return Clicked(r);
        }

        /// <summary>둥근 재생 단추(플레이어에 하나).</summary>
        public static void RoundFace(Rect r, PlayerIcon icon, bool hover)
        {
            PlayerIcons.Draw(r, PlayerIcon.Dot, hover ? UiSkin.RoleGoHover : UiSkin.RoleGo);
            float k = r.width * 0.27f;
            PlayerIcons.Draw(new Rect(r.x + k, r.y + k, r.width - 2 * k, r.height - 2 * k), icon, UiSkin.TextOnDark);
        }

        private static bool RoundButton(Rect r, PlayerIcon icon, float s)
        {
            RoundFace(r, icon, Hover(r));
            return Clicked(r);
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
