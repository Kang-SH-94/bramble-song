// 역할: 오늘의 노래를 부르는 화면. 시범, 직접 부르기, 결과 창까지. 판정은 SingGame, 소리는 SingVoicePlayer가 맡고 여기서는 그리고 잇는다.
// 붙이는 곳: 없음(평범한 클래스). TodaySongDesk가 노래를 고른 뒤 열고, Update와 Draw를 부른다.
using BrambleSong.Art;
using BrambleSong.Audio;
using BrambleSong.Controls;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.UI;
using BrambleSong.Village;
using UnityEngine;

namespace BrambleSong
{
    public enum SingStageStep { Closed = 0, Sing = 1, Demo = 2, DemoEnd = 3, Result = 4 }

    public sealed class TodaySongStage
    {
        private const float GuardSeconds = 0.6f;    // 결과 창이 뜨자마자 부르던 키로 닫히지 않게
        private const double TailBeats = 0.6;       // 다 부른 뒤 결과까지의 여운
        private const int PetalMax = 48, TrailMax = 40;
        private const float TrailGap = 2.5f;        // 자취 점 사이(논리 픽셀)

        private static readonly Color ArtTint = new Color(1f, 1f, 1f, 0.55f), Dim = new Color(0.04f, 0.07f, 0.05f, 0.45f);
        private static readonly Color LaneLine = new Color(0.54f, 0.35f, 0.16f, 0.22f), PillPaper = new Color(1f, 0.98f, 0.94f, 0.92f);
        private static readonly Color CountInk = new Color32(255, 243, 207, 255), NoteWait = new Color(0.48f, 0.35f, 0.23f, 0.66f);
        private static readonly Color Ink = new Color32(90, 53, 18, 255), ReleaseInk = new Color32(138, 58, 28, 255);

        private struct Petal { public float X, Y, Angle, Speed, Age, Spin; }

        private readonly Transform host;
        private readonly SingPathTexture path = new SingPathTexture();
        private readonly Petal[] petals = new Petal[PetalMax];
        private readonly Vector2[] trail = new Vector2[TrailMax];
        private int petalCount, trailCount;

        private SongId id;
        private SingSong song;
        private SingGame game;
        private SingPitchGame pitch;
        private SingBreathGame breath;
        private SingVoicePlayer voice;
        private TodaySongColors colors;
        private double beat;
        private float stepAt;
        private readonly int[] gradeSeen = new int[8]; // 소절마다 꽃잎을 터뜨렸는지

        // 결과 창 글(한 번만 만든다)
        private bool great, byOrgel;
        private string coinText;

        public SingStageStep Step { get; private set; }
        /// <summary>노래를 끝까지 불렀을 때(잘 불렀는지). 규칙과 저장은 여는 쪽이 맡고, 받은 멜을 돌려준다.</summary>
        public System.Func<SongId, bool, int> Finished;
        /// <summary>시범을 끝까지 봤거나 직접 불러 보기를 눌렀을 때.</summary>
        public System.Action<SingStyle> DemoSeen;

        public TodaySongStage(Transform host) { this.host = host; }

        public bool IsOpen { get { return Step != SingStageStep.Closed; } }
        private float Since { get { return Time.unscaledTime - stepAt; } }

        // ---------- 열고 닫기 ----------

        public void Open(SongId song, bool demo)
        {
            id = song;
            this.song = SingBook.Of(song);
            colors = TodaySongLook.ColorsOf(song);
            path.Release();
            AudioService.BeginCalmFocus(null); // 부르는 동안에는 이 노래만 들린다
            Begin(demo);
        }

        /// <summary>노래 오르골: 놀이 없이 하프로 앞 가락을 들려주고 바로 결과를 보인다.</summary>
        public void OpenOrgel(SongId song)
        {
            id = song;
            this.song = SingBook.Of(song);
            colors = TodaySongLook.ColorsOf(song);
            game = null;
            AudioService.BeginCalmFocus(null);
            double at = AudioSettings.dspTime + 0.15, spb = this.song.SecondsPerBeat;
            for (int i = 0; i < this.song.Notes.Length && i < OrgelNotes; i++)
                AudioService.ScheduleNote(Instrument.Harp, this.song.Notes[i].Midi, at + this.song.Notes[i].At * spb, 0.7f);
            byOrgel = true;
            ShowResult(false);
        }

        private const int OrgelNotes = 8;

        private void Begin(bool demo)
        {
            StopVoice(0.08f);
            pitch = song.Style == SingStyle.Pitch ? new SingPitchGame(song) : null;
            breath = song.Style == SingStyle.Breath ? new SingBreathGame(song) : null;
            game = (SingGame)pitch ?? breath;
            voice = SingVoicePlayer.Create(host, id);
            beat = -SingBook.CountBeats - 1;
            petalCount = trailCount = 0;
            System.Array.Clear(gradeSeen, 0, gradeSeen.Length);
            byOrgel = false;
            SetStep(demo ? SingStageStep.Demo : SingStageStep.Sing);
        }

        private void SetStep(SingStageStep step)
        {
            Step = step;
            stepAt = Time.unscaledTime;
        }

        private void StopVoice(float seconds)
        {
            if (voice != null) voice.End(seconds);
            voice = null;
        }

        public void Close()
        {
            if (!IsOpen) return;
            StopVoice(0.25f);
            AudioService.EndCalmFocus();
            path.Release();
            game = null;
            pitch = null;
            breath = null;
            Step = SingStageStep.Closed;
        }

        /// <summary>화면이 사라질 때. 소리와 만든 그림을 남기지 않는다.</summary>
        public void Dispose() { Close(); }

        // ---------- 매 프레임 ----------

        /// <summary>닫을 때 true(고르기 창이나 지도로 돌아간다).</summary>
        public bool Update()
        {
            switch (Step)
            {
                case SingStageStep.Sing:
                    if (PlayInput.Back) { AudioService.PlaySfx(SoundKeys.UiCancel); return true; }
                    if (PlayInput.Instrument) { Begin(true); return false; }
                    ReadKeys();
                    Tick(false);
                    if (beat >= song.Beats + TailBeats) FinishSong();
                    return false;
                case SingStageStep.Demo:
                    if (PlayInput.Back) { AudioService.PlaySfx(SoundKeys.UiCancel); return true; }
                    // 스페이스(확인)는 받지 않는다: 시범을 보며 따라 누르다가 시범이 넘어간다.
                    if (PlayInput.Interact) { TryIt(); return false; }
                    Tick(true);
                    if (beat >= song.Beats + TailBeats)
                    {
                        StopVoice(0.4f);
                        MarkDemo();
                        SetStep(SingStageStep.DemoEnd);
                    }
                    return false;
                case SingStageStep.DemoEnd:
                    if (PlayInput.Back) return true;
                    if (PlayInput.Interact) TryIt();
                    else if (PlayInput.Instrument) Begin(true);
                    return false;
                case SingStageStep.Result:
                    if (Since < GuardSeconds) return false;
                    return PlayInput.Interact || PlayInput.Confirm || PlayInput.Back;
                default: return false;
            }
        }

        /// <summary>창이 포커스를 잃었다: 뗌이 오지 않으니 눌린 키를 모두 푼다.</summary>
        public void ReleaseKeys() { if (game != null) game.ReleaseAll(); }

        private void TryIt()
        {
            MarkDemo();
            Begin(false);
        }

        private void MarkDemo() { if (DemoSeen != null) DemoSeen(song.Style); }

        private void ReadKeys()
        {
            if (breath != null) { breath.SetHold(PlayInput.CallHeld); return; }
            GameInput.ReadUpDown(out int pressed, out int held);
            if ((pressed & 1) != 0) pitch.Press(1);
            if ((pressed & 2) != 0) pitch.Press(-1);
            if (pitch.Held > 0 && (held & 1) == 0 && !mouseHeld) pitch.Release(1);
            if (pitch.Held < 0 && (held & 2) == 0 && !mouseHeld) pitch.Release(-1);
            if (mouseHeld && !MouseDown()) { mouseHeld = false; pitch.ReleaseAll(); }
        }

        private bool mouseHeld; // 화면의 위·아래 키 그림을 마우스로 누르고 있는지

        private static bool MouseDown()
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            return mouse != null && mouse.leftButton.isPressed;
        }

        private void Tick(bool auto)
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            // 판정과 화면은 귀에 들리는 자리를 쓴다(소리 지연 보정 포함).
            beat = voice.HeardSeconds / song.SecondsPerBeat - SingBook.CountBeats;
            if (pitch != null) pitch.Update(beat, dt, auto);
            else breath.Update(beat, dt, auto);

            int note = song.MidiAt(System.Math.Max(0, beat));
            bool off = game.OffSteps != 0;
            float second = !game.MelodyOn ? 0f : off ? OffVolume : beat < 0 ? 0f : game.Streak * (pitch != null ? PitchHarmony : BreathHarmony);
            voice.Sing(game.MelodyOn && !off, SingBook.ShiftInScale(note, off ? game.OffSteps : HarmonySteps), second);
            StepPetals(dt);
        }

        private const float OffVolume = 0.46f, PitchHarmony = 0.26f, BreathHarmony = 0.5f;
        private const int HarmonySteps = -2; // 3도 아래

        private void FinishSong()
        {
            StopVoice(0.6f);
            ShowResult(game.Great);
        }

        private void ShowResult(bool well)
        {
            great = well;
            int coins = Finished != null ? Finished(id, well) : 0;
            coinText = well ? Hud.Format("sing.result.bonus", "멜 +{0} (잘 부른 덤 +{1})", coins, TodaySongRules.GreatCoins) : Hud.Format("sing.result.coins", "멜 +{0}", coins);
            AudioService.PlaySfx(SoundKeys.CalmGood);
            SetStep(SingStageStep.Result);
        }

        // ---------- 꽃잎 ----------

        private void Pop(float x, float y, int count)
        {
            for (int i = 0; i < count && petalCount < PetalMax; i++)
                petals[petalCount++] = new Petal { X = x, Y = y, Angle = Random.value * 6.28f, Speed = 1f + Random.value * 3f, Spin = Random.value * 6.28f };
        }

        private void StepPetals(float dt)
        {
            for (int i = petalCount - 1; i >= 0; i--)
            {
                petals[i].Age += dt * 1.1f;
                if (petals[i].Age >= 1f) petals[i] = petals[--petalCount];
            }
            var l = TodaySongLayout.For(MenuDraw.LogicalWidth, MenuDraw.LogicalHeight);
            float x, y;
            BallAt(l, out x, out y);
            if (pitch != null)
            {
                if (beat > 0 && beat < song.Beats)
                {
                    if (trailCount == 0 || Mathf.Abs(trail[trailCount - 1].x - x) + Mathf.Abs(trail[trailCount - 1].y - y) > TrailGap)
                    {
                        if (trailCount == TrailMax) { System.Array.Copy(trail, 1, trail, 0, TrailMax - 1); trailCount--; }
                        trail[trailCount++] = new Vector2(x, y);
                    }
                    if (pitch.OnPath && Random.value < (0.2f + pitch.Streak * 0.3f) * dt * 60f) Pop(x, y, 1);
                }
                return;
            }
            if (breath.Holding && breath.PhraseAt(beat) >= 0 && Random.value < (0.15f + breath.Streak * 0.2f) * dt * 60f) Pop(x, y, 1);
            for (int i = 0; i < breath.PhraseGrade.Length; i++)
            {
                if (gradeSeen[i] == breath.PhraseGrade[i]) continue;
                gradeSeen[i] = breath.PhraseGrade[i];
                if (gradeSeen[i] == 3) Pop(BreathX(l, song.Breaths[i].End), BreathY(l), 16);
            }
        }

        private static float BreathY(TodaySongLayout l) { return l.Play.Y + l.Play.H / 2f - 5; }
        private float BreathX(TodaySongLayout l, double at) { return l.Play.X + 20 + (float)at * (l.Play.W - 25) / (float)song.Beats; }

        private void BallAt(TodaySongLayout l, out float x, out float y)
        {
            if (pitch != null)
            {
                x = l.Play.X + (float)(System.Math.Max(0, System.Math.Min(beat, song.Beats)) / song.Beats) * l.Play.W;
                y = SingPathTexture.LaneY(pitch.Y, l.Play);
                return;
            }
            x = BreathX(l, System.Math.Max(-0.5, System.Math.Min(beat, song.Beats)));
            y = BreathY(l);
        }

        // ---------- 그리기 ----------

        public void Draw(SaveData save)
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            var l = TodaySongLayout.For(w, h);
            MenuDraw.Backdrop(UiSkin.MoonSky);
            HudZones.NewLayer();
            PictureCache.DrawCover(MenuDraw.ToScreen(new UiRect(0, 0, w + 1, h + 1)), PictureCache.Get("TamingScene/glade"), Color.white);
            DrawShepherd(l.Shepherd, save);
            if (Step == SingStageStep.Result) { DrawResult(l); return; }

            bool demo = Step != SingStageStep.Sing;
            GladeGui.Frame(l.Score);
            PictureCache.DrawCover(MenuDraw.ToScreen(l.Art), PictureCache.Get(TodaySongLook.ArtOf(id)), ArtTint);
            if (pitch != null) DrawPitch(l);
            else DrawBreath(l);
            DrawCount(l);
            DrawSide(l, demo);
            DrawKeys(l, demo);
            if (Step == SingStageStep.DemoEnd) DrawDemoEnd(l);
        }

        private static void DrawShepherd(UiRect r, SaveData save)
        {
            bool sets = OutfitSetRules.Enabled && NewArtRules.ShepherdEnabled;
            var tex = OutfitIllust.Get(ShepherdArt.Base == ShepherdLookRules.FemaleBase, sets ? (int)OutfitSetRules.Worn(save) : 0);
            var sr = MenuDraw.ToScreen(r);
            UiSkin.FootShadow(new Vector2(sr.center.x, sr.yMax - 3 * MenuDraw.Scale), 90 * MenuDraw.Scale);
            PictureCache.DrawFit(sr, tex, Color.white);
        }

        private void DrawSide(TodaySongLayout l, bool demo)
        {
            GladeGui.Paper(l.Name, false);
            GladeGui.Big(new UiRect(l.Name.X + 12, l.Name.Y, l.Name.W - 24, l.Name.H), Hud.Text(SongRules.NameKey(id), id.ToString()), 18, UiSkin.Accent, TextAnchor.MiddleCenter);
            if (Step == SingStageStep.DemoEnd) return; // 가운데 창에 할 일이 있다: 같은 단추를 두 곳에 두지 않는다
            if (VillageGui.Button(MenuDraw.ToScreen(l.Quit), Hud.Text("sing.quit", "그만두기"))) PlayInput.Click(ClickAction.Back);
            if (!demo)
            {
                if (VillageGui.Button(MenuDraw.ToScreen(l.How), Hud.Text("sing.how", "방법 보기"))) PlayInput.Click(ClickAction.Instrument);
                return;
            }
            GladeGui.Go(l.Try, Hud.Text("sing.try", "직접 불러 보기"), false);
            if (CabinRoomView.Pressed(l.Try)) PlayInput.Click(ClickAction.Interact);
            GladeGui.WrappedNote(l.Try.X, l.Try.Bottom + 6, l.Try.W, Hud.Text("sing.demo", "시범이에요. 보고 있으면 돼요"), 0);
        }

        // ---------- 음높이 따라가기 ----------

        private void DrawPitch(TodaySongLayout l)
        {
            if (path.Band == null) path.Build(pitch, l.Play, colors);
            if (Event.current.type != EventType.Repaint) return;
            var area = MenuDraw.ToScreen(l.Play);
            float s = MenuDraw.Scale;
            for (int i = 0; i < SingPitchGame.LaneCount; i++)
                UiSkin.Fill(new Rect(area.x, area.y + (SingPathTexture.LaneY(i, l.Play) - l.Play.Y) * s, area.width, 1.5f * s), LaneLine);
            GUI.DrawTexture(area, path.Band);
            var old = GUI.color;
            GUI.color = colors.Light;
            foreach (var f in pitch.Filled)
            {
                float a = Mathf.Clamp01((float)(f.From / song.Beats)), b = Mathf.Clamp01((float)(f.To / song.Beats));
                if (b > a) GUI.DrawTextureWithTexCoords(new Rect(area.x + a * area.width, area.y, (b - a) * area.width, area.height), path.Fill, new Rect(a, 0, b - a, 1));
            }
            GUI.color = old;
            var dot = colors.Deep;
            dot.a = 0.5f;
            for (int i = 0; i < pitch.Lanes.Length; i++)
                Disk(l.Play.X + (float)((i + 0.5) * SingPitchGame.SegmentBeats / song.Beats) * l.Play.W, SingPathTexture.LaneY(pitch.Lanes[i], l.Play), 3.5f, dot);
            for (int i = 0; i < trailCount; i++) Disk(trail[i].x, trail[i].y, 3f, new Color(1f, 1f, 1f, 0.8f * (i + 1) / trailCount));
            float x, y;
            BallAt(l, out x, out y);
            DrawPetals(); // 꽃잎은 목소리 공 뒤에서 흩어진다
            Disk(x, y, 22 + 7 * pitch.Streak, new Color(1f, 1f, 1f, 0.35f + 0.4f * pitch.Streak));
            Ball(x, y, 15.5f, colors.Voice, Color.white, true);
        }

        // ---------- 숨 이어 부르기 ----------

        private const float PillH = 85f;

        private void DrawBreath(TodaySongLayout l)
        {
            if (Event.current.type == EventType.MouseDown && Step == SingStageStep.Sing && MenuDraw.ToScreen(l.Score).Contains(Event.current.mousePosition))
            {
                PlayInput.Click(ClickAction.Call); // 악보를 눌러도 부른다
                Event.current.Use();
            }
            if (Event.current.type != EventType.Repaint) return;
            float s = MenuDraw.Scale, cy = BreathY(l), top = cy - PillH / 2;
            var paint = Color.Lerp(colors.Light, colors.Deep, 0.4f);
            for (int i = 0; i < song.Breaths.Length; i++)
            {
                var b = song.Breaths[i];
                float x0 = BreathX(l, b.At), x1 = BreathX(l, b.End);
                var pill = Area(x0, top, x1 - x0, PillH);
                float r = pill.height / 2;
                UiSkin.Round(pill, r, PillPaper);
                foreach (var f in breath.Filled)
                {
                    double a = System.Math.Max(f.From, b.At), e = System.Math.Min(f.To, b.End);
                    if (e <= a) continue;
                    // 색칠한 만큼만 잘라 보인다: 둥근 끝 모양이 그대로 남는다.
                    var clip = Area(BreathX(l, a), top, BreathX(l, e) - BreathX(l, a), PillH);
                    GUI.BeginClip(clip);
                    UiSkin.Round(new Rect(pill.x - clip.x, 0, pill.width, pill.height), r, paint);
                    GUI.EndClip();
                }
                UiSkin.RoundLine(pill, r, 3 * s, colors.Deep);
                foreach (var n in song.Notes)
                {
                    if (n.At < b.At - 0.01 || n.At >= b.End - 0.1) continue;
                    // 음표는 칸 안쪽에 고르게: 박 자리 그대로 두면 끝 음이 둥근 끝 밖으로 나간다.
                    float nx = x0 + 15 + (float)((n.At - b.At) / b.Length) * (x1 - x0 - 22), ny = cy + 22 - (n.Midi - 62) * 1.8f;
                    var c = beat > n.At ? Color.white : NoteWait;
                    var head = Area(nx - 5, ny - 4, 10, 8);
                    ResultFx.Disk(head, c);
                    UiSkin.Fill(new Rect(head.xMax - 2 * s, head.y - 10 * s, 2 * s, 14 * s), c);
                }
                Edged(new UiRect((int)x0, (int)top - 26, (int)(x1 - x0), 20), Hud.Text("sing.key.hold", "꾹 누르기"), 15, Ink);
                if (i + 1 < song.Breaths.Length)
                {
                    float gx = BreathX(l, (b.End + song.Breaths[i + 1].At) / 2);
                    var tip = Area(gx - 5, top + PillH - 11, 10, 7);
                    for (int k = 0; k < 5; k++) UiSkin.Fill(new Rect(tip.x + k * s, tip.y + k * 1.4f * s, (10 - 2 * k) * s, 1.5f * s), ReleaseInk);
                    Edged(new UiRect((int)gx - 34, (int)(top + PillH) + 2, 68, 20), Hud.Text("sing.key.release", "떼기"), 14, ReleaseInk);
                }
                string msg = GradeText(breath.PhraseGrade[i]);
                if (msg != null) Edged(new UiRect((int)x0 - 6, (int)(top + PillH) + 26, (int)(x1 - x0) + 12, 24), msg, 17, breath.PhraseGrade[i] == 3 ? UiSkin.Accent : Ink);
            }
            float x, y;
            BallAt(l, out x, out y);
            DrawPetals();
            UiSkin.Fill(Area(x - 2, y - 52, 4, 104), Color.white);
            bool hold = breath.Holding;
            Ball(x, y, hold ? 17 + 4 * breath.Streak : 12, hold ? colors.Voice : Color.white, hold ? Color.white : colors.Voice, hold);
        }

        private static string GradeText(int grade)
        {
            switch (grade)
            {
                case 3: return Hud.Text("sing.phrase.great", "고운 숨!");
                case 2: return Hud.Text("sing.phrase.good", "좋아요");
                case 1: return Hud.Text("sing.phrase.short", "다음엔 길게");
                default: return null;
            }
        }

        // ---------- 같이 쓰는 조각 ----------

        private static Rect Area(float x, float y, float w, float h)
        {
            var o = MenuDraw.ToScreen(new UiRect(0, 0, 1, 1));
            float s = MenuDraw.Scale;
            return new Rect(o.x + x * s, o.y + y * s, w * s, h * s);
        }

        private static void Disk(float x, float y, float r, Color c) { ResultFx.Disk(Area(x - r, y - r, 2 * r, 2 * r), c); }

        private static void Ball(float x, float y, float r, Color fill, Color rim, bool note)
        {
            Disk(x, y, r + 3, rim);
            Disk(x, y, r, fill);
            if (!note) return;
            // 음표: 머리, 기둥, 깃발. 도트 아이콘을 키우면 둥근 공 위에서 혼자 거칠어 보인다.
            Disk(x - 2.5f, y + 5, 3.8f, Color.white);
            UiSkin.Fill(Area(x - 0.2f, y - 8, 1.7f, 13), Color.white);
            var flag = Area(x - 1f, y - 8f, 9, 4);
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(42, new Vector2(flag.x + flag.width * 0.2f, flag.y));
            GUI.DrawTexture(flag, LeafTexture.Get());
            GUI.matrix = matrix;
        }

        private static void Edged(UiRect r, string text, int size, Color c)
        {
            var sr = MenuDraw.ToScreen(r);
            var st = GladeGui.Round(text, size, TextAnchor.MiddleCenter);
            while (size > 10 && Hud.TextWidth(text, st) > sr.width) st = GladeGui.Round(text, --size, TextAnchor.MiddleCenter);
            UiSkin.OutlinedLabel(sr, text, st, c, MenuDraw.Scale * 0.6f);
        }

        private void DrawPetals()
        {
            if (petalCount == 0 || Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            var matrix = GUI.matrix;
            var leaf = LeafTexture.Get();
            for (int i = 0; i < petalCount; i++)
            {
                var p = petals[i];
                float d = p.Speed * p.Age * 22f;
                var r = Area(p.X + Mathf.Cos(p.Angle) * d - 6, p.Y + Mathf.Sin(p.Angle) * d + p.Age * p.Age * 20 - 2.5f, 12, 5);
                GUIUtility.RotateAroundPivot((p.Spin + p.Age * 4) * Mathf.Rad2Deg, r.center);
                GUI.color = new Color(colors.Petal.r, colors.Petal.g, colors.Petal.b, 1f - p.Age);
                GUI.DrawTexture(r, leaf);
                GUI.matrix = matrix;
            }
            GUI.color = old;
        }

        private static readonly string[] Counts = { "1", "2", "3", "4" };

        private void DrawCount(TodaySongLayout l)
        {
            if (beat >= 0 || beat < -SingBook.CountBeats || Step == SingStageStep.DemoEnd) return;
            // 박 소리가 나는 순간에 숫자가 바뀐다.
            int n = Mathf.Clamp(Mathf.CeilToInt((float)-beat), 1, SingBook.CountBeats);
            var r = MenuDraw.ToScreen(new UiRect(l.Play.X + l.Play.W / 2 - 60, l.Play.Y + l.Play.H / 2 - 55, 120, 110));
            UiSkin.OutlinedLabel(r, Counts[n - 1], GladeGui.Round(Counts[n - 1], 74, TextAnchor.MiddleCenter), CountInk, MenuDraw.Scale);
        }

        // ---------- 아래 키 칸 ----------

        private void DrawKeys(TodaySongLayout l, bool demo)
        {
            GladeGui.Paper(l.Keys, false);
            HudZones.Mark(MenuDraw.ToScreen(l.Keys));
            int x = l.Keys.X + 22, y = l.Keys.Y + 17;
            if (pitch != null)
            {
                x = BigKey(x, y, 34, GameInput.MoveUpLabel, pitch.Held > 0, 1, demo);
                x = KeyWord(x, l.Keys, Hud.Text("sing.key.up", "위로"));
                x = BigKey(x, y, 34, GameInput.MoveDownLabel, pitch.Held < 0, -1, demo);
                x = KeyWord(x, l.Keys, Hud.Text("sing.key.down", "아래로"));
            }
            else x = BigKey(x, y, 130, PlayInput.KeyName("Cheer"), breath.Holding, 0, demo) + 10;
            if (Step == SingStageStep.DemoEnd) return;
            GladeGui.Big(new UiRect(x, l.Keys.Y + 8, l.Keys.Right - 20 - x, l.Keys.H - 16), SayText(), 20, UiSkin.Accent, TextAnchor.MiddleCenter);
        }

        private static int KeyWord(int x, UiRect row, string text)
        {
            int w = Mathf.CeilToInt(Hud.TextWidth(text, MenuDraw.Style(1, TextAnchor.MiddleLeft)) / MenuDraw.Scale) + 4;
            MenuDraw.Text(new UiRect(x, row.Y + 17, w, 32), text, UiSkin.Text);
            return x + w + 14;
        }

        /// <summary>큰 키 그림. 누르고 있으면 내려앉는다. 마우스로도 누를 수 있다(way: 1 위, -1 아래, 0 숨).</summary>
        private int BigKey(int x, int y, int w, string label, bool down, int way, bool demo)
        {
            // 키 이름이 길면(화살표·다른 키로 바꿈) 칸을 늘린다.
            w = Mathf.Max(w, Mathf.CeilToInt(Hud.TextWidth(label, MenuDraw.Style(1, TextAnchor.MiddleCenter)) / MenuDraw.Scale) + 16);
            var r = new UiRect(x, y + (down ? 2 : 0), w, 32);
            var sr = MenuDraw.ToScreen(r);
            UiSkin.KeyFaceRect(sr, MenuDraw.Scale, down);
            if (down) UiSkin.Fill(new Rect(sr.x + 2 * MenuDraw.Scale, sr.yMax - 6 * MenuDraw.Scale, sr.width - 4 * MenuDraw.Scale, 3 * MenuDraw.Scale), colors.Deep);
            GladeGui.Fit(new UiRect(r.X + 4, r.Y, r.W - 8, r.H - 3), label, UiSkin.Text);
            if (!demo && Event.current.type == EventType.MouseDown && sr.Contains(Event.current.mousePosition))
            {
                if (way == 0) PlayInput.Click(ClickAction.Call);
                else { mouseHeld = true; pitch.Press(way); }
                Event.current.Use();
            }
            return x + w + 8;
        }

        private string SayText()
        {
            if (pitch != null)
            {
                if (beat < 0) return Hud.Text("sing.pitch.how", "길을 따라 위아래로 옮겨요");
                if (pitch.OnPath || beat >= song.Beats) return pitch.Streak > 0.95f ? Hud.Text("sing.pitch.great", "화음까지 어울려요!") : Hud.Text("sing.pitch.good", "잘 어울려요");
                return pitch.PathAbove(beat) ? Hud.Text("sing.pitch.up", "조금 더 위로") : Hud.Text("sing.pitch.down", "조금 더 아래로");
            }
            if (beat >= song.Beats) return "";
            switch (breath.CueAt(beat))
            {
                case BreathCue.PressNow: return Hud.Text("sing.cue.press", "지금 눌러요!");
                case BreathCue.KeepGoing: return Hud.Text("sing.cue.keep", "그대로 이어요");
                case BreathCue.ReleaseSoon: return Hud.Text("sing.cue.soon", "이제 떼요");
                case BreathCue.ReleaseNow: return Hud.Text("sing.cue.release", "떼고 숨 쉬어요");
                case BreathCue.Breathe: return Hud.Text("sing.cue.breathe", "숨 쉬어요");
                default: return Hud.Text("sing.cue.ready", "빛이 칸에 닿으면 눌러요");
            }
        }

        // ---------- 시범 끝, 결과 ----------

        private void DrawDemoEnd(TodaySongLayout l)
        {
            HudZones.NewLayer();
            GladeGui.Frame(l.End);
            GladeGui.Big(l.EndTitle, Hud.Text("sing.demo.end", "이렇게 부르면 돼요"), 21, UiSkin.Accent, TextAnchor.MiddleCenter);
            GladeGui.Fit(new UiRect(l.EndTitle.X, l.EndTitle.Bottom + 6, l.EndTitle.W, 18), pitch != null ? Hud.Text("sing.pitch.how", "길을 따라 위아래로 옮겨요") : Hud.Text("sing.breath.how", "칸이 있으면 누르고, 끊기면 떼요"), UiSkin.Text);
            if (VillageGui.Button(MenuDraw.ToScreen(l.EndAgain), Hud.Text("sing.demo.again", "시범 다시 보기"))) PlayInput.Click(ClickAction.Instrument);
            GladeGui.Go(l.EndTry, Hud.Text("sing.try", "직접 불러 보기"), false);
            if (CabinRoomView.Pressed(l.EndTry)) PlayInput.Click(ClickAction.Interact);
            KeyRow(PlayInput.KeyName("Interact"), Hud.Text("sing.try", "직접 불러 보기"), PlayInput.KeyName("Instrument"), Hud.Text("sing.demo.again", "시범 다시 보기"), l.End.Bottom + 14, l.End.X + l.End.W / 2);
        }

        private void DrawResult(TodaySongLayout l)
        {
            MenuDraw.Backdrop(Dim);
            GladeGui.Frame(l.Result);
            string title = byOrgel ? Hud.Text("sing.result.orgel", "오르골이 노래를 틀었어요") : great ? Hud.Text("sing.result.great", "고운 노래였어요!") : Hud.Text("sing.result.done", "노래가 퍼졌어요");
            GladeGui.Big(l.ResultTitle, title, 26, UiSkin.Accent, TextAnchor.MiddleCenter);
            GladeGui.Paper(l.ResultCard, false);
            var pic = GladeGui.Mount(new UiRect(l.ResultCard.X + 12, l.ResultCard.Y + 12, 104, 70), 1);
            PictureCache.DrawCover(MenuDraw.ToScreen(pic), PictureCache.Get(TodaySongLook.ArtOf(id)), Color.white);
            int tx = l.ResultCard.X + 128, tw = l.ResultCard.Right - 14 - tx;
            GladeGui.Big(new UiRect(tx, l.ResultCard.Y + 10, tw, 24), Hud.Text(SongRules.NameKey(id), id.ToString()), 18, UiSkin.Accent);
            MenuDraw.Wrapped(new UiRect(tx, l.ResultCard.Y + 37, tw, 50), Hud.Text(SongRules.EffectKey(id), ""), UiSkin.Text);
            GladeGui.Fit(l.ResultDay, Hud.Text("sing.result.all_day", "오늘 내내 이어져요"), UiSkin.Text);
            GladeGui.Big(l.ResultCoins, coinText, 17, UiSkin.Accent, TextAnchor.MiddleCenter);
            if (!byOrgel && !great) GladeGui.Fit(l.ResultSame, Hud.Text("sing.result.same", "못 불러도 효과는 똑같아요"), UiSkin.Dim);
            GladeGui.Go(l.ResultBack, Hud.Text("sing.result.back", "지도로 돌아가기"), false);
            if (CabinRoomView.Pressed(l.ResultBack)) PlayInput.Click(ClickAction.Interact);
            KeyRow(PlayInput.KeyName("Interact"), Hud.Text("sing.result.back", "지도로 돌아가기"), null, null, l.Result.Bottom + 18, l.Result.X + l.Result.W / 2);
        }

        private static void KeyRow(string key, string text, string key2, string text2, int y, int cx)
        {
            int total = GladeGui.KeyWidth(key, text) + (key2 != null ? GladeGui.KeyWidth(key2, text2) : 0);
            int x = GladeGui.Key(cx - total / 2, y, key, text);
            if (key2 != null) GladeGui.Key(x, y, key2, text2);
        }
    }
}
