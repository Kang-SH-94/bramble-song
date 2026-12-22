// 역할: 이미 있는 완성곡에 "숨 고르기 4마디 → 절정 8마디"를 끼워 넣어 마을 축제만큼 길게 하는 도구. BandScoreBook의 나머지 조각.
// 붙이는 곳: 없음 (엔진 없는 작곡 데이터). 곡 함수(ForestRun 등)가 맨 끝에서 부른다.
// 왜: 짧은 곡(58~73초)은 단순히 되풀이하지 않고 새 가락으로 끝에서 한 번 크게 터져야 한다(사용자 12-22 "뽕맛").
//     반주는 그 곡이 앞에서 쓴 같은 화음 마디를 빌려 와 곡의 성격(행진, 펑크, 민요)을 지키고, 그 위에 합창·현악·북을 더한다.
using System;
using System.Collections.Generic;
using BrambleSong.Logic.Sound;

namespace BrambleSong.Logic
{
    public static partial class BandScoreBook
    {
        /// <summary>끼워 넣는 길이(박): 숨 4마디 + 절정 8마디.</summary>
        private const int ClimaxBreak = 16, ClimaxTop = 32;

        /// <summary>
        /// at 박 자리에 숨 고르기와 절정을 끼워 넣고, 그 뒤(마무리·끝 화음)는 뒤로 민다.
        /// 절정 화음은 at 앞에 이미 나온 마디 꼴만 쓸 수 있다(반주를 빌려 오기 때문). 없으면 바로 오류를 내 테스트가 잡는다.
        /// kit = true면 드럼 세트(작은북·하이햇·크래시)로 신나게, false면 테 북으로 부드럽게.
        /// </summary>
        private static BandScore AddClimax(BandScore sc, double at, string breakChords, string breakMelody, string topChords, string topMelody, bool kit)
        {
            double top = at + ClimaxBreak, until = top + ClimaxTop, shift = until - at;
            foreach (var list in sc.Parts.Values)
                foreach (var p in list) ShiftNotes(p, at, shift);
            for (int i = 0; i < sc.Chords.Count; i++)
                if (sc.Chords[i].Beat >= at - 1e-6) sc.Chords[i] = Moved(sc.Chords[i], shift);
            sc.Song.LengthBeats += shift;

            var breakList = Notation.Progression(breakChords, at);
            var topList = Notation.Progression(topChords, top);
            var before = sc.Chords.FindAll(c => c.Beat < at - 1e-6);

            // 반주 빌리기: 절정의 마디마다, 앞에서 같은 화음을 친 가장 가까운 마디의 베이스·화음을 옮겨 온다. 북은 바로 앞 여덟 마디 그대로.
            var borrowed = new List<Part>();
            foreach (var part in new[] { BandPart.Bass, BandPart.Harmony, BandPart.Rhythm }) borrowed.AddRange(sc.Parts[part]);
            int rhythmFrom = sc.Parts[BandPart.Bass].Count + sc.Parts[BandPart.Harmony].Count;
            for (int bar = 0; bar < ClimaxTop / 4; bar++)
            {
                double to = top + bar * 4;
                double from = SameChordBar(before, topList, to, at);
                for (int k = 0; k < borrowed.Count; k++) CopyBar(borrowed[k], k >= rhythmFrom ? at - ClimaxTop + bar * 4 : from, to);
            }

            var mel = sc.Parts[BandPart.Melody][0];
            Notation.Melody(mel, at, breakMelody, 0.64f);
            Notation.Melody(mel, top, topMelody, 0.88f);

            // 숨: 패드와 긴 베이스만. 마지막 한 박은 모두 멈춘다 → 절정이 터진다.
            var pad = sc.Add(BandPart.Harmony, Voice.Pad, 0.24f, -0.1f, 0.4f);
            var strings = sc.Add(BandPart.Harmony, Voice.Strings, 0.24f, 0.1f, 0.4f);
            var spark = sc.Parts[BandPart.Sparkle][0];
            var bass = sc.Parts[BandPart.Bass][0];
            foreach (var c in breakList)
            {
                double len = Math.Min(c.Length, top - 1 - c.Beat);
                foreach (var m in c.Voicing(57)) pad.Add(c.Beat, len - 0.05, m, 0.55f);
                bass.Add(c.Beat, len - 0.1, c.RootNear(36), 0.6f);
                for (int i = 1; i < len - 1e-6; i++) spark.Add(c.Beat + i, 0.8, c.Voicing(72)[i % 3], 0.36f);
            }
            LiftRoll(sc.Add(BandPart.Rhythm, kit ? Voice.Snare : Voice.FrameDrum, kit ? 0.6f : 0.55f, 0f, 0.2f), top - 4);

            // 절정: 한 옥타브 아래 합창 + 넓은 현악 + 두 마디마다 쓸어 올리는 반짝이.
            foreach (var c in topList) foreach (var m in c.Voicing(60)) strings.Add(c.Beat, c.Length - 0.05, m, 0.4f);
            Unison(sc.Add(BandPart.Harmony, Voice.Strings, 0.3f, -0.05f, 0.4f), mel, top, until, 0.5f);
            for (int bar = 0; bar < ClimaxTop / 4; bar += 2) Gust(spark, ChordAt(topList, top + bar * 4), top + bar * 4, 0.42f);

            if (kit) ClimaxKit(sc, top, until);
            else
            {
                var frame = sc.Add(BandPart.Rhythm, Voice.FrameDrum, 0.5f, -0.1f, 0.25f);
                for (double b = top; b < until; b += 4) { frame.Add(b, 0.6, 43, b == top ? 0.85f : 0.62f); frame.Add(b + 2.5, 0.4, 47, 0.42f); }
                sc.Add(BandPart.Rhythm, Voice.Crash, 0.3f, 0.2f, 0.35f).Add(top, 1, 60, 0.6f);
            }

            sc.Chords.AddRange(breakList);
            sc.Chords.AddRange(topList);
            sc.Chords.Sort((x, y) => x.Beat.CompareTo(y.Beat)); // ChordAt이 앞에서부터 차례로 찾는다
            return sc;
        }

        /// <summary>절정에 얹는 드럼 세트: 작은북 2·4박, 뒷박을 여는 하이햇, 네 마디마다 크래시, 끝 마디 채움.</summary>
        private static void ClimaxKit(BandScore sc, double from, double until)
        {
            var snare = sc.Add(BandPart.Rhythm, Voice.Snare, 0.7f, 0.05f, 0.16f);
            var hat = sc.Add(BandPart.Rhythm, Voice.HiHat, 0.55f, 0.3f, 0.05f);
            var crash = sc.Add(BandPart.Rhythm, Voice.Crash, 0.45f, -0.25f, 0.2f);
            crash.Add(from, 1, 60, 0.9f);
            crash.Add(from + 16, 1, 60, 0.7f);
            for (double b0 = from; b0 < until; b0 += 4)
            {
                for (int k = 0; k < 4; k++) hat.Add(b0 + k + 0.5, 0.1, 46, 0.6f);
                snare.Add(b0 + 1, 0.3, 60, 0.85f);
                if (b0 + 4 < until) { snare.Add(b0 + 3, 0.3, 60, 0.88f); continue; }
                for (int k = 0; k < 4; k++) snare.Add(b0 + 3 + k * 0.25, 0.15, 60, 0.6f + 0.08f * k);
            }
            crash.Add(until, 1, 60, 0.75f);
        }

        private static void ShiftNotes(Part p, double at, double shift)
        {
            for (int i = 0; i < p.Notes.Count; i++)
            {
                var n = p.Notes[i];
                if (n.Beat < at - 1e-6) continue;
                n.Beat += shift;
                p.Notes[i] = n;
            }
        }

        private static ChordSpan Moved(ChordSpan c, double shift)
        {
            c.Beat += shift;
            return c;
        }

        private static void CopyBar(Part p, double from, double to)
        {
            int count = p.Notes.Count; // 복사하며 늘어나므로 처음 개수까지만 본다
            for (int i = 0; i < count; i++)
            {
                var n = p.Notes[i];
                if (n.Beat >= from - 1e-6 && n.Beat < from + 4 - 1e-6) p.Add(n.Beat - from + to, n.Length, n.Midi, n.Velocity);
            }
        }

        /// <summary>to 마디와 화음이 똑같은 앞쪽 마디(가장 가까운 것부터).</summary>
        private static double SameChordBar(List<ChordSpan> before, List<ChordSpan> top, double to, double at)
        {
            for (double b = at - 4; b >= 0; b -= 4)
                if (ChordAt(before, b).Name == ChordAt(top, to).Name && ChordAt(before, b + 2).Name == ChordAt(top, to + 2).Name) return b;
            throw new ArgumentException("절정 화음과 같은 마디가 앞에 없다: " + ChordAt(top, to).Name);
        }
    }
}
