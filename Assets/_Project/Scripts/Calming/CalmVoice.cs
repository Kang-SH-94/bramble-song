// 역할: 몸짓 방식 달래기의 소리 한곳. 키 하나 = 가락 한 토막(PhraseBook)을 반주 화음에 맞춰 예약하고,
// 라비 부름 가락·판정 종·끝 화음을 곡의 음으로 낸다.
// 붙이는 곳: 없음 (보통 클래스). 서식지 달래기(HabitatController)와 노래 테스트(SongTestScreen)가 하나씩 만들어 쓴다.
// 왜 따로 두나: 노래 테스트가 이 소리를 못 써서 예전 줄 방식으로만 돌았다(시험 소감: 연습에서 등급 차이가 안 느껴짐).
// 두 화면이 같은 코드를 써야 연습과 실제 달래기가 똑같이 들린다.
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using UnityEngine;

namespace BrambleSong
{
    public sealed class CalmVoice
    {
        // 기분(Mood)마다 곡이 달라 조·화음·빠르기가 바뀐다. 칸 = Mood 번호. 달래기 시작 때 한 번씩만 만든다.
        // startChords는 시작 기분의 표(화음이 있는 곡인지 확인용).
        private ChordSpan[] startChords;
        private readonly ChordSpan[][] moodChords = new ChordSpan[3][];
        private readonly int[] moodBaseMidi = new int[3];
        // 기분마다 곡의 으뜸음(C=0)과 단조인지. 내 대답 음을 그 조 안에서 고른다(GestureCry.AnswerMidiInKey).
        private readonly int[] moodTonic = new int[3];
        private readonly bool[] moodMinor = new bool[3];
        private readonly double[] moodStepSeconds = new double[3];
        private readonly PhraseNote[] phraseBuffer = new PhraseNote[PhraseBook.MaxNotes];
        /// <summary>판정 종·막힌 음·끝 화음 같은 곡 장식 소리(CalmCueBook)를 채울 칸.</summary>
        public readonly CueNote[] Cues = new CueNote[CalmCueBook.MaxCues];
        /// <summary>괴물 부름 가락을 어디까지 예약했는지(판정 시계). 소리 자리(16개)를 미리 다 쓰지 않게 바로 앞 것만 예약한다.</summary>
        private double cueVoicedUntil;
        /// <summary>세기 마디(4·3·2·1) 소리를 예약한 마지막 주고받기 번호.</summary>
        /// <summary>은은한 박 소리를 다음에 예약할 주고받기 번호와 그 안의 박(-1이면 처음부터).</summary>
        private int guideCycle = -1, guideBeat;
        /// <summary>홀드로 이어 부는 끝음의 소리 자리(일찍 떼면 AudioService.ReleaseNote로 줄인다). 없으면 -1.</summary>
        private int heldNoteHandle = -1;

        /// <summary>화음표가 있는 곡인지(없으면 옛 줄 방식 곡이라 토막 소리를 내지 않는다).</summary>
        public bool HasChords { get { return startChords != null; } }

        public ChordSpan[] ChordsFor(int mood) { return mood >= 0 && mood < moodChords.Length ? moodChords[mood] : null; }
        public double StepSecondsFor(int mood) { return mood >= 0 && mood < moodStepSeconds.Length ? moodStepSeconds[mood] : 0.25; }

        /// <summary>달래기 곡의 박별 화음 표와 가락 높이를 한 번만 만든다(누를 때마다 찾지 않게).</summary>
        public void Prepare(CalmSession session, string speciesId)
        {
            startChords = null;
            cueVoicedUntil = 0;
            guideCycle = -1;
            guideBeat = 0;
            heldNoteHandle = -1;
            // 기분이 바뀌면 다른 곡(다른 조·화음)으로 넘어간다. 토막·장식 소리가 지금 곡의 화음을 따르게 기분마다 표를 만든다.
            for (int m = 0; m < moodChords.Length; m++)
            {
                moodChords[m] = null;
                var song = CalmSongBook.Get(speciesId, (Mood)m);
                if ((Mood)m == session.CurrentMood && session.CurrentChart.Song != null) song = session.CurrentChart.Song;
                if (song == null || string.IsNullOrEmpty(song.Chords)) continue;
                moodChords[m] = PhraseBook.ChordsPerBeat(song.Chords);
                var pitches = song.MelodyPitches;
                moodBaseMidi[m] = pitches != null && pitches.Length > 0 ? pitches[0] : 60;
                // 첫 화음을 곡의 으뜸 화음으로 본다(달래기 곡은 모두 으뜸 화음으로 시작한다).
                var first = moodChords[m][0];
                moodTonic[m] = first.Root;
                moodMinor[m] = IsMinor(first);
                // 테이밍 빠르기는 테마 곡과 다를 수 있다(TamingStarRules). 끝 화음도 지금 치는 박에 맞춘다.
                moodStepSeconds[m] = session.Style == CalmStyle.GestureAnswer ? session.SecondsPerBeat / song.StepsPerBeat : song.StepSeconds;
            }
            startChords = moodChords[(int)session.CurrentMood];
            // 몸짓 방식은 반주를 낮춰 라비 부름·내 가락이 앞에 나오게 한다(EndCalmFocus가 되돌린다).
            // 반주를 끄면(GestureRules.BackingEnabled=false) 가이드 박·라비 울음·내 가락만 들린다.
            // 왜: 뒤에서 도는 반주(테마음)가 박과 맞지 않게 들려 박을 잡기 어려웠다(시험 소감 "일단 꺼 버려, 가이드만").
            AudioService.SetCalmBedGain(session.Style != CalmStyle.GestureAnswer ? 1f : GestureRules.BackingEnabled ? GestureBedGain : 0f);
        }

        /// <summary>
        /// at(판정 시계)에 도는 바퀴를 찾아 그 곡의 화음과, 가장 가까운 반 박에 맞춘 시각을 돌려준다.
        /// 바퀴는 곡 처음에서 시작하므로 박 위치는 바퀴 시작에서 센다(기분이 바뀌어 빠르기가 달라져도 맞는다).
        /// </summary>
        public bool BeatAt(CalmSession session, double at, out ChordSpan chord, out double snapped, out int mood)
        {
            chord = default(ChordSpan);
            snapped = at;
            mood = 0;
            if (session == null) return false;
            mood = (int)session.CurrentMood;
            var loops = session.Loops;
            LoopEvent loop = null;
            for (int i = loops.Count - 1; i >= 0; i--)
            {
                if (loops[i].StartTime <= at + 1e-6) { loop = loops[i]; break; }
            }
            if (loop == null && loops.Count > 0) loop = loops[0];
            if (loop != null) mood = (int)loop.Chart.Mood;
            var table = moodChords[mood];
            if (table == null) { mood = (int)session.CurrentMood; table = startChords; }
            if (table == null) return false;
            double spb = loop != null ? loop.Chart.SecondsPerBeat : session.SecondsPerBeat;
            double origin = loop != null ? loop.StartTime : session.StartTime;
            double beat = PhraseBook.SnapToHalfBeat((at - origin) / spb);
            snapped = origin + beat * spb;
            chord = PhraseBook.ChordAt(table, System.Math.Max(0, beat));
            return true;
        }

        /// <summary>화음이 단3도(3반음)를 갖고 장3도(4반음)는 없으면 단조 화음으로 본다.</summary>
        private static bool IsMinor(ChordSpan chord)
        {
            bool m3 = false, M3 = false;
            if (chord.Intervals != null)
                foreach (int iv in chord.Intervals) { if (iv % 12 == 3) m3 = true; if (iv % 12 == 4) M3 = true; }
            return m3 && !M3;
        }

        /// <summary>판정 시계 시각을 소리 장치 시각으로 바꾸고, 이미 지났으면 지금 바로로 당긴다.</summary>
        public static double DspAt(double judgeTime)
        {
            double t = CalmSound.ToDsp(judgeTime);
            double dspNow = AudioSettings.dspTime + 0.01;
            return t < dspNow ? dspNow : t;
        }

        /// <summary>
        /// 판정 소리를 곡에 얹는다: 완벽·좋음은 그 박 화음의 작은 종, 놓침·틀린 음·헛누름은 박에 맞춘 막힌 음.
        /// 화음표가 없는 곡(옛 줄 방식 곡)은 예전 효과음을 쓴다.
        /// </summary>
        public void JudgeSound(CalmSession session, Judgement j, double at, bool gesture)
        {
            ChordSpan chord;
            double snapped;
            int mood;
            if (!BeatAt(session, at, out chord, out snapped, out mood))
            {
                switch (j)
                {
                    case Judgement.Perfect: AudioService.PlaySfx(SoundKeys.CalmPerfect, gesture ? 0.25f : 0.6f); break;
                    case Judgement.Good: AudioService.PlaySfx(SoundKeys.CalmGood, gesture ? 0.25f : 0.6f); break;
                    case Judgement.Stray: AudioService.PlaySfx(SoundKeys.CalmEmpty, gesture ? 0.4f : 1f); break;
                    case Judgement.Interrupt: AudioService.PlaySfx(SoundKeys.CalmEmpty, 0.5f); break;
                    case Judgement.WrongNote:
                    case Judgement.Miss: AudioService.PlaySfx(SoundKeys.CalmMiss); break;
                }
                return;
            }
            int n;
            float vol;
            switch (j)
            {
                // 몸짓 방식은 가락 토막 자체가 소리라 종은 작게 깐다(가락을 덮지 않게).
                case Judgement.Perfect: n = CalmCueBook.JudgeChime(chord, true, Cues); vol = gesture ? 0.6f : 1f; break;
                case Judgement.Good: n = CalmCueBook.JudgeChime(chord, false, Cues); vol = gesture ? 0.6f : 1f; break;
                case Judgement.Stray: n = CalmCueBook.MissNote(chord, Cues); vol = 0.45f; break;
                case Judgement.Interrupt: n = CalmCueBook.MissNote(chord, Cues); vol = 0.4f; break;
                case Judgement.WrongNote:
                case Judgement.Miss: n = CalmCueBook.MissNote(chord, Cues); vol = 0.8f; break;
                default: return;
            }
            AudioService.ScheduleCues(Cues, n, DspAt(snapped), vol);
        }

        /// <summary>
        /// 가락 토막 하나를 소리 시계에 예약한다. 시작은 가장 가까운 반 박에 맞춘다(조금 일찍 누르면 박에 맞춰 나오고,
        /// 늦게 누르면 바로 나온다). 음은 그 박의 반주 화음에서 고른다. 그래서 무엇을 눌러도 곡의 한 부분처럼 들린다.
        /// </summary>
        /// <param name="sustainUntil">0보다 크면 토막 끝음을 이 시각(판정 시계)까지 이어 분다(길게 누르는 몸짓). 북은 끝음 뒤를 작은 굴리기(롤)로 채운다.</param>
        public void PlayPhrase(CalmSession session, Instrument instrument, PhraseKind kind, double at, float volume, bool player = false, double sustainUntil = 0)
        {
            PlayPhrase(session, instrument, kind, at, volume, player, sustainUntil, true);
        }

        /// <summary>
        /// 몸짓 하나의 대답 음 하나를 예약한다(at = 판정 시계). 피리·하프는 곡의 조 안 음 하나, 북은 손북 한 번.
        /// 내 대답과 라비 부름(GestureCry.CallSingsAnswer)이 같이 쓴다. 반환: 길게 이은 음의 손잡이(-1 = 없음).
        /// </summary>
        private int ScheduleAnswerTone(CalmSession session, Instrument instrument, PhraseKind kind, int mood, double at, float volume, double sustainUntil)
        {
            double start = DspAt(at);
            int tonic = moodChords[mood] != null ? moodTonic[mood] : moodBaseMidi[mood] % 12;
            bool minor = moodChords[mood] != null && moodMinor[mood];
            // 북도 몸짓 하나 = 손북 한 번. 예전엔 북만 토막(4~8번 두드림)을 쳐서 빠른 곡에서 누를 때마다 연타가 겹쳤다(그림자표범 소감 12-17).
            if (instrument == Instrument.Drum)
            {
                int drumMidi = GestureCry.DrumAnswerMidi(tonic, minor, kind);
                AudioService.ScheduleTone(CalmTone.Tom, drumMidi, start, volume);
                // 길게 하는 몸짓: 북은 소리를 늘일 수 없어 박마다 작게 한 번 더 친다(라비 울음 홀드와 같은 방식).
                if (sustainUntil > 0)
                {
                    double spb = session.SecondsPerBeat;
                    for (double t = at + spb; t < sustainUntil - 0.01; t += spb)
                        AudioService.ScheduleTone(CalmTone.Tom, drumMidi, DspAt(t), volume * GestureCry.HoldRepeatVolume);
                }
                return -1;
            }
            int answerMidi = GestureCry.AnswerMidiInKey(tonic, minor, kind);
            if (sustainUntil > 0)
            {
                double held = System.Math.Max(GestureCry.AnswerSeconds, DspAt(sustainUntil) - start);
                return AudioService.ScheduleNote(instrument, answerMidi, start, volume, held);
            }
            // 짧은 음 파일은 0.5초 넘게 울려서(오카리나) 정한 길이(AnswerSeconds)에서 부드럽게 끊는다.
            // 왜: ScheduleNote(길이)는 짧은 음이면 길이를 무시하고 파일 끝까지 울려, 대답 음이 길게 끌렸다(12-17 소감 "음이 이상").
            AudioService.ScheduleNoteCut(instrument, answerMidi, start, volume, GestureCry.AnswerSecondsAt(session.SecondsPerBeat));
            return -1;
        }

        /// <summary>이 판정의 내 가락을 박 자리에 맞춰 낼지. 맞힘·빈 박 가락만 박에 맞추고, 박을 벗어난 누름은 누른 순간에 낸다.</summary>
        public static bool SnapsToBeat(Judgement j)
        {
            return j == Judgement.Perfect || j == Judgement.Good || j == Judgement.Free;
        }

        /// <param name="snapToBeat">false면 가장 가까운 반 박으로 옮기지 않고 누른 순간에 낸다. 박을 벗어난 누름(빠름·늦음·틀림)에 쓴다.
        /// 왜: 늦게 누른 소리가 다음 반 박으로 옮겨 나서 엇박처럼 들렸고, 그 소리를 따라 다음 박까지 어긋났다(시험 소감).</param>
        public void PlayPhrase(CalmSession session, Instrument instrument, PhraseKind kind, double at, float volume, bool player, double sustainUntil, bool snapToBeat)
        {
            ChordSpan chord;
            double snapped;
            int mood;
            if (!BeatAt(session, at, out chord, out snapped, out mood)) return;
            if (!snapToBeat) snapped = at;
            // snapped는 판정 시계 시각이라 소리 장치 시각으로 바꿔 예약한다(dspTime이 멈췄던 만큼 어긋남 보정).
            double start = DspAt(snapped);
            // 몸짓 달래기의 내 대답: 라비 울음처럼 몸짓 하나 = 짧은 음 하나(몸짓별 높이). 가락 토막은 음이 길고 다음 박까지 이어져
            // 라비 부름과 안 맞게 들렸다(시험 소감 "음 하나가 너무 길게 느껴져").
            if (player && session.Style == CalmStyle.GestureAnswer && GestureCry.AnswerSingleNote)
            {
                int handle = ScheduleAnswerTone(session, instrument, kind, mood, snapped, volume, sustainUntil);
                if (sustainUntil > 0) heldNoteHandle = handle;
                return;
            }
            int n = PhraseBook.Render(kind, instrument, chord, moodBaseMidi[mood], moodStepSeconds[mood], phraseBuffer);
            bool drum = instrument == Instrument.Drum;
            // 어울림(콤보) 동안에는 라비가 내가 친 긴 음에 화음 음(3도쯤 위)으로 같이 부른다. 짧은 꾸밈음까지 따라 하면 흐려져서 3음까지만.
            bool hum = player && session.IsHarmony && !drum;
            int hums = 0;
            double longNote = moodStepSeconds[mood] * 0.9;
            // 라비 부름(player=false)은 낮게, 짧게 끊어 부른다. 왜: 높은 음이 이어져 듣기 싫고 박자가 안 느껴졌다(시험 소감).
            bool call = !player;
            double callLen = moodStepSeconds[mood] * CallNoteRatio;
            for (int i = 0; i < n; i++)
            {
                var pn = phraseBuffer[i];
                int midi = pn.Midi;
                if (call && !drum)
                {
                    while (midi > CallPitchCeiling && midi - 12 >= PhraseBook.NoteMin) midi -= 12;
                    if (!(sustainUntil > 0 && i == n - 1) && pn.Length > callLen) pn.Length = callLen;
                }
                // 북은 가운데·높은 북을 그 박 화음 높이의 손북으로 친다. 높이 없는 북은 반주 위에서 음악이 아니라 소리로만 들린다(시험 소감).
                if (drum && CalmCueBook.TuneDrum(chord, ref midi)) AudioService.ScheduleTone(CalmTone.Tom, midi, start + pn.Offset, pn.Velocity * volume);
                // 긴 끝음은 길이를 넘겨 짧은 음 파일에서 툭 끊기지 않고 이어지게 한다.
                else if (sustainUntil > 0 && i == n - 1)
                {
                    // 홀드: 끝음을 홀드 끝까지 늘린다(일찍 떼면 그 음만 줄인다).
                    double len = System.Math.Max(pn.Length, DspAt(sustainUntil) - (start + pn.Offset));
                    int handle = AudioService.ScheduleNote(instrument, midi, start + pn.Offset, pn.Velocity * volume, len);
                    if (player) heldNoteHandle = handle;
                }
                else AudioService.ScheduleNote(instrument, midi, start + pn.Offset, pn.Velocity * volume, pn.Length);
                if (hum && hums < 3 && pn.Length >= longNote)
                {
                    AudioService.ScheduleTone(CalmTone.Hum, CalmCueBook.HarmonyAbove(chord, midi), start + pn.Offset, pn.Velocity * volume * 0.45f);
                    hums++;
                }
            }
            // 북 토막은 첫 박에 그 화음의 베이스를 받쳐 준다(박을 이끄는 북이 화음 흐름도 같이 이끌게).
            if (drum) AudioService.ScheduleTone(CalmTone.Bass, CalmCueBook.ChordTone(chord, 0, 36), start, 0.55f * volume);
            // 북 홀드: 북은 길게 울리지 않으니 토막 뒤를 16분음표 굴리기로 점점 세게 채워 "이어지는" 소리를 낸다.
            if (drum && sustainUntil > 0 && n > 0)
            {
                double step = moodStepSeconds[mood] * 0.5;
                double rollFrom = start + phraseBuffer[n - 1].Offset + step;
                double rollTo = DspAt(sustainUntil);
                int count = 0;
                for (double t = rollFrom; t < rollTo && count < 24; t += step, count++)
                    AudioService.ScheduleNote(Instrument.Drum, PhraseBook.DrumMid, t, volume * (0.2f + 0.02f * count));
            }
        }

        /// <summary>플레이어가 홀드를 일찍 뗐을 때: 이어 불던 끝음(북은 굴리기)을 부드럽게 줄인다.</summary>
        public void BreakHold(Instrument instrument)
        {
            AudioService.ReleaseNote(heldNoteHandle);
            heldNoteHandle = -1;
            if (instrument == Instrument.Drum) AudioService.StopPhrases(); // 북 굴리기(롤) 예약을 멈춘다
        }

        /// <summary>라비 부름 가락의 가장 높은 음(MIDI 74 = 레5). 이보다 높은 음은 한 옥타브 내린다.</summary>
        public const int CallPitchCeiling = 74;
        /// <summary>라비 부름 음 길이 상한(가락 한 칸 길이에 곱함). 음 사이에 틈이 생겨 박이 들린다. 길게 하는 몸짓 끝음은 예외.</summary>
        public const double CallNoteRatio = 0.55;

        /// <summary>몸짓 방식에서 반주 바닥 음량. 부름은 이제 음색이 다른 라비 울음이라 묻히지 않아 조금만 낮춘다
        /// (0.6까지 낮췄더니 반주의 박 악기까지 묻혀 박을 잡기 어려웠다 — 시험 소감).</summary>
        public const float GestureBedGain = 0.85f;
        /// <summary>라비 부름 가락 음량(내 가락은 1). 예전 0.45는 반주에 묻혔다.</summary>
        public const float CallVolume = 0.9f;
        /// <summary>부름 마디 첫 몸짓에 겹치는 그 라비 울음 음량. 가락이 "라비가 내는 소리"로 들리게 하는 표시라 작게.</summary>
        public const float CallCryVolume = 0.35f;
        /// <summary>몸짓 울음 음량(GestureCry.Enabled일 때 부름의 주 소리).</summary>
        public const float GestureCryVolume = 0.9f;

        /// <summary>
        /// 괴물 부름 몸짓을 그 가락으로 불러 준다(바로 앞 0.25초 안에 올 것만 예약).
        /// 라비는 자기가 좋아하는 악기(labiInstrument, 북 라비는 북)로 부르고, 마디 첫 몸짓에는 그 라비 울음을 작게 겹친다.
        /// 왜: 늘 하프로 불러 라비가 내는 소리 같지 않았다(시험 소감). 울음만으로 부르면 가락이 안 들려 악기 가락 + 울음 표시로 한다.
        /// </summary>
        public void VoiceCues(CalmSession session, Instrument player, Instrument labiInstrument, string speciesId, double now)
        {
            if (session == null || session.Style != CalmStyle.GestureAnswer) return;
            var cues = session.Cues;
            var voice = labiInstrument;
            for (int i = 0; i < cues.Count; i++)
            {
                var q = cues[i];
                if (q.Time <= cueVoicedUntil || q.Time > now + 0.25) continue;
                cueVoicedUntil = q.Time;
                if (GestureCry.Enabled)
                {
                    // 몸짓 하나 = 그 라비 울음 한 번(몸짓마다 높이만 다르게). 길게 하는 몸짓은 박마다 작게 한 번 더 울어 "길다"를 귀로 알린다.
                    string cry = SoundKeys.MonsterGesture(speciesId);
                    float pitch = GestureCry.PitchFor(q.Kind);
                    // 라비가 내 악기로 내가 대답할 음을 그대로 불러 주고, 울음은 작게 얹는다(대답 소리 시안 1번, 12-17 결정).
                    // 왜: 울음만 내면 음색·높이·음계가 내 대답과 전혀 달라 잘 쳐도 틀린 것처럼 들렸다(소감 "라비 소리와 이질감").
                    bool sings = GestureCry.CallSingsAnswer && GestureCry.AnswerSingleNote;
                    float cryVol = sings ? GestureCryVolume * GestureCry.CryUnderNoteRatio : GestureCryVolume;
                    AudioService.ScheduleSfxPitched(cry, DspAt(q.Time), cryVol, pitch);
                    for (int b = 1; b <= q.HoldBeats; b++)
                        AudioService.ScheduleSfxPitched(cry, DspAt(q.Time + b * session.SecondsPerBeat), cryVol * GestureCry.HoldRepeatVolume, pitch);
                    ChordSpan chord;
                    double snapped;
                    int mood;
                    if (sings && BeatAt(session, q.Time, out chord, out snapped, out mood))
                        ScheduleAnswerTone(session, player, q.Kind, mood, q.Time, CallNoteVolume, q.HoldBeats > 0 ? q.Time + q.HoldBeats * session.SecondsPerBeat : 0);
                    continue;
                }
                // 길게 하는 몸짓은 라비도 끝음을 길게 이어 부른다(대답도 그만큼 길게 누르라는 귀 신호).
                PlayPhrase(session, voice, q.Kind, q.Time, CallVolume, false, q.HoldBeats > 0 ? q.Time + q.HoldBeats * session.SecondsPerBeat : 0);
                if (q.Beat < 1e-6) AudioService.ScheduleSfx(SoundKeys.MonsterCall(speciesId), DspAt(q.Time), CallCryVolume);
            }
            // 세기 소리는 따로 예약하지 않고 가이드 박 위에 얹는다(ScheduleGuideBeats). 한 곳에서 같은 박 격자로 예약해야
            // 세기 동안에도 박이 끊기지 않는다(시험 소감 "카운트 중에는 박자가 멈춰 애매하다").
            ScheduleGuideBeats(session, now);
        }

        /// <summary>라비가 부름에서 내 악기로 내는 음의 음량(내 대답 1.0보다 조금 작게: 대답이 앞에 들리게).</summary>
        public const float CallNoteVolume = 0.9f;

        /// <summary>모든 박(부름·세기·대답)에 끊김 없이 나는 은은한 박 소리 음량. 귀가 박을 계속 따라가게 하는 메트로놈.</summary>
        public const float GuideTickVolume = 0.45f;

        /// <summary>세기 마디(4·3·2·1)에 가이드 박 위로 얹는 세기 소리 음량. 마지막 박("1")은 높은 음으로 강세.</summary>
        public const float CountLayerVolume = 0.8f;
        /// <summary>마디 첫 박(낮은 테 북) 음량. 강박이 귀로 먼저 잡히게 나무 블록보다 크다.</summary>
        public const float DownBeatVolume = 0.75f;
        /// <summary>반 박 셰이커 음량. 엇박 자리를 알려 주는 보조라 작게(귀 피로 규칙).</summary>
        public const float ShakerVolume = 0.5f;

        /// <summary>
        /// 모든 박에 은은한 가이드 박 소리를 끊김 없이 깔고, 세기 마디에서는 같은 박에 세기 소리를 얹는다.
        /// 왜: 세기가 끝나면 귀로 따라갈 박이 없어 대답 박을 놓쳤고(시험 소감 "지속적으로 가이드음"),
        /// 세기 동안 가이드가 빠지고 세기 소리만 따로 나면 박이 멈춘 것처럼 들렸다(시험 소감 "가이드는 계속, 거기에 맞춰 세기").
        /// 바로 앞 0.25초 안에 올 박만 하나씩 예약한다(예약 소리 자리를 미리 다 쓰지 않게).
        /// </summary>
        private void ScheduleGuideBeats(CalmSession session, double now)
        {
            // 가이드 스위치를 꺼도 세기 소리는 나야 하므로 둘 다 꺼졌을 때만 빠진다.
            if ((!GestureRules.GuideBeatsEnabled && GestureRules.GapBeats <= 0) || session.IsCompleted || session.IsFailed || now < session.StartTime - 0.25) return;
            double spb = session.SecondsPerBeat;
            int cycleBeats = GestureRules.CycleBeats;
            for (int guard = 0; guard < 4; guard++)
            {
                if (guideCycle < 0) { guideCycle = 0; guideBeat = 0; }
                double t = session.CycleStart(guideCycle) + guideBeat * spb;
                if (t > now + 0.25) return;
                if (t >= now - 0.05)
                {
                    int countIndex = guideBeat - GestureRules.CallBeats;
                    if (countIndex >= GestureRules.GapBeats) countIndex = -1;
                    ScheduleBeat(DspAt(t), spb, GestureRules.IsBarStart(guideBeat), countIndex, GestureRules.GapBeats);
                }
                if (++guideBeat >= cycleBeats) { guideBeat = 0; guideCycle++; }
            }
        }

        /// <summary>
        /// 바퀴들을 소리 시계에 예약한다. 기분이 바뀌어 다른 곡으로 넘어가는 바퀴는 앞 바퀴 마지막 박에
        /// 새 곡 첫 화음으로 올라가는 장식을 깔아 뚝 끊기지 않게 한다. (0번은 준비 박, 1번은 첫 바퀴라 건너뛴다.)
        /// 돌려주는 값: 다음에 예약할 바퀴 번호.
        /// </summary>
        /// <summary>준비 박: 박마다 가이드 나무 박, 그 위에 세기 소리(마지막 박만 강세). 대답 전 세기와 같은 소리다.</summary>
        private static void ScheduleIntroCount(double bpm, double dspStart, int beats)
        {
            double spb = 60.0 / bpm;
            for (int i = 0; i < beats; i++)
            {
                ScheduleBeat(dspStart + i * spb, spb, GestureRules.IsBarStart(i), i, beats);
            }
        }

        // 세기 박 소리 차례(GestureRules.CountToneIndex): 솔·미·레·높은 도.
        private static readonly string[] CountKeys = { SoundKeys.CalmCountIn, SoundKeys.CalmCountInMi, SoundKeys.CalmCountInRe, SoundKeys.CalmCountInAccent };

        /// <summary>
        /// 박 하나의 가이드 소리. 박 방식 3번(AccentedGuide): 마디 첫 박은 낮은 테 북, 나머지는 나무 블록, 반 박 뒤에 작은 셰이커.
        /// countIndex가 0 이상이면 세기 소리(솔·미·레·높은 도)를 얹는다. 준비 박과 주고받기가 같은 소리를 쓰게 한 곳에 둔다.
        /// </summary>
        private static void ScheduleBeat(double dsp, double spb, bool barStart, int countIndex, int countBeats)
        {
            if (GestureRules.GuideBeatsEnabled)
            {
                bool down = GestureRules.AccentedGuide && barStart;
                AudioService.ScheduleSfx(down ? SoundKeys.CalmGuideDown : SoundKeys.CalmGuide, dsp, down ? DownBeatVolume : GuideTickVolume);
                if (GestureRules.AccentedGuide) AudioService.ScheduleSfx(SoundKeys.CalmGuideShaker, dsp + spb * 0.5, ShakerVolume);
            }
            if (countIndex >= 0) AudioService.ScheduleSfx(CountKeys[GestureRules.CountToneIndex(countIndex, countBeats)], dsp, CountLayerVolume);
        }

        public int ScheduleLoops(CalmSession session, string speciesId, int scheduledLoops)
        {
            // 판정 시계 T의 음은 소리 시계 T에 예약한다. 기기의 소리 지연만큼 늦게 들리고,
            // 판정 시계도 그만큼(입력 보정) 늦으니 들리는 순간 누르면 딱 맞는다.
            var loops = session.Loops;
            while (scheduledLoops < loops.Count)
            {
                var loop = loops[scheduledLoops];
                double at = System.Math.Max(CalmSound.ToDsp(loop.StartTime), AudioSettings.dspTime + 0.02);
                if (!GestureRules.UsesChordIntro(session.Style))
                {
                    // 반주 없는 몸짓 방식: 준비 박도 대답 세기와 같은 짧은 나무 박 + 세기 소리로 센다(긴 화음 없이).
                    // 곡 바퀴는 반주가 꺼져 있으니 예약하지 않는다.
                    if (loop.Chart.IsCountIn) ScheduleIntroCount(loop.Chart.Bpm, at, loop.Chart.LoopBeats);
                    scheduledLoops++;
                    continue;
                }
                CalmSound.Current.ScheduleLoop(speciesId, loop, at);
                if (scheduledLoops >= 2 && loop.Chart.Mood != loops[scheduledLoops - 1].Chart.Mood)
                {
                    var table = moodChords[(int)loop.Chart.Mood];
                    if (table != null)
                    {
                        double spb = loop.Chart.SecondsPerBeat;
                        int n = CalmCueBook.Pickup(table[0], spb, Cues);
                        AudioService.ScheduleCues(Cues, n, System.Math.Max(at - spb, AudioSettings.dspTime + 0.02));
                    }
                }
                scheduledLoops++;
            }
            return scheduledLoops;
        }

        /// <summary>실패: 라비가 힘없이 내려가는 세 음. 화음표가 없으면 false(부른 쪽이 예전 징글을 튼다).</summary>
        public bool PlaySigh(CalmSession session, double now)
        {
            ChordSpan chord;
            double snapped;
            int mood;
            if (!BeatAt(session, now, out chord, out snapped, out mood)) return false;
            int n = CalmCueBook.Sigh(chord, moodStepSeconds[mood] * 2, Cues);
            AudioService.ScheduleCues(Cues, n, DspAt(snapped));
            return true;
        }

        /// <summary>성공: 지금 곡의 마지막 화음 → 첫 화음으로 닫는다(다음 박에 맞춰). 화음표가 없으면 false.</summary>
        public bool PlayCadence(CalmSession session, double now)
        {
            ChordSpan chord;
            double snapped;
            int mood;
            if (!BeatAt(session, now, out chord, out snapped, out mood) || moodChords[mood] == null) return false;
            double spb = moodStepSeconds[mood] * 2;
            int n = CalmCueBook.Cadence(moodChords[mood], spb, Cues);
            double at = snapped < now ? snapped + spb * 0.5 : snapped;
            AudioService.ScheduleCues(Cues, n, DspAt(at));
            return true;
        }
    }
}
