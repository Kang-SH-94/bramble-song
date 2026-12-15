// 역할: 달래기 소리(CalmSound)를 소리 스레드의 AudioService에 잇는다. 악기 음은 악보의 LanePitches로,
//       준비 박은 그 곡의 짧은 도입(CalmCueBook.Intro, 화음이 없으면 박 소리)으로, 바퀴마다 반주는 ScheduleCalmLoop로 예약한다.
// 붙이는 곳: 없음. Play를 누르면 스스로 꽂힌다 (RuntimeInitializeOnLoadMethod).
using BrambleSong.Audio;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class AudioCalmBackend : ICalmSoundBackend
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            CalmSound.Backend = new AudioCalmBackend();
        }

        public void PlayNote(Instrument instrument, string speciesId, Mood mood, int note, double octave)
        {
            var song = CalmSongBook.Get(speciesId, mood);
            if (song == null || song.LanePitches == null || song.LanePitches.Length == 0) return;
            int lane = Mathf.Clamp(note, 0, song.LanePitches.Length - 1);
            AudioService.PlayNote(instrument, song.LanePitches[lane]);
        }

        // 도입 소리를 채울 칸. 달래기 시작 때 한 번 쓰고 계속 다시 쓴다.
        private readonly CueNote[] cues = new CueNote[CalmCueBook.MaxCues];

        public void ScheduleLoop(string speciesId, LoopEvent loop, double dspTime)
        {
            var chart = loop.Chart;
            if (chart.IsCountIn)
            {
                // 딱딱 박 소리 대신 그 라비 곡의 첫 화음으로 박을 세어 곡이 처음부터 이어지게 한다(사용자 요청).
                // 화음표는 달래기 시작 때 한 번만 만든다(매 프레임 아님).
                var theme = chart.Song ?? CalmSongBook.Get(speciesId, chart.Mood);
                if (theme != null && !string.IsNullOrEmpty(theme.Chords))
                {
                    int n = CalmCueBook.Intro(PhraseBook.ChordsPerBeat(theme.Chords), chart.LoopBeats, 60.0 / chart.Bpm, cues);
                    AudioService.ScheduleCues(cues, n, dspTime);
                }
                else AudioService.ScheduleCountIn(chart.Bpm, dspTime, chart.LoopBeats);
                return;
            }
            var song = chart.Song ?? CalmSongBook.Get(speciesId, chart.Mood);
            if (song != null) AudioService.ScheduleCalmLoop(song, dspTime);
        }

        public void StopMusic()
        {
            AudioService.StopCalm();
        }

        public void PlaySfx(string key)
        {
            AudioService.PlaySfx(key);
        }
    }
}
