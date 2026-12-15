// 역할: 키 하나로 나오는 "가락 토막"(내려오기, 부풀기, 통통 오르기, 떨기, 껑충, 돌기, 오르기, 숨 고르기)을 음 목록으로 만든다.
//       음 높이는 그때 반주의 화음에서 고르고, 악기마다 리듬과 꾸밈이 다르다(피리=가락, 하프=펼침화음·훑기, 북=리듬).
// 붙이는 곳: 없음 (엔진 없는 코드). 달래기·서식지 놀이가 Render로 음 목록을 받아 AudioService.ScheduleNote로 예약한다.
// 성능: Render는 부르는 쪽이 넘긴 배열에 채워 넣어 키를 누를 때 메모리를 새로 쓰지 않는다(작업 규칙 1번).
using System;
using System.Collections.Generic;
using BrambleSong.Logic.Sound;

namespace BrambleSong.Logic
{
    /// <summary>가락 토막 종류. 저장·Inspector에 들어갈 수 있어 숫자를 직접 적고 끝에만 추가한다.</summary>
    public enum PhraseKind
    {
        Fall = 0, Swell = 1, Bounce = 2, Trill = 3,
        // 악기 2단계(6키)부터: 껑충 뛰는 가락, 빙글 도는 가락. 3단계(8키)부터: 차곡차곡 오르는 가락, 숨 고르는 긴 음.
        Leap = 4, Turn = 5, Climb = 6, Hush = 7,
    }

    /// <summary>토막 안의 음 하나. Offset은 토막 시작부터 초, Length는 초.</summary>
    public struct PhraseNote
    {
        public double Offset;
        public double Length;
        public int Midi;
        public float Velocity;
    }

    public static class PhraseBook
    {
        /// <summary>토막 하나의 음은 이 수를 넘지 않는다. 부르는 쪽은 이 길이의 배열을 한 번만 만들어 쓴다.</summary>
        public const int MaxNotes = 12;

        /// <summary>악기 음 소리 파일이 있는 높이 범위. 토막 음은 이 안으로 옥타브를 옮겨 넣는다.</summary>
        public const int NoteMin = 45;
        public const int NoteMax = 88;

        // 북은 높이 대신 북 종류로 친다. 높이 범위 안의 네 음을 북 네 종류로 쓴다(낮은 북, 가운데 북, 높은 북, 테 치기).
        public const int DrumLow = 45;
        public const int DrumMid = 52;
        public const int DrumHigh = 59;
        public const int DrumSlap = 66;

        /// <summary>새 배열로 돌려주는 편한 판. 소리 미리듣기·테스트용. 게임 중에는 배열을 넘기는 판을 쓴다.</summary>
        public static PhraseNote[] Render(PhraseKind kind, Instrument instrument, ChordSpan chord, int baseMidi, double stepSeconds)
        {
            var buffer = new PhraseNote[MaxNotes];
            int n = Render(kind, instrument, chord, baseMidi, stepSeconds, buffer);
            var result = new PhraseNote[n];
            Array.Copy(buffer, result, n);
            return result;
        }

        /// <summary>
        /// 토막을 buffer에 채우고 음 개수를 돌려준다.
        /// stepSeconds: 8분음표 한 칸의 초(달래기 CalmChart.StepSeconds와 같다). 토막의 빠르기가 곡 빠르기를 따라간다.
        /// baseMidi: 이 높이 근처에서 화음 음을 고른다(곡의 가락 높이대, 보통 CalmChart.LanePitches[0]).
        /// </summary>
        public static int Render(PhraseKind kind, Instrument instrument, ChordSpan chord, int baseMidi, double stepSeconds, PhraseNote[] buffer)
        {
            if (buffer == null || buffer.Length < MaxNotes) throw new ArgumentException("buffer는 PhraseBook.MaxNotes 칸 이상이어야 해요");
            if (stepSeconds <= 0) stepSeconds = 0.3;
            int count;
            switch (instrument)
            {
                case Instrument.Drum: count = Drum(kind, stepSeconds, buffer); break;
                case Instrument.Harp: count = Harp(kind, chord, baseMidi, stepSeconds, buffer); break;
                default: count = Flute(kind, chord, baseMidi, stepSeconds, buffer); break;
            }
            for (int i = 0; i < count; i++) buffer[i].Midi = FitRange(buffer[i].Midi);
            return count;
        }

        // ---- 피리: 노래하는 가락. 화음 음 사이를 걷고, 끝 음을 길게 끌어 숨을 쉰다. ----
        private static int Flute(PhraseKind kind, ChordSpan chord, int baseMidi, double s, PhraseNote[] b)
        {
            int r = chord.RootNear(baseMidi);
            int third = r + Third(chord), fifth = r + Fifth(chord), top = r + 12;
            int n = 0;
            switch (kind)
            {
                case PhraseKind.Fall:
                    // 위 도 → 솔 → 미 → 도: 8분음표로 계단을 내려와 마지막 음을 한 박 반 끈다.
                    n = Put(b, n, 0, s * 0.9, top, 0.8f);
                    n = Put(b, n, s, s * 0.9, fifth, 0.7f);
                    n = Put(b, n, s * 2, s * 0.9, third, 0.7f);
                    n = Put(b, n, s * 3, s * 3, r, 0.75f);
                    break;
                case PhraseKind.Swell:
                    // 아래에서 짧게 꾸밈음을 밀어 올린 뒤 3음을 길게 부풀린다.
                    n = Put(b, n, 0, s * 0.3, third - 2, 0.5f);
                    n = Put(b, n, s * 0.3, s * 3.5, third, 0.8f);
                    break;
                case PhraseKind.Bounce:
                    // 점음표 리듬(길게-짧게)으로 통통 오른다.
                    n = Put(b, n, 0, s * 1.3, r, 0.75f);
                    n = Put(b, n, s * 1.5, s * 0.45, third, 0.6f);
                    n = Put(b, n, s * 2, s * 0.9, fifth, 0.75f);
                    n = Put(b, n, s * 3, s * 2, top, 0.8f);
                    break;
                case PhraseKind.Leap:
                    // 껑충: 근음에서 한 옥타브 위로 뛰어올랐다가 5음으로 사뿐히 내려앉는다.
                    n = Put(b, n, 0, s * 0.9, r, 0.7f);
                    n = Put(b, n, s, s * 1.4, top, 0.85f);
                    n = Put(b, n, s * 2.5, s * 0.45, top + Third(chord), 0.55f);
                    n = Put(b, n, s * 3, s * 2.5, fifth, 0.75f);
                    break;
                case PhraseKind.Turn:
                    // 돌기(턴): 근음을 윗이웃음(2음)과 이끎음(반음 아래)으로 감싸 한 바퀴 돈 뒤 3음으로 올라 머문다.
                    // 2음과 이끎음은 장조·단조 어느 화음에서도 어색하지 않은 꾸밈음이다.
                    n = Put(b, n, 0, s * 0.45, r + 2, 0.65f);
                    n = Put(b, n, s * 0.5, s * 0.45, r, 0.6f);
                    n = Put(b, n, s * 1, s * 0.45, r - 1, 0.55f);
                    n = Put(b, n, s * 1.5, s * 0.45, r, 0.65f);
                    n = Put(b, n, s * 2, s * 0.9, fifth, 0.7f);
                    n = Put(b, n, s * 3, s * 2.5, third, 0.75f);
                    break;
                case PhraseKind.Climb:
                    // 오르기: 화음 음을 8분음표로 차곡차곡 올라 맨 위 3음에서 길게 연다.
                    n = Put(b, n, 0, s * 0.9, r, 0.6f);
                    n = Put(b, n, s, s * 0.9, third, 0.65f);
                    n = Put(b, n, s * 2, s * 0.9, fifth, 0.7f);
                    n = Put(b, n, s * 3, s * 3, top + Third(chord), 0.8f);
                    break;
                case PhraseKind.Hush:
                    // 숨 고르기: 낮은 근음 하나를 두 박 넘게 길게 분다(가락 사이 쉼표 같은 긴 음).
                    n = Put(b, n, 0, s * 0.3, r - 12 + Fifth(chord), 0.4f);
                    n = Put(b, n, s * 0.3, s * 5, r - 12 + 12, 0.65f);
                    break;
                default:
                    // 떨기: 맨 위 화음 음과 온음 위를 16분음표로 오가다 위 음에 내려앉는다.
                    for (int i = 0; i < 6; i++) n = Put(b, n, i * s * 0.5, s * 0.45, i % 2 == 0 ? fifth : fifth + 2, i == 0 ? 0.75f : 0.55f);
                    n = Put(b, n, s * 3, s * 2, fifth, 0.7f);
                    break;
            }
            return n;
        }

        // ---- 하프: 화음을 펼치고 훑는다. 음이 길게 울리니 겹쳐 쌓이게 둔다. ----
        private static int Harp(PhraseKind kind, ChordSpan chord, int baseMidi, double s, PhraseNote[] b)
        {
            int r = chord.RootNear(baseMidi - 12);
            int[] tones = { r, r + Third(chord), r + Fifth(chord), r + 12, r + 12 + Third(chord), r + 12 + Fifth(chord), r + 24 };
            int n = 0;
            switch (kind)
            {
                case PhraseKind.Fall:
                    // 글리산도(줄을 훑어 내리기): 두 옥타브 위에서 16분음표보다 빠르게 쏟아져 내린다.
                    for (int i = 0; i < 7; i++) n = Put(b, n, i * s * 0.33, s * 4, tones[6 - i], 0.75f - i * 0.03f);
                    break;
                case PhraseKind.Swell:
                    // 화음을 아래에서 위로 굴려 한 번에 울린다(아르페지아토). 모든 음이 함께 남아 부풀어 오른다.
                    for (int i = 0; i < 5; i++) n = Put(b, n, i * 0.045, s * 6, tones[i], 0.55f + i * 0.05f);
                    break;
                case PhraseKind.Bounce:
                    // 펼침화음: 오르고 한 번 내려오는 8분음표.
                    int[] order = { 0, 1, 2, 3, 2, 4 };
                    for (int i = 0; i < order.Length; i++) n = Put(b, n, i * s * 0.75, s * 3, tones[order[i]], i == 0 ? 0.75f : 0.6f);
                    break;
                case PhraseKind.Leap:
                    // 낮은 근음 하나 뒤에 두 옥타브 위 화음을 한 번에 뜯는다(멀리 뛰는 소리).
                    n = Put(b, n, 0, s * 3, tones[0], 0.75f);
                    n = Put(b, n, s * 1.5, s * 4, tones[4], 0.6f);
                    n = Put(b, n, s * 1.5 + 0.03, s * 4, tones[5], 0.6f);
                    n = Put(b, n, s * 1.5 + 0.06, s * 4, tones[6], 0.65f);
                    break;
                case PhraseKind.Turn:
                    // 가운데 화음 음 셋을 오르내리며 맴돈다(3-5-3-1-3).
                    int[] turn = { 2, 3, 2, 1, 2 };
                    for (int i = 0; i < turn.Length; i++) n = Put(b, n, i * s * 0.75, s * 2.5, tones[turn[i]], i == 0 ? 0.7f : 0.58f);
                    break;
                case PhraseKind.Climb:
                    // 두 옥타브를 8분음표로 한 음씩 차곡차곡 올라간다.
                    for (int i = 0; i < 7; i++) n = Put(b, n, i * s * 0.6, s * 4, tones[i], 0.5f + i * 0.04f);
                    break;
                case PhraseKind.Hush:
                    // 낮은 근음과 5음만 길게 울려 숨을 고른다(하프 줄을 손바닥으로 덮듯 작게).
                    n = Put(b, n, 0, s * 7, tones[0], 0.55f);
                    n = Put(b, n, 0.05, s * 7, tones[2], 0.45f);
                    break;
                default:
                    // 트레몰로(떨기): 위쪽 두 화음 음을 빠르게 번갈아 뜯는다.
                    for (int i = 0; i < 8; i++) n = Put(b, n, i * s * 0.4, s * 1.5, i % 2 == 0 ? tones[4] : tones[5], 0.5f + (i % 2) * 0.08f);
                    break;
            }
            return n;
        }

        // ---- 북: 높이 대신 리듬. 낮은 북은 박을, 높은 북과 테는 엇박을 맡는다. ----
        private static int Drum(PhraseKind kind, double s, PhraseNote[] b)
        {
            int n = 0;
            switch (kind)
            {
                case PhraseKind.Fall:
                    // 채우기(필인): 테 → 높은 북 → 가운데 → 낮은 북으로 16분음표로 굴러 내려와 낮은 북에 힘을 준다.
                    int[] fill = { DrumSlap, DrumHigh, DrumHigh, DrumMid, DrumMid, DrumLow };
                    for (int i = 0; i < fill.Length; i++) n = Put(b, n, i * s * 0.5, s, fill[i], 0.55f + i * 0.05f);
                    n = Put(b, n, s * 3, s * 2, DrumLow, 0.9f);
                    break;
                case PhraseKind.Swell:
                    // 북 굴리기(롤): 가운데 북을 점점 세게 빠르게 치다 낮은 북으로 끝낸다.
                    for (int i = 0; i < 8; i++) n = Put(b, n, i * s * 0.25, s * 0.5, DrumMid, 0.3f + i * 0.06f);
                    n = Put(b, n, s * 2, s * 2, DrumLow, 0.9f);
                    break;
                case PhraseKind.Bounce:
                    // 둥-딱-둥둥-딱: 낮은 북이 박에, 높은 북이 뒷박에 오는 춤 리듬.
                    n = Put(b, n, 0, s, DrumLow, 0.85f);
                    n = Put(b, n, s * 1, s, DrumHigh, 0.6f);
                    n = Put(b, n, s * 1.5, s, DrumLow, 0.6f);
                    n = Put(b, n, s * 2, s, DrumLow, 0.75f);
                    n = Put(b, n, s * 3, s, DrumHigh, 0.75f);
                    n = Put(b, n, s * 3.5, s, DrumSlap, 0.5f);
                    break;
                case PhraseKind.Leap:
                    // 당김음 한 방: 박 앞에서 높은 북 두 번으로 밀고, 반 박 늦게 낮은 북을 크게 터뜨린다(춤추듯 뛰는 느낌).
                    n = Put(b, n, 0, s * 0.5, DrumHigh, 0.5f);
                    n = Put(b, n, s * 0.5, s * 0.5, DrumHigh, 0.6f);
                    n = Put(b, n, s * 1.5, s * 1.5, DrumLow, 0.95f);
                    n = Put(b, n, s * 3, s, DrumSlap, 0.55f);
                    break;
                case PhraseKind.Turn:
                    // 북 돌기: 낮은-가운데-높은-가운데를 8분음표로 돌아 다시 낮은 북으로(북으로 그리는 둥근 가락).
                    int[] turnDrums = { DrumLow, DrumMid, DrumHigh, DrumMid, DrumLow, DrumMid, DrumHigh };
                    for (int i = 0; i < turnDrums.Length; i++) n = Put(b, n, i * s * 0.5, s, turnDrums[i], i % 2 == 0 ? 0.7f : 0.5f);
                    break;
                case PhraseKind.Climb:
                    // 북 계단: 낮은 북에서 테까지 한 칸씩 올라가며 점점 세게(크레셴도).
                    int[] climbDrums = { DrumLow, DrumLow, DrumMid, DrumMid, DrumHigh, DrumHigh, DrumSlap };
                    for (int i = 0; i < climbDrums.Length; i++) n = Put(b, n, i * s * 0.5, s, climbDrums[i], 0.35f + i * 0.08f);
                    break;
                case PhraseKind.Hush:
                    // 숨 고르기: 낮은 북 한 번을 크게 울리고 두 박 비워 둔다(곡이 숨 쉬는 자리, 북도 쉬어야 음악이 된다).
                    n = Put(b, n, 0, s * 4, DrumLow, 0.8f);
                    n = Put(b, n, s * 3, s, DrumMid, 0.3f);
                    break;
                default:
                    // 장식음(플램) 떨기: 테와 높은 북을 16분음표로 주고받는다.
                    for (int i = 0; i < 8; i++) n = Put(b, n, i * s * 0.5, s * 0.5, i % 2 == 0 ? DrumSlap : DrumHigh, i % 4 == 0 ? 0.75f : 0.5f);
                    break;
            }
            return n;
        }

        private static int Put(PhraseNote[] b, int n, double offset, double length, int midi, float velocity)
        {
            if (n >= b.Length) return n;
            b[n] = new PhraseNote { Offset = offset, Length = length, Midi = midi, Velocity = velocity };
            return n + 1;
        }

        private static int Third(ChordSpan chord)
        {
            return chord.Intervals != null && chord.Intervals.Length > 1 ? chord.Intervals[1] : 4;
        }

        private static int Fifth(ChordSpan chord)
        {
            return chord.Intervals != null && chord.Intervals.Length > 2 ? chord.Intervals[2] : 7;
        }

        /// <summary>소리 파일이 있는 높이 안으로 옥타브를 옮긴다.</summary>
        public static int FitRange(int midi)
        {
            while (midi < NoteMin) midi += 12;
            while (midi > NoteMax) midi -= 12;
            return midi;
        }

        // ---------------- 박자별 화음표 ----------------

        /// <summary>
        /// "C:4 Am:4" 같은 화음 진행 글을 박마다 한 칸인 표로 바꾼다(한 바퀴 길이). 시작할 때 한 번 만들고,
        /// 놀이 중에는 ChordAt(table, beat)로 배열 칸만 읽는다(메모리 새로 안 씀).
        /// </summary>
        public static ChordSpan[] ChordsPerBeat(string chords)
        {
            var list = Notation.Progression(chords);
            if (list.Count == 0) throw new ArgumentException("화음 진행이 비었어요");
            var last = list[list.Count - 1];
            int beats = (int)Math.Ceiling(last.Beat + last.Length - 1e-9);
            var table = new ChordSpan[Math.Max(1, beats)];
            int k = 0;
            for (int i = 0; i < table.Length; i++)
            {
                while (k < list.Count - 1 && i >= list[k].Beat + list[k].Length - 1e-9) k++;
                table[i] = list[k];
            }
            return table;
        }

        /// <summary>박 위치(한 바퀴를 넘으면 되감는다)의 화음.</summary>
        public static ChordSpan ChordAt(ChordSpan[] table, double beat)
        {
            int n = table.Length;
            int i = (int)Math.Floor(beat) % n;
            if (i < 0) i += n;
            return table[i];
        }

        /// <summary>토막 시작을 가장 가까운 반 박에 맞춘다(박자에 맞게 들리도록). 반환: 맞춘 박 위치.</summary>
        public static double SnapToHalfBeat(double beat)
        {
            return Math.Round(beat * 2.0) / 2.0;
        }
    }
}
