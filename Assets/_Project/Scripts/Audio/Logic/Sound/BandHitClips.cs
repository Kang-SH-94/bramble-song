// 역할: 노래에 맞춘 타격음(BandHitVoice)이 쓰는 소리 목록. 북 묶음·탬버린·음이 있는 악기의 소리 키와 녹음 파일 이름을 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). SfxBook이 이 목록대로 소리를 만들고, BandHitVoice가 키를 고른다.
// 왜: 음이 있는 악기는 반음마다 녹음을 두면 용량이 세 배라, 세 반음마다 하나만 두고 가까운 녹음의 높이를 살짝 옮겨 쓴다.
using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic.Sound
{
    /// <summary>타격음으로 쓰는 음이 있는 악기.</summary>
    public enum BandHitTone { None = 0, EPiano = 1, Guitar = 2, Bell = 3 }

    public static class BandHitClips
    {
        /// <summary>표 글자 A가 뜻하는 음(MIDI 57 = 라).</summary>
        public const int LowestNote = 57;
        /// <summary>표에 쓰는 가장 높은 음.</summary>
        public const int HighestNote = 79;
        private const int NotesPerClip = 3;
        private const int ClipsPerTone = 8;
        private const string Prefix = "band.hit.";

        /// <summary>북 소리 이름(파일 이름 = 이름.pcm, 키 = band.hit.이름).</summary>
        [NoAutoStaticsCleanup] // 바뀌지 않는 표
        public static readonly string[] Drums =
        {
            "jazzkick", "jazzsnare", "powerkick", "powersnare", "brushkick", "brushsnare", "standardkick", "standardsnare",
            "electrokick", "electrosnare", "tambourine",
        };

        [NoAutoStaticsCleanup] // 바뀌지 않는 표
        private static readonly string[] toneNames = { null, "epiano", "guitar", "bell" };

        // [악기][녹음 번호] = 소리 키. 노트를 칠 때마다 글자를 잇지 않게 한 번만 만든다.
        [NoAutoStaticsCleanup] // 바뀌지 않는 표
        private static readonly string[][] toneKeys = BuildToneKeys();

        public static string DrumKey(string name) { return Prefix + name; }

        /// <summary>낼 음(semitone = LowestNote에서 몇 반음 위)에 가장 가까운 녹음의 키와 높이 배율.</summary>
        public static string ToneKey(BandHitTone tone, int semitone, out float pitch)
        {
            int clip = Math.Max(0, Math.Min(ClipsPerTone - 1, (semitone + 1) / NotesPerClip));
            pitch = (float)Math.Pow(2.0, (semitone - clip * NotesPerClip) / 12.0);
            return toneKeys[(int)tone][clip];
        }

        public static void CollectToneKeys(BandHitTone tone, ICollection<string> keys)
        {
            foreach (var key in toneKeys[(int)tone]) keys.Add(key);
        }

        /// <summary>만들 소리의 이름 모두(북과 음). 녹음 파일 이름이기도 하다.</summary>
        public static IEnumerable<string> Names()
        {
            foreach (var d in Drums) yield return d;
            for (int t = 1; t < toneNames.Length; t++)
                for (int i = 0; i < ClipsPerTone; i++) yield return ToneName(t, i);
        }

        /// <summary>녹음이 없을 때 코드로 대신 그릴 음 높이(Hz). 북이면 0.</summary>
        public static double FallbackHz(string name)
        {
            int cut = name.IndexOf('_');
            if (cut < 0) return 0;
            return 440.0 * Math.Pow(2.0, (int.Parse(name.Substring(cut + 1)) - 69) / 12.0);
        }

        public static string KeyOf(string name) { return Prefix + name.Replace('_', '.'); }

        // 종은 노래보다 한 옥타브 위에서 울린다(같은 높이면 하프 노래에 묻혀 안 들렸다).
        private static string ToneName(int tone, int clip)
        {
            int octave = tone == (int)BandHitTone.Bell ? 12 : 0;
            return toneNames[tone] + "_" + (LowestNote + octave + clip * NotesPerClip);
        }

        private static string[][] BuildToneKeys()
        {
            var keys = new string[toneNames.Length][];
            keys[0] = new string[0];
            for (int t = 1; t < keys.Length; t++)
            {
                keys[t] = new string[ClipsPerTone];
                for (int i = 0; i < ClipsPerTone; i++) keys[t][i] = KeyOf(ToneName(t, i));
            }
            return keys;
        }
    }
}
