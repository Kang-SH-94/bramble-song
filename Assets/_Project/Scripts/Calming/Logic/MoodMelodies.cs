// 역할: 기분마다 정해진 악보(빠르기, 박자 위치, 음)와 배경 음악 빠르기.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드).
// 리듬게임 참고(docs/design-references.md): 음표는 배경 음악의 박자 격자 위에 놓고, 8분음표와 쉼표로 기분마다 다른 리듬을 만든다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public struct ChartNote
    {
        /// <summary>악보 시작에서 몇 박째인지(0, 0.5, 1 ...).</summary>
        public double Beat;
        /// <summary>0 도, 1 레, 2 미, 3 솔 (키 1~4).</summary>
        public int Note;

        public ChartNote(double beat, int note)
        {
            Beat = beat;
            Note = note;
        }
    }

    public sealed class MoodChart
    {
        public Mood Mood;
        public double Bpm;
        /// <summary>한 바퀴 길이(박). 두 마디 = 8박.</summary>
        public int LoopBeats = 8;
        public ChartNote[] Notes;
        /// <summary>이 악보를 만든 곡(소리 스레드의 CalmChart). 기본 악보면 null.</summary>
        public CalmChart Song;
        /// <summary>준비 박(음 없이 박자만).</summary>
        public bool IsCountIn;

        public double SecondsPerBeat { get { return 60.0 / Bpm; } }
        public double LoopSeconds { get { return LoopBeats * SecondsPerBeat; } }
    }

    public static class MoodMelodies
    {
        /// <summary>박자를 세어 주는 준비 박 수(한 마디).</summary>
        public const int CountInBeats = 4;

        /// <summary>
        /// 불안: 느린 자장가(4분음표, 마디 끝은 쉼표). 궁금: 통통 튀는 8분음표. 화남: 당김음과 빠른 두드림.
        /// 음 번호는 종마다 높낮이를 돌린다(ForSpecies).
        /// </summary>
        private static MoodChart BaseChart(Mood mood)
        {
            switch (mood)
            {
                case Mood.Anxious:
                    return new MoodChart
                    {
                        Mood = mood, Bpm = 60,
                        Notes = N(0, 2, 1, 0, 2, 1, 4, 2, 5, 1, 6, 0),
                    };
                case Mood.Curious:
                    return new MoodChart
                    {
                        Mood = mood, Bpm = 84,
                        Notes = N(0, 0, 1, 2, 1.5, 3, 2, 2, 3, 1, 4, 2, 5, 3, 5.5, 3, 6, 2),
                    };
                default:
                    return new MoodChart
                    {
                        Mood = mood, Bpm = 96,
                        Notes = N(0, 0, 0.5, 0, 1, 3, 2, 0, 2.5, 2, 3, 3, 4, 0, 4.5, 0, 5, 3, 6, 1, 7, 3),
                    };
            }
        }

        /// <summary>
        /// 종에 맞춘 악보. 리듬은 기분이 정하고, 음 높이는 종 Id 글자 코드 합으로 돌린다.
        /// 같은 종은 늘 같은 악보라 외울 수 있다.
        /// </summary>
        public static MoodChart ForSpecies(string speciesId, Mood mood)
        {
            // 소리 스레드의 악보(CalmSongBook)가 있으면 그걸 쓴다: 반주와 같은 데이터라 박자가 어긋나지 않는다.
            if (speciesId != null && CalmSongBook.Has(speciesId, mood)) return FromSong(CalmSongBook.Get(speciesId, mood), mood);
            if (speciesId != null && MonsterCatalog.Get(speciesId) != null)
            {
                // 그 기분 악보가 없는 종(예: 사나운 괴물의 불안)은 그 종의 다른 악보로.
                var song = CalmSongBook.Get(speciesId, mood);
                if (song != null && song.SpeciesId == speciesId) return FromSong(song, mood);
            }
            return Fallback(speciesId ?? "", mood);
        }

        /// <summary>CalmChart(8분음표 칸 배열)를 판정용 악보로 바꾼다. 칸 i의 박 = i / StepsPerBeat.</summary>
        public static MoodChart FromSong(CalmChart song, Mood mood)
        {
            var notes = new List<ChartNote>();
            for (int i = 0; i < song.Steps.Length; i++)
            {
                if (song.Steps[i] >= 0) notes.Add(new ChartNote((double)i / song.StepsPerBeat, song.Steps[i]));
            }
            return new MoodChart
            {
                Mood = mood,
                Bpm = song.Bpm,
                LoopBeats = (int)Math.Round(song.LoopBeats),
                Notes = notes.ToArray(),
                Song = song,
            };
        }

        /// <summary>악보가 없을 때 쓰는 기본 악보(리듬은 기분, 음 높이는 종 Id로 돌림).</summary>
        public static MoodChart Fallback(string speciesId, Mood mood)
        {
            var chart = BaseChart(mood);
            int sum = 0;
            foreach (char c in speciesId) sum += c;
            int shift = sum % 4;
            for (int i = 0; i < chart.Notes.Length; i++) chart.Notes[i].Note = (chart.Notes[i].Note + shift) % 4;
            return chart;
        }

        /// <summary>불안한 괴물에게는 한 옥타브 낮게 연주한다(소리 높이 배수).</summary>
        public static double Octave(Mood mood)
        {
            return mood == Mood.Anxious ? 0.5 : 1.0;
        }

        private static ChartNote[] N(params double[] beatNote)
        {
            var list = new List<ChartNote>();
            for (int i = 0; i + 1 < beatNote.Length; i += 2) list.Add(new ChartNote(beatNote[i], (int)beatNote[i + 1]));
            return list.ToArray();
        }
    }
}
