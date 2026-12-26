// 역할: 화면 위 "목동 Lv + 경험치 막대" 칸과 그 움직임(경험치 방울이 막대로 날아가 차오름, 레벨 업 판)을 그린다.
//       칸을 누르면 레벨 창(ShepherdLevelScreen)이 열린다.
// 붙이는 곳: 없음 (정적 도구). 지도(MapHeader 오른쪽)·마을(위 줄 아래)·서식지(왼쪽 위 정보 창 오른쪽)가 OnGUI에서 Draw를 부른다.
// 왜: 레벨이 서식지·악기를 여는 기준이라 늘 보여야 하고, 무엇을 해서 올랐는지 눈으로 느껴져야 한다(사용자 요청).
//     글자가 날아가는 것은 어색하다는 소감으로, 작은 음표 방울이 날아가고 숫자는 막대 옆에 잠깐 뜬다.
// 움직임은 은은하게: 번쩍임 없이 부드러운 빛과 작은 별만 쓴다(작업 규칙 10번).
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public static class ShepherdLevelHud
    {
        public const float Width = 196f;
        public const float Height = 28f;
        /// <summary>레벨 업 판 너비(설계 픽셀).</summary>
        public const float BannerWidth = 236f;
        private const float FlySeconds = 0.6f, FillSeconds = 1.0f, GainSeconds = 2.4f, BannerSeconds = 4f;
        private const int Orbs = 5;

        /// <summary>레벨 업 판의 아래 끝(화면 y). 안 떠 있으면 0. 그 아래 칸(다음 목표)이 비키는 데 쓴다.</summary>
        [NoAutoStaticsCleanup]
        public static float BannerBottom { get; private set; }

        /// <summary>칸 오른쪽 바깥에 뜨는 "+40"의 오른쪽 끝(화면 x). 안 떠 있으면 0. 알림 말풍선이 비키는 데 쓴다.</summary>
        [NoAutoStaticsCleanup]
        public static float GainRight { get; private set; }

        // 빠른 Play(도메인 다시 읽기 끔): 아래 값은 ResetStatics가 Play마다 되돌린다.
        [NoAutoStaticsCleanup] private static SaveData forSave;
        [NoAutoStaticsCleanup] private static float shownExp = -1f;
        [NoAutoStaticsCleanup] private static int animFrom, animTo;
        [NoAutoStaticsCleanup] private static float animStart = -1f;
        [NoAutoStaticsCleanup] private static Vector2 source;
        [NoAutoStaticsCleanup] private static bool hasSource;
        [NoAutoStaticsCleanup] private static float bannerStart = -1f;
        [NoAutoStaticsCleanup] private static int bannerLevel;
        [NoAutoStaticsCleanup] private static string bannerTitle, bannerBody, gainText, levelText;
        [NoAutoStaticsCleanup] private static int levelTextFor = -1;
        [NoAutoStaticsCleanup] private static Language levelTextLang = (Language)(-1);
        [NoAutoStaticsCleanup] private static readonly List<LevelUnlock> unlocks = new List<LevelUnlock>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            forSave = null;
            shownExp = -1f;
            animStart = -1f;
            hasSource = false;
            bannerStart = -1f;
            BannerBottom = 0;
            GainRight = 0;
            bannerTitle = bannerBody = gainText = levelText = null;
            levelTextFor = -1;
            levelTextLang = (Language)(-1);
            unlocks.Clear();
        }

        /// <summary>다음 경험치 방울이 날아오기 시작할 화면 자리(GUI 좌표). 테이밍한 라비 자리 등. 없으면 화면 가운데.</summary>
        public static void SetSource(Vector2 guiPos)
        {
            source = guiPos;
            hasSource = true;
        }

        /// <summary>칸을 그리고 움직임을 돌린다. (x, y)는 칸 왼쪽 위(화면 픽셀). 그린 칸 자리를 돌려준다.</summary>
        public static Rect Draw(float x, float y, float s, SaveData save)
        {
            var r = new Rect(x, y, Width * s, Height * s);
            if (save == null) return r;
            float now = Time.unscaledTime;
            if (!ReferenceEquals(save, forSave) || shownExp < 0 || save.ShepherdExp < animTo && animStart < 0 || save.ShepherdExp < shownExp)
            {
                // 다른 저장을 불러왔거나 처음 그릴 때: 움직임 없이 지금 값으로 맞춘다.
                forSave = save;
                shownExp = save.ShepherdExp;
                animFrom = animTo = save.ShepherdExp;
                animStart = -1f;
                bannerStart = -1f;
            }
            if (animStart < 0 && save.ShepherdExp > animTo) StartAnim(save.ShepherdExp, now);
            Advance(now);

            Hud.Box(r, 0.85f);
            int level = ShepherdLevelRules.LevelOfExp((int)shownExp);
            int inLevel, need;
            ShepherdLevelRules.Progress((int)shownExp, out inLevel, out need);
            float frac = need > 0 ? Mathf.Clamp01((shownExp - ShepherdLevelRules.TotalFor(level)) / need) : 1f;
            var bar = DrawChipBody(r, s, level, frac, CanClick && r.Contains(Event.current.mousePosition));
            DrawBarGlow(bar, s, frac, now);
            DrawOrbs(bar, s, now);
            DrawGain(r, s, now);
            DrawBanner(r, s, now);
            HandleClick(r);
            return r;
        }

        /// <summary>
        /// 레벨 칸 속(별·레벨·막대·"›" 단추). 누를 수 있다는 것이 보이게 오른쪽 끝에 작은 단추를 두고, 마우스를 올리면 칸이 밝아진다.
        /// 도움말 카드 그림(TutorialCardWidgets)도 이걸로 그려 게임과 늘 같은 모습이다. 막대 자리를 돌려준다.
        /// </summary>
        public static Rect DrawChipBody(Rect r, float s, int level, float frac, bool hover)
        {
            if (hover) Hud.Fill(new Rect(r.x + 5 * s, r.y + 4 * s, r.width - 10 * s, r.height - 8 * s), HoverTint);
            UiSkin.Icon(new Rect(r.x + 10 * s, r.y + 10 * s, 8 * s, 8 * s), UiIcon.Star, UiSkin.Accent);
            UiSkin.Label(new Rect(r.x + 22 * s, r.y, 80 * s, r.height), LevelText(level), Hud.Style(11, TextAnchor.MiddleLeft, true), UiSkin.Accent);
            var bar = new Rect(r.x + 100 * s, r.y + 10 * s, r.width - 130 * s, 8 * s);
            DrawBar(bar, s, frac);
            var button = new Rect(r.xMax - 24 * s, r.y + 6 * s, 16 * s, 16 * s);
            Hud.Fill(new Rect(button.x - s, button.y - s, button.width + 2 * s, button.height + 2 * s), UiSkin.Wood);
            Hud.Fill(button, hover ? UiSkin.KeyFaceHover : UiSkin.Selected);
            UiSkin.Icon(new Rect(button.x + 4 * s, button.y + 4 * s, 8 * s, 8 * s), UiIcon.Arrow, UiSkin.Text);
            return bar;
        }

        private static readonly Color HoverTint = new Color(1f, 0.86f, 0.5f, 0.35f);

        private static bool CanClick { get { return !BrambleSong.UI.PauseService.IsPaused && BrambleSong.UI.UiRoot.Instance != null; } }

        private static void StartAnim(int target, float now)
        {
            animFrom = (int)shownExp;
            animTo = target;
            animStart = now;
            gainText = "+" + (animTo - animFrom);
            if (!hasSource) source = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            hasSource = false;
        }

        private static void Advance(float now)
        {
            if (animStart < 0) return;
            float t = now - animStart - FlySeconds;
            float before = shownExp;
            if (t <= 0) shownExp = animFrom;
            else
            {
                float p = Mathf.Clamp01(t / FillSeconds);
                p = 1f - (1f - p) * (1f - p) * (1f - p); // 처음 빠르고 끝에 천천히
                shownExp = animFrom + (animTo - animFrom) * p;
            }
            int lvBefore = ShepherdLevelRules.LevelOfExp((int)before), lvNow = ShepherdLevelRules.LevelOfExp((int)shownExp);
            if (lvNow > lvBefore) StartBanner(lvBefore, lvNow, now);
            if (t >= FillSeconds && now - animStart > GainSeconds)
            {
                animStart = -1f;
                shownExp = animTo;
            }
        }

        private static void StartBanner(int from, int to, float now)
        {
            bannerStart = now;
            bannerLevel = to;
            bannerTitle = Hud.Format("level.up", "레벨 업!  목동 Lv{0}", to);
            ShepherdLevelRules.UnlocksBetween(from, to, unlocks);
            if (unlocks.Count == 0) bannerBody = null;
            else
            {
                string names = "";
                for (int i = 0; i < unlocks.Count; i++) names += (i > 0 ? ", " : "") + UnlockName(unlocks[i]);
                bannerBody = Hud.Format("level.up.opened", "새로 열림: {0}", names);
            }
            AudioService.PlaySfx(SoundKeys.JingleLevelUp, 0.7f);
            PlayJournal.Write("목동 레벨", "Lv" + to);
        }

        private static string LevelText(int level)
        {
            var lang = BrambleSong.Localization.Loc.Current;
            if (levelText == null || levelTextFor != level || levelTextLang != lang)
            {
                levelText = Hud.Format("level.chip", "목동 Lv{0}", level);
                levelTextFor = level;
                levelTextLang = lang;
            }
            return levelText;
        }

        private static void DrawBar(Rect bar, float s, float frac)
        {
            Hud.Fill(new Rect(bar.x - s, bar.y - s, bar.width + 2 * s, bar.height + 2 * s), UiSkin.Outline);
            Hud.Fill(bar, UiSkin.BarEmpty);
            float fw = Mathf.Round(bar.width * frac);
            if (fw > 0)
            {
                Hud.Fill(new Rect(bar.x, bar.y, fw, bar.height), UiSkin.AccentFill);
                Hud.Fill(new Rect(bar.x, bar.y, fw, Mathf.Max(s, Mathf.Round(bar.height / 3))), UiSkin.KeyFaceHover);
            }
            for (int i = 1; i < 10; i++) Hud.Fill(new Rect(bar.x + Mathf.Round(bar.width * i / 10f), bar.y, s, bar.height), new Color(0, 0, 0, 0.16f));
        }

        /// <summary>차오르는 동안 막대 끝에 부드러운 빛 (번쩍임 아님).</summary>
        private static void DrawBarGlow(Rect bar, float s, float frac, float now)
        {
            float fw = Mathf.Round(bar.width * frac);
            if (fw <= 0 || animStart < 0 || now - animStart <= FlySeconds || now - animStart >= FlySeconds + FillSeconds) return;
            var glow = UiSkin.KeyFaceHover;
            glow.a = 0.55f;
            Hud.Fill(new Rect(bar.x + Mathf.Max(0, fw - 6 * s), bar.y, Mathf.Min(6 * s, fw), bar.height), glow);
        }

        /// <summary>경험치 방울: 음표 다섯 개가 조금씩 늦게 출발해 휘어지며 막대 끝으로 날아간다.</summary>
        private static void DrawOrbs(Rect bar, float s, float now)
        {
            if (animStart < 0) return;
            float t = now - animStart;
            if (t > FlySeconds + 0.3f) return;
            var end = new Vector2(bar.xMax - 4 * s, bar.center.y);
            for (int i = 0; i < Orbs; i++)
            {
                float p = Mathf.Clamp01((t - i * 0.06f) / FlySeconds);
                if (p <= 0 || p >= 1) continue;
                float e = p * p; // 처음 느리고 끝에 빨리 (막대로 빨려 드는 느낌)
                // 위로 휘는 곡선: 출발과 도착 사이 위쪽 조정점 (방울마다 조금씩 다르게)
                var ctrl = new Vector2(Mathf.Lerp(source.x, end.x, 0.3f) + (i - 2) * 18 * s, Mathf.Min(source.y, end.y) - 30 * s - i * 6 * s);
                var a = Vector2.Lerp(source, ctrl, e);
                var b = Vector2.Lerp(ctrl, end, e);
                var pos = Vector2.Lerp(a, b, e);
                var col = UiSkin.Accent;
                col.a = p < 0.85f ? 1f : (1f - p) / 0.15f;
                UiSkin.Icon(new Rect(pos.x - 4 * s, pos.y - 4 * s, 8 * s, 8 * s), UiIcon.Note, col);
            }
        }

        /// <summary>얻은 수 "+40"을 막대 오른쪽 바깥에 잠깐 보인다.</summary>
        private static void DrawGain(Rect chip, float s, float now)
        {
            GainRight = 0;
            if (animStart < 0 || gainText == null) return;
            float t = now - animStart - FlySeconds * 0.8f;
            if (t < 0 || t > GainSeconds) return;
            var col = UiSkin.GoodOnDark; // 칸 밖 세계 위에 뜨는 글
            col.a = t < GainSeconds - 0.5f ? 1f : (GainSeconds - t) / 0.5f;
            var r = new Rect(chip.xMax + 4 * s, chip.y, 48 * s, chip.height);
            GainRight = r.xMax;
            HudZones.Mark(r);
            UiSkin.Label(r, gainText, Hud.Style(11, TextAnchor.MiddleLeft, true), col);
        }

        /// <summary>레벨 업 판: 칸 바로 아래로 내려오고, 칸 둘레로 작은 별이 퍼진다.</summary>
        private static void DrawBanner(Rect chip, float s, float now)
        {
            BannerBottom = 0;
            if (bannerStart < 0) return;
            float t = now - bannerStart;
            if (t > BannerSeconds) { bannerStart = -1f; return; }
            // 작은 별: 칸 가운데에서 퍼지며 흐려진다
            if (t < 0.9f)
            {
                var c = UiSkin.KeyFaceHover;
                c.a = 1f - t / 0.9f;
                for (int k = 0; k < 6; k++)
                {
                    float ang = k * Mathf.PI / 3 + t * 1.5f, d = (18 + t * 50) * s;
                    Hud.Fill(new Rect(chip.center.x + Mathf.Cos(ang) * d * 1.6f, chip.center.y + Mathf.Sin(ang) * d * 0.6f, 2 * s, 2 * s), c);
                }
            }
            float p = Mathf.Clamp01(t / 0.35f);
            p = 1f - (1f - p) * (1f - p) * (1f - p);
            float w = BannerWidth * s;
            var titleStyle = Hud.Style(11, TextAnchor.UpperLeft, true);
            var bodyStyle = Hud.Style(11);
            float bodyH = bannerBody != null ? Mathf.Max(16 * s, Hud.TextHeight(bannerBody, bodyStyle, w - 44 * s)) : 0f;
            // 레벨 칸 아래에서 살짝 내려오며 나타난다. 위 끝은 늘 칸 아래(겹치지 않게): 예전엔 처음 몇 프레임 칸 아래쪽을 덮었다(12-17 일지 "화면겹침").
            var r = new Rect(chip.x, chip.yMax + (2 + 4 * p) * s, w, 30 * s + bodyH);
            BannerBottom = r.yMax;
            Hud.Box(r, 0.92f);
            UiSkin.Icon(new Rect(r.x + 12 * s, r.y + 10 * s, 16 * s, 16 * s), UiIcon.Star, UiSkin.Accent);
            UiSkin.Label(new Rect(r.x + 34 * s, r.y + 7 * s, w - 44 * s, 16 * s), bannerTitle, titleStyle, UiSkin.Accent);
            if (bannerBody != null) UiSkin.Label(new Rect(r.x + 34 * s, r.y + 23 * s, w - 44 * s, bodyH), bannerBody, bodyStyle, UiSkin.Good);
        }

        private static void HandleClick(Rect r)
        {
            var e = Event.current;
            if (e == null || e.type != EventType.MouseDown || e.button != 0 || !r.Contains(e.mousePosition)) return;
            if (!CanClick) return;
            e.Use();
            AudioService.PlaySfx(SoundKeys.UiOpen);
            BrambleSong.UI.UiRoot.Instance.Push(new ShepherdLevelScreen());
        }

        /// <summary>레벨로 열리는 것의 이름(레벨 창 표·레벨 업 판).</summary>
        public static string UnlockName(LevelUnlock u)
        {
            switch (u)
            {
                case LevelUnlock.Glade: return Hud.Format("level.unlock.glade", "{0} · 피리", HintText.HabitatName(HabitatId.Glade));
                case LevelUnlock.Drum: return Hud.Text("level.unlock.drum", "북 만들기");
                case LevelUnlock.Harp: return Hud.Text("level.unlock.harp", "하프 만들기");
                case LevelUnlock.Spring: return HintText.HabitatName(HabitatId.Spring);
                case LevelUnlock.CompanionSlot2: return Hud.Text("level.unlock.slot2", "동료 칸 2");
                case LevelUnlock.Swamp: return HintText.HabitatName(HabitatId.Swamp);
                case LevelUnlock.Grade2: return Hud.Text("level.unlock.grade2", "악기 다듬기 2단계");
                case LevelUnlock.Cave: return HintText.HabitatName(HabitatId.Cave);
                case LevelUnlock.CompanionSlot3: return Hud.Text("level.unlock.slot3", "동료 칸 3");
                case LevelUnlock.Grade3: return Hud.Text("level.unlock.grade3", "악기 다듬기 3단계");
                default: return "";
            }
        }
    }
}
