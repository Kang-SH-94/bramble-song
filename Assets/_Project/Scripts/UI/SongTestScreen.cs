// 역할: 노래 테스트(시험용). 타이틀 메뉴에서 열고, 라비 그림 카드에서 이름·사는 곳·기분으로 찾아 그 달래기 곡을 실제 달래기 창 그대로 연주해 본다.
//       저장·도감·멜·튜토리얼은 건드리지 않는다. 끝나면 등급만 보여 주고 다시 고르는 화면으로 돌아온다.
// 붙이는 곳: 없음 (TitleScreen이 띄운다). 에디터와 개발 빌드에서만 들어간다 — 출시 빌드에는 파일 내용 전체가 빠진다.
#if UNITY_EDITOR || DEBUG // DEVELOPMENT_BUILD는 Unity 6.7에서 폐기(UAC0009). DEBUG는 에디터·개발 빌드에서만 켜진다
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using BrambleSong.Village;
using UnityEngine;

namespace BrambleSong.UI
{
    public sealed class SongTestScreen : FinderScreen, ICalmView
    {
        private static readonly Mood[] AllMoods = { Mood.Anxious, Mood.Curious, Mood.Angry };

        private const int ZoneHeart = ZoneCustom, ZoneMood = ZoneCustom + 1, ZoneGrade = ZoneCustom + 2, ZonePlay = ZoneCustom + 3;
        private const int TabFavorite = 1, TabRecent = 2;
        private const int OrderDex = 0, OrderName = 1, OrderEasy = 2, Orders = 3;
        private const string FavoriteKey = "test.song.favorites", RecentKey = "test.song.recents";

        // 라비 하나에 카드 한 장. 기분은 오른쪽 칸에서 고른다(곡이 있는 기분만).
        private readonly List<MonsterSpec> specs = new List<MonsterSpec>();
        private readonly List<Mood[]> moods = new List<Mood[]>();
        private int[] moodIndex = new int[0];
        private readonly List<int> shown = new List<int>(); // specs 번호
        private readonly List<string> favorites = new List<string>(), recents = new List<string>();
        private string[] names = new string[0], homes = new string[0];
        private string[][] words = new string[0][];
        private readonly string[] moodLabels = new string[3], gradeLabels = new string[3];
        private string moodTitle, sideInfo, playHelp, lastResult;
        private string keyConfirm, gradeText;
        // 악기 단계(1 나무 4키, 2 전자 6키, 3 신시사이저 8키). 왜: 2·3단계 음색·키를 공방 없이 바로 들어 보게(사용자 "테스트 가능하게").
        private int grade = 1;
        private System.Func<Instrument, int> previousGrade;
        private System.Func<Instrument, int> gradeLookup;

        // 연주 중 상태 (ICalmView: CalmHud가 그대로 그린다)
        public CalmSession Session { get; private set; }
        public MonsterSpec CalmSpec { get; private set; }
        public Instrument CalmInstrument { get; private set; }
        /// <summary>고른 악기 단계의 키 수(4·6·8).</summary>
        public int CalmKeyCount { get { return BuildingRules.KeyCountFor(grade); } }
        public double CalmNow { get { return CalmSound.JudgeNow; } }
        public float Elapsed { get { return Time.unscaledTime; } }
        public int LastLane { get; private set; } = -1;
        public float LastLaneAt { get; private set; } = -10;
        public Judgement LastJudgement { get; private set; }
        public double LastOffset { get; private set; }
        public float LastJudgeAt { get; private set; } = -10;
        private int scheduledLoops;
        // 실제 달래기(서식지)와 같은 소리 코드: 키 = 가락 토막, 라비 부름 가락, 판정 종, 끝 화음.
        private readonly CalmVoice voice = new CalmVoice();
        // 누른 때·노트 때를 파일로 남긴다(Logs/CalmPlay). 사용자가 들리는 대로 쳐 본 기록으로 박을 맞추려고.
        private readonly CalmTimingRecorder timing = new CalmTimingRecorder();
        private readonly SeededRandom random = new SeededRandom(1234);

        // 끝난 판의 결과 창. 왜: 연주 중에는 편안함·경계 막대를 볼 틈이 없어, 끝나고 목록으로 바로 돌아가면
        // 성공인지 실패인지 알기 힘들었다(사용자 소감). 확인 키를 누를 때까지 화면 가운데에 크게 남긴다.
        private bool resultOpen, resultSuccess;
        private float resultOpenedAt;
        private string resultHeadline, resultSub, resultRank, resultCounts, resultTiming, resultContinue;
        private CalmRank resultRankValue;
        private Mood playMood;
        private readonly GUIContent measure = new GUIContent();
        // 결과 창이 뜬 뒤 이 시간(초) 동안은 키를 받지 않는다. 마지막 연타가 창을 바로 닫지 않게.
        private const float ResultInputDelay = 0.6f;

        protected override bool Resting { get { return Session != null || resultOpen; } }
        protected override int Count { get { return shown.Count; } }
        protected override int Columns { get { return 5; } }
        protected override int CardHeight { get { return 100; } }
        protected override int OrderCount { get { return Orders; } }

        public override void OnOpen()
        {
            specs.Clear();
            moods.Clear();
            foreach (var spec in MonsterCatalog.All.Values)
            {
                var list = new List<Mood>();
                foreach (var m in AllMoods) if (CalmSongBook.Has(spec.Id, m)) list.Add(m);
                if (list.Count == 0) continue;
                specs.Add(spec);
                moods.Add(list.ToArray());
            }
            moodIndex = new int[specs.Count];
            for (int i = 0; i < specs.Count; i++)
            {
                // 처음에는 그 괴물이 실제 게임에서 시작하는 기분을 고른다.
                int start = System.Array.IndexOf(moods[i], specs[i].StartMood);
                moodIndex[i] = start < 0 ? 0 : start;
            }
            TestMarks.Load(FavoriteKey, favorites);
            TestMarks.Load(RecentKey, recents);
            // 일시정지(타이틀이 깔려 있음) 중에도 달래기 곡과 리듬 키가 돌게 한다. 닫을 때 되돌린다.
            AudioService.SetCalmPlaysWhilePaused(true);
            SetRhythmKeys(true);
            // 시험 화면은 고른 단계 하나로 키 수와 소리(버전)를 함께 바꾼다. 닫을 때 저장 기준(GameRoot)으로 되돌린다.
            previousGrade = AudioService.InstrumentVersion;
            if (gradeLookup == null) gradeLookup = GradeOf;
            AudioService.InstrumentVersion = gradeLookup;
            base.OnOpen();
        }

        public override void OnClose()
        {
            timing.End("stopped"); // 연주 중에 화면을 닫아도 그때까지 기록은 남긴다(끝난 판이면 아무것도 안 한다)
            StopPlaying();
            AudioService.EndCalmFocus(); // 혹시 남은 달래기 상태도 풀어 타이틀 배경음악을 되돌린다
            AudioService.SetCalmPlaysWhilePaused(false);
            SetRhythmKeys(false);
            AudioService.InstrumentVersion = previousGrade;
            CalmHud.CloseScene(this);
            PictureCache.ReleaseAll();
            base.OnClose();
        }

        private int GradeOf(Instrument instrument) { return grade; }

        private static void SetRhythmKeys(bool on)
        {
            // 일시정지 중에는 놀이 조작(Gameplay)이 통째로 꺼져 있다. 리듬 키만 따로 켠다.
            var keys = GameInput.Rhythm;
            if (keys == null) return;
            for (int i = 0; i < keys.Length; i++)
            {
                if (keys[i] == null) continue;
                if (on) keys[i].Enable();
                else if (PauseService.IsPaused) keys[i].Disable();
            }
        }

        public override void Refresh()
        {
            Title = Loc.Get("dev.songtest.title");
            Hint = Loc.Get("find.sing.hint");
            PickLabel = Loc.Get("find.sing.play");
            moodTitle = Loc.Get("find.sing.mood");
            playHelp = Loc.Get("dev.songtest.play_help");
            keyConfirm = GameInput.KeyLabel(GameInput.Confirm);
            TabLabels = new[] { Loc.Get("find.tab.all"), Loc.Get("find.tab.favorite"), Loc.Get("find.tab.recent_song") };
            for (int i = 0; i < gradeLabels.Length; i++) gradeLabels[i] = BuildingRules.KeyCountFor(i + 1) + Loc.Get("band.keys");
            names = new string[specs.Count];
            homes = new string[specs.Count];
            words = new string[specs.Count][];
            for (int i = 0; i < specs.Count; i++)
            {
                names[i] = HintText.MonsterName(specs[i].Id);
                homes[i] = LabiPickerScreen.HomeText(specs[i]);
                var w = new List<string> { names[i], homes[i] };
                foreach (var m in moods[i]) w.Add(HintText.MoodName(m));
                words[i] = w.ToArray();
            }
            GradeText();
            base.Refresh();
        }

        private void GradeText()
        {
            gradeText = Loc.Format("dev.songtest.grade", Loc.Get("instrument.grade." + grade), CalmKeyCount);
        }

        protected override void Refilter()
        {
            shown.Clear();
            if (TabIndex == TabRecent)
            {
                // 최근 묶음은 마지막에 친 순서 그대로
                foreach (var id in recents)
                    for (int i = 0; i < specs.Count; i++) if (specs[i].Id == id && SongFinderRules.MatchesAny(words[i], Query)) shown.Add(i);
            }
            else
            {
                for (int i = 0; i < specs.Count; i++)
                {
                    if (TabIndex == TabFavorite && !favorites.Contains(specs[i].Id)) continue;
                    if (SongFinderRules.MatchesAny(words[i], Query)) shown.Add(i);
                }
                if (OrderIndex == OrderName) shown.Sort((a, b) => string.CompareOrdinal(names[a], names[b]));
                else if (OrderIndex == OrderEasy) shown.Sort((a, b) => specs[a].Grade != specs[b].Grade ? specs[a].Grade.CompareTo(specs[b].Grade) : a.CompareTo(b));
            }
            OrderLabel = Loc.Get(OrderIndex == OrderName ? "find.order.name" : OrderIndex == OrderEasy ? "find.order.easy" : "find.order.dex");
            EmptyText = Loc.Get(Query.Length > 0 ? "find.none" : "find.none_group");
        }

        private bool HasLabi { get { return Picked >= 0 && Picked < shown.Count; } }

        protected override void OnPickedChanged()
        {
            if (!HasLabi) return;
            int at = shown[Picked];
            for (int i = 0; i < moods[at].Length; i++) moodLabels[i] = HintText.MoodName(moods[at][i]);
            var chart = CalmSongBook.Get(specs[at].Id, moods[at][moodIndex[at]]);
            sideInfo = "★" + specs[at].Grade + " · " + Mathf.RoundToInt((float)chart.Bpm) + " BPM";
        }

        protected override void Confirm()
        {
            if (!HasLabi) { UiAudio.Play(UiSfx.Denied); return; }
            int at = shown[Picked];
            UiAudio.Play(UiSfx.Confirm);
            TestMarks.AddRecent(recents, specs[at].Id);
            TestMarks.Save(RecentKey, recents);
            SetTyping(false); // 연주하는 동안 리듬 키가 입력기에서 글자로 조합되지 않게
            StartPlaying(specs[at], moods[at][moodIndex[at]]);
        }

        protected override void OnZone(int kind, int index)
        {
            switch (kind)
            {
                case ZoneHeart:
                    string id = specs[index].Id;
                    if (!favorites.Remove(id)) favorites.Add(id);
                    TestMarks.Save(FavoriteKey, favorites);
                    UiAudio.Play(UiSfx.Change);
                    if (TabIndex == TabFavorite) Reload();
                    break;
                case ZoneMood:
                    moodIndex[shown[Picked]] = index;
                    UiAudio.Play(UiSfx.Change);
                    OnPickedChanged();
                    break;
                case ZoneGrade:
                    grade = index + 1;
                    GradeText();
                    UiAudio.Play(UiSfx.Change);
                    break;
                case ZonePlay: Confirm(); break;
            }
        }

        // ---------- 연주 ----------

        private void StartPlaying(MonsterSpec spec, Mood mood)
        {
            CalmSpec = spec;
            playMood = mood;
            CalmInstrument = spec.LikedInstrument;
            lastResult = null;
            // 시험용이라 동료·건물 보너스 없이, 첫 이틀 할인도 없는 날(5일째)로 연다.
            // 방식은 실제 달래기와 같게 고른다. 왜: 예전엔 늘 줄 방식으로 열려 라비 등급별 난이도가 연습에서 안 나왔다(시험 소감).
            var style = GestureRules.Enabled ? CalmStyle.GestureAnswer : CalmStyle.Lanes;
            var boosts = new CalmBoosts { KeyCount = CalmKeyCount };
            Session = new CalmSession(spec, CalmNow + 0.1, 5, 0, new AlertModifiers(), random, mood, style, boosts);
            scheduledLoops = 0;
            LastJudgeAt = -10;
            LastLaneAt = -10;
            timing.Begin(Session, spec, CalmInstrument, grade, true);
            // 연주하는 동안 타이틀 배경음악을 끄고 라비 곡만 들리게 한다(작업 규칙 2번).
            // 왜: 빼먹어서 배경음악과 라비 곡이 겹쳐 테마곡이 들리는지도 알 수 없었다(사용자 테스트).
            AudioService.BeginCalmFocus(null);
            voice.Prepare(Session, spec.Id); // BeginCalmFocus 뒤에: 반주 바닥 음량을 여기서 정한다
            ScheduleMusic();
        }

        /// <param name="cutPhrases">그만두기·화면 닫기는 남은 가락 예약도 끊는다. 끝(성공·실패)은 끝 화음이 울리게 두고 반주만 줄인다.</param>
        private void StopPlaying(bool cutPhrases = true)
        {
            if (Session == null) return;
            CalmSound.Current.StopMusic();
            if (cutPhrases) AudioService.StopPhrases();
            AudioService.SetCalmHarmony(false);
            AudioService.EndCalmFocus(); // 끝나면 타이틀 배경음악을 다시 튼다
            Session = null;
        }

        private void ScheduleMusic()
        {
            scheduledLoops = voice.ScheduleLoops(Session, CalmSpec.Id, scheduledLoops);
        }

        public override void Tick()
        {
            if (resultOpen)
            {
                // 결과 창: 확인·취소 키나 마우스 클릭으로 닫고 고르는 목록으로 돌아간다.
                if (Elapsed - resultOpenedAt < ResultInputDelay) return;
                var mouse = UnityEngine.InputSystem.Mouse.current;
                if (GameInput.Confirm.WasPressedThisFrame() || GameInput.Cancel.WasPressedThisFrame()
                    || (mouse != null && mouse.leftButton.wasPressedThisFrame))
                {
                    resultOpen = false;
                    SetTyping(true);
                    UiAudio.Play(UiSfx.Back);
                }
                return;
            }
            if (Session == null)
            {
                base.Tick();
                return;
            }
            if (GameInput.Cancel.WasPressedThisFrame())
            {
                UiAudio.Play(UiSfx.Back);
                lastResult = Loc.Get("dev.songtest.stopped");
                timing.End("stopped");
                StopPlaying();
                SetTyping(true);
                return;
            }
            double now = CalmNow;
            var tick = Session.Tick(now);
            ScheduleMusic();
            voice.VoiceCues(Session, CalmInstrument, CalmSpec.LikedInstrument, CalmSpec.Id, now);
            bool gesture = Session.Style == CalmStyle.GestureAnswer;
            if (tick.PhraseEnded && tick.PhraseClean) AudioService.PlaySfx(SoundKeys.CalmHarmony, 0.45f);
            if (tick.Misses > 0)
            {
                timing.Missed(tick.Misses, now);
                Judge(Judgement.Miss, 0);
                voice.JudgeSound(Session, Judgement.Miss, now, gesture);
            }
            if (tick.Failed || Session.IsFailed) { Finish(false); return; }
            // 대답 마디를 다 맞힌 덤으로 편안함이 다 차면 키를 누르지 않아도 여기서 끝난다.
            if (tick.Completed) { Finish(true); return; }
            if (tick.HoldDone) Judge(Judgement.HoldDone, 0);

            // 길게 누르는 몸짓: 키를 떼면 끝까지 이었는지 본다(서식지 달래기와 같은 순서).
            // 한 프레임에 뗀 키를 모두 본다(동시 입력 버그: 다른 키와 같이 떼면 홀드 키 뗌이 사라졌다).
            int releasedMask = Session.Holding != null ? PlayInput.RhythmReleasedMask(Session.KeyCount) : 0;
            for (int released = RhythmKeyMask.Next(releasedMask, 0); released >= 0; released = RhythmKeyMask.Next(releasedMask, released + 1))
            {
                if (Session.Holding == null) break;
                {
                    var ro = Session.Release(released, now);
                    timing.Release(Session, released, now, ro.Judgement);
                    if (ro.Judgement == Judgement.HoldBroken) voice.BreakHold(CalmInstrument);
                    if (ro.Judgement != Judgement.Ignored) Judge(ro.Judgement, 0);
                    if (ro.Failed) { Finish(false); return; }
                }
            }

            // 한 프레임에 누른 키를 모두 판정한다(서식지 달래기와 같은 방식, 동시 입력 버그).
            int pressedMask = PlayInput.RhythmPressedMask(gesture ? Session.KeyCount : 4);
            for (int k = RhythmKeyMask.Next(pressedMask, 0); k >= 0; k = RhythmKeyMask.Next(pressedMask, k + 1))
            {
                PressKey(k, now, gesture);
                if (Session == null || Session.IsFailed || Session.IsCompleted) return; // 끝났으면 남은 키는 버린다
            }
        }

        /// <summary>노래 테스트 키 하나를 판정하고 소리를 낸다. 이번 프레임에 눌린 키마다 부른다.</summary>
        private void PressKey(int k, double now, bool gesture)
        {
            LastLane = k;
            LastLaneAt = Elapsed;
            if (!gesture) CalmSound.Current.PlayNote(CalmInstrument, CalmSpec.Id, Session.CurrentMood, k, MoodMelodies.Octave(Session.CurrentMood));
            bool wasHarmony = Session.IsHarmony;
            double holdStartedBefore = Session.LastHoldStartAt;
            var o = Session.Play(k, now);
            timing.Press(Session, k, now, o.Judgement);
            // 몸짓 방식은 키 하나 = 가락 한 토막. 길게 누르는 몸짓을 시작했으면 끝음을 홀드 끝까지 이어 분다.
            if (gesture && voice.HasChords)
            {
                bool holdStarted = Session.LastHoldStartAt != holdStartedBefore && Session.Holding != null;
                voice.PlayPhrase(Session, CalmInstrument, (PhraseKind)k, now, 1f, true, holdStarted ? Session.Holding.HoldEndAt : 0, CalmVoice.SnapsToBeat(o.Judgement));
            }
            if (o.Judgement != Judgement.Ignored) Judge(o.Judgement, o.Offset);
            if (o.Motif) AudioService.PlaySfx(SoundKeys.JingleDiscovery, 0.6f);
            if (o.Judgement != Judgement.Interrupt || (Session.Tier != null && Session.Tier.InterruptPenalty > 0))
                voice.JudgeSound(Session, o.Judgement, now, gesture);
            if (wasHarmony != Session.IsHarmony) AudioService.SetCalmHarmony(Session.IsHarmony);
            if (o.Failed) { Finish(false); return; }
            if (o.Completed) Finish(true);
        }

        private void Judge(Judgement j, double offset)
        {
            LastJudgement = j;
            LastOffset = offset;
            LastJudgeAt = Elapsed;
        }

        private void Finish(bool success)
        {
            var s = Session;
            timing.End(success ? "success" : "failed");
            var rank = CalmGrade.Rank(s.PerfectCount, s.GoodCount, s.MissCount);
            // 끝 소리도 실제 달래기처럼 곡의 음으로(성공 = 끝 화음, 실패 = 내려가는 세 음).
            bool sung = success ? voice.PlayCadence(s, CalmNow) : voice.PlaySigh(s, CalmNow);
            if (!sung) UiAudio.Play(success ? UiSfx.Confirm : UiSfx.Denied);
            OpenResult(success, s, rank);
            // 실패·끝 처리 뒤에는 비워진 상태를 다시 쓰지 않는다(작업 규칙 2번).
            StopPlaying(false);
        }

        /// <summary>결과 창 글을 한 번 만들어 둔다(끝날 때 한 번이라 매 프레임 할당이 아니다).</summary>
        private void OpenResult(bool success, CalmSession s, CalmRank rank)
        {
            resultOpen = true;
            resultSuccess = success;
            resultOpenedAt = Elapsed;
            resultRankValue = rank;
            resultHeadline = Loc.Get(success ? "dev.songtest.panel_success" : "dev.songtest.panel_failed");
            string who = HintText.MonsterName(CalmSpec.Id) + " · " + HintText.MoodName(playMood);
            resultSub = success ? who : who + " · " + Loc.Get("dev.songtest.panel_fail_reason");
            resultRank = Loc.Format("dev.songtest.panel_rank", rank);
            resultCounts = Loc.Format("dev.songtest.panel_counts", s.PerfectCount, s.GoodCount, s.MissCount, s.BestCombo);
            var t = timing.LastSummary;
            resultTiming = null;
            if (t != null && t.Count >= 4)
            {
                int ms = (int)System.Math.Round(t.MedianMs);
                string dir = System.Math.Abs(ms) <= CalmTimingLog.TightMs ? Loc.Get("dev.songtest.on_time") : Loc.Get(ms > 0 ? "dev.songtest.late" : "dev.songtest.early");
                resultTiming = Loc.Format("dev.songtest.timing", ms > 0 ? "+" + ms : ms.ToString(), dir, (int)System.Math.Round(t.SpreadMs));
            }
            resultContinue = Loc.Get("dev.songtest.panel_continue");
            lastResult = HintText.MonsterName(CalmSpec.Id) + " · " + resultHeadline + " · " + resultRank; // 고르는 화면 오른쪽 칸에 남긴다
        }

        // ---------- 그리기 ----------

        public override void Draw()
        {
            int w = MenuDraw.LogicalWidth, h = MenuDraw.LogicalHeight;
            TitleBackdrop.Draw(w, h);
            MenuDraw.Backdrop(MenuDraw.BackdropColor);
            if (Session != null)
            {
                var view = GameRoot.Instance != null && GameRoot.Instance.View != null ? GameRoot.Instance.View.ScreenRect : new Rect(0, 0, Screen.width, Screen.height);
                CalmHud.DrawCalmView(this, view, Hud.UiScale);
                // 새 테이밍창은 오른쪽 위에 Esc 안내가 따로 있다(밝은 풍경 위 흐린 글은 안 읽힌다)
                if (!CalmHud.UsesScene(this)) MenuDraw.Text(new UiRect(0, 8, w, 20), playHelp, MenuDraw.Style(1, TextAnchor.MiddleCenter), MenuDraw.DimTextColor);
                return;
            }

            if (resultOpen) { DrawResult(w, h); return; }

            DrawFinder();
        }

        protected override void DrawCard(UiRect r, int index, bool picked)
        {
            int at = shown[index];
            CardFrame(r, picked);
            var pic = new UiRect(r.X + 2, r.Y + 2, r.W - 4, r.H - 38);
            MenuDraw.Fill(pic, UiSkin.BarEmpty);
            LabiPickerScreen.DrawLabi(pic, specs[at].Id, false);
            Line(new UiRect(r.X + 3, pic.Bottom + 1, r.W - 6, 16), names[at], UiSkin.Text);
            Line(new UiRect(r.X + 3, pic.Bottom + 17, r.W - 6, 16), StarTexts[specs[at].Grade], UiSkin.Dim);
            HeartButton(new UiRect(pic.Right - 21, pic.Y + 3, 18, 18), favorites.Contains(specs[at].Id), ZoneHeart, at);
        }

        private static readonly string[] StarTexts = { "", "★1", "★2", "★3", "★4", "★5", "★6" };

        protected override void DrawSide(UiRect r)
        {
            if (!HasLabi) return;
            int at = shown[Picked];
            StageGui.Card(MenuDraw.ToScreen(r), UiSkin.NoteFill, UiSkin.Line);
            int x = r.X + 8, w = r.W - 16, y = r.Y + 8;
            var pic = new UiRect(x, y, w, Mathf.Min(130, r.H - 330));
            MenuDraw.Fill(pic, UiSkin.BarEmpty);
            LabiPickerScreen.DrawLabi(pic, specs[at].Id, false);
            y = pic.Bottom + 4;
            Heading(new UiRect(x, y, w, 26), names[at]);
            y += 27;
            Line(new UiRect(x, y, w, 16), homes[at], UiSkin.Dim);
            y += 17;
            Line(new UiRect(x, y, w, 16), sideInfo, UiSkin.Dim);
            y += 22;
            Line(new UiRect(x, y, w, 16), moodTitle, UiSkin.Accent, TextAnchor.MiddleLeft);
            y += 18;
            for (int i = 0; i < moods[at].Length; i++, y += 24)
                ZoneButton(new UiRect(x, y, w, 21), moodLabels[i], i == moodIndex[at] ? StageGui.Look.Selected : StageGui.Look.Normal, ZoneMood, i);
            y += 4;
            Line(new UiRect(x, y, w, 16), gradeText, UiSkin.Accent, TextAnchor.MiddleLeft);
            y += 18;
            int bw = (w - 8) / 3;
            for (int i = 0; i < gradeLabels.Length; i++)
                ZoneButton(new UiRect(x + i * (bw + 4), y, bw, 21), gradeLabels[i], i == grade - 1 ? StageGui.Look.Selected : StageGui.Look.Normal, ZoneGrade, i);
            y += 26;
            var go = new UiRect(x, r.Bottom - 42, w, 34);
            if (lastResult != null) MenuDraw.Wrapped(new UiRect(x, y, w, go.Y - 4 - y), lastResult, UiSkin.Text);
            GoButton(go, PickLabel, true, ZonePlay);
        }

        /// <summary>
        /// 끝난 판 결과 창: 맨 위에 "달래기 성공!/실패"를 크게, 그 아래 라비·기분, 등급, 판정 수, 누른 때.
        /// 창 너비는 가장 긴 줄에 맞춘다(언어마다 길이가 달라 고정 너비면 잘린다, 작업 규칙 10번 UI).
        /// </summary>
        private void DrawResult(int w, int h)
        {
            var big = MenuDraw.Style(4, TextAnchor.MiddleCenter);
            var mid = MenuDraw.Style(2, TextAnchor.MiddleCenter);
            var small = MenuDraw.Style(1, TextAnchor.MiddleCenter);
            float scale = MenuDraw.Scale;
            int need = Mathf.Max(LineW(big, resultHeadline, scale), LineW(small, resultSub, scale));
            need = Mathf.Max(need, LineW(small, resultCounts, scale));
            if (resultTiming != null) need = Mathf.Max(need, LineW(small, resultTiming, scale));
            int pw = Mathf.Min(w - 16, Mathf.Max(300, need + 40));
            int bigH = LineH(big, scale), midH = LineH(mid, scale), smallH = LineH(small, scale);
            int ph = 16 + bigH + 6 + smallH + 10 + midH + 8 + smallH + (resultTiming != null ? 4 + smallH : 0) + 14 + MenuLayout.FooterHeight + 12;
            var r = new UiRect(w / 2 - pw / 2, Mathf.Max(8, h / 2 - ph / 2), pw, ph);
            MenuDraw.Panel(r);
            int y = r.Y + 16;
            // 성공은 초록, 실패는 주황 — 같은 판·글씨 체계(UiSkin)의 색만 쓴다.
            MenuDraw.Text(new UiRect(r.X, y, r.W, bigH), resultHeadline, big, resultSuccess ? UiSkin.Good : UiSkin.Warn);
            y += bigH + 6;
            MenuDraw.Text(new UiRect(r.X, y, r.W, smallH), resultSub, small, UiSkin.Text);
            y += smallH + 10;
            MenuDraw.Text(new UiRect(r.X, y, r.W, midH), resultRank, mid, RankColor(resultRankValue));
            y += midH + 8;
            MenuDraw.Text(new UiRect(r.X, y, r.W, smallH), resultCounts, small, UiSkin.Text);
            y += smallH;
            if (resultTiming != null)
            {
                y += 4;
                MenuDraw.Text(new UiRect(r.X, y, r.W, smallH), resultTiming, small, UiSkin.Dim);
            }
            int hintW = MenuDraw.KeyHintWidth(keyConfirm, resultContinue);
            MenuDraw.KeyHint(r.X + (r.W - hintW) / 2, r.Bottom - MenuLayout.FooterHeight - 10, keyConfirm, resultContinue);
        }

        private int LineW(GUIStyle st, string text, float scale)
        {
            measure.text = text;
            return Mathf.CeilToInt(st.CalcSize(measure).x / scale);
        }

        /// <summary>글꼴 한 줄 높이(논리 픽셀). 칸 높이를 글꼴보다 낮게 잡지 않는다(작업 규칙 2번).</summary>
        private int LineH(GUIStyle st, float scale)
        {
            measure.text = "가";
            return Mathf.CeilToInt(st.CalcSize(measure).y / scale) + 2;
        }

        private static Color RankColor(CalmRank r)
        {
            // 서식지 결과창(CalmHud)과 같은 등급 색. 밝은 등급은 어두운 판 위라 그대로 읽힌다.
            switch (r)
            {
                case CalmRank.S: return UiSkin.Accent;
                case CalmRank.A: return UiSkin.Good;
                default: return UiSkin.Text;
            }
        }
    }
}
#endif
