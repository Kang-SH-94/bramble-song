// 역할: 달래기 소리(CalmSound)를 소리 스레드의 AudioService에 잇는다. 악기 음은 악보의 LanePitches로,
//       준비 박은 ScheduleCountIn으로, 바퀴마다 반주는 ScheduleCalmLoop로 예약한다.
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

        public void ScheduleLoop(string speciesId, LoopEvent loop, double dspTime)
        {
            var chart = loop.Chart;
            if (chart.IsCountIn)
            {
                AudioService.ScheduleCountIn(chart.Bpm, dspTime, chart.LoopBeats);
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
