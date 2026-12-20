// 역할: 꾸민 완성곡(빠르기 5단계·파트 음색)을 만든다. 원래 악보를 복사해 빠르기와 음색만 바꾸고, 갈래 소리 키에 꼬리표를 붙인다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 게임 안에서 갈래를 다시 그리는 BandStemVariants와 공연(BandConcert)이 부른다.
//       EditMode 테스트 BandScoreVariantTests.
// 왜: 사용자 결정 — 열린 곡은 빠르기(느리게·보통·빠르게)와 파트 악기 음색을 바꿀 수 있게. 미리 만든 갈래를 빠르게 트는 것
//     (재생 빠르기)으로는 음 높이까지 바뀌므로, 박만 바꾼 곡을 게임 안에서 새로 그린다. 파일을 늘리지 않아 용량도 그대로.
using System.Collections.Generic;
using BrambleSong.Logic.Sound;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>
    /// 공연 빠르기 5단계. 숫자는 저장(BandSongStyle.Tempo·BandRecord.Tempo)에 들어가므로 바꾸지 않고 끝에만 더한다. 0 = 보통(옛 저장 기본값).
    /// 3·4(더 빠르게 130%·아주 빠르게 150%)는 사용자 요청(12-17, "100%보다 더 올릴 수 있게")으로 더했다.
    /// 싱크: 빠르기를 바꾼 곡은 재생 속도를 올리는 게 아니라 그 빠르기로 갈래를 새로 그린다(BandScoreVariant.Make).
    ///       박 위치는 박 단위 그대로라 음 시각 = 박 × 60/BPM으로 연속 계산되어 곡이 길어도 박이 밀리지 않는다(BandTempoSyncTests).
    /// </summary>
    public static class BandTempo
    {
        public const int Normal = 0, Slow = 1, Fast = 2, Faster = 3, Fastest = 4;
        /// <summary>200% · 250% · 300%. 사용자 요청(12-20, "빠르기가 100퍼센트까지니까 300퍼까지 추가해줘")으로 끝에 더했다.</summary>
        public const int Double = 5, DoubleHalf = 6, Triple = 7;
        public const int Count = 8;
        /// <summary>화면에 놓는 순서(느리게 · 보통 · 빠르게 · 더 빠르게 / 아주 빠르게 · 200% · 250% · 300%). 앞 4개가 윗줄, 뒤 4개가 아랫줄.</summary>
        [NoAutoStaticsCleanup] // 바뀌지 않는 표
        public static readonly int[] DisplayOrder = { Slow, Normal, Fast, Faster, Fastest, Double, DoubleHalf, Triple };

        /// <summary>
        /// 곡 빠르기 배율. 느리게 0.85, 빠르게 1.15, 더 빠르게 1.3, 아주 빠르게 1.5, 그 위로 2 · 2.5 · 3.
        /// 2배가 넘으면 마스터 16분음표는 같은 길 최소 간격(BandChartLimits.MinSameLaneGap)에 걸려 몇 개가 깎인다.
        /// 고수용 선택지라 받아들인다(깎여도 악보 한계 검사를 지나므로 칠 수 없는 노트는 없다).
        /// 도전 "빠르게"(1.5배)와 겹쳐도 실제 빠르기는 MaxCombined(3배)를 넘지 않는다(CombinedScale).
        /// </summary>
        public static double Scale(int tempo)
        {
            switch (tempo)
            {
                case Slow: return 0.85;
                case Fast: return 1.15;
                case Faster: return 1.3;
                case Fastest: return 1.5;
                case Double: return 2.0;
                case DoubleHalf: return 2.5;
                case Triple: return 3.0;
                default: return 1.0;
            }
        }

        /// <summary>가장 빠른 배율(테스트·한계 계산용).</summary>
        public const double MaxScale = 3.0;

        /// <summary>곡 빠르기 × 도전 빠르기의 상한. 3배 곡에 "빠르게 도전"을 켜도 4.5배가 되지 않게 한다.</summary>
        public const double MaxCombined = 3.0;

        /// <summary>곡 빠르기와 도전 배율(BandModifiers.Tempo)을 곱한 실제 빠르기. MaxCombined를 넘지 않는다.</summary>
        public static double CombinedScale(int tempo, double modifierTempo)
        {
            double v = Scale(tempo) * modifierTempo;
            return v > MaxCombined ? MaxCombined : v;
        }

        public static int Clamp(int tempo) { return tempo >= 0 && tempo < Count ? tempo : Normal; }
    }

    /// <summary>파트마다 고를 수 있는 악기 음색. 0번은 늘 "곡 그대로"(곡을 쓴 음색).</summary>
    public static class BandTones
    {
        // 파트별 고를 음색(곡 그대로 다음부터). 라비 악기(피리·하프·북·전자)를 닮은 음색으로 골랐다.
        // 리듬(북 소리)·베이스는 곡 뼈대라 바꾸지 않는다.
        [NoAutoStaticsCleanup] // 바뀌지 않는 표
        private static readonly Voice[][] Options =
        {
            new Voice[0],                                                                    // 리듬
            new Voice[0],                                                                    // 베이스
            new[] { Voice.FolkHarp, Voice.EPiano, Voice.Pad, Voice.Strings },                // 화음: 하프 · 피아노 · 전자 패드 · 현악
            new[] { Voice.Flute, Voice.Ocarina, Voice.FolkHarp, Voice.SynthLead, Voice.Reed }, // 주선율: 피리 · 오카리나 · 하프 · 전자 · 리드
            new[] { Voice.Bell, Voice.MusicBox, Voice.Kalimba, Voice.Marimba },             // 반짝이: 종 · 오르골 · 칼림바 · 마림바
        };

        /// <summary>그 파트의 고를 수 있는 수(곡 그대로 포함). 1이면 바꿀 수 없다.</summary>
        public static int CountFor(BandPart part)
        {
            int i = (int)part;
            return i >= 0 && i < Options.Length ? Options[i].Length + 1 : 1;
        }

        /// <summary>tone(1부터)이 고르는 음색. 0이나 범위 밖이면 null(곡 그대로).</summary>
        public static Voice? VoiceOf(BandPart part, int tone)
        {
            int i = (int)part;
            if (tone <= 0 || i < 0 || i >= Options.Length || tone > Options[i].Length) return null;
            return Options[i][tone - 1];
        }
    }

    public static class BandScoreVariant
    {
        /// <summary>꾸밈이 없는지(곡 그대로 + 보통 빠르기). 그러면 미리 만든 갈래를 그대로 쓴다.</summary>
        public static bool IsPlain(int tempo, IList<int> tones)
        {
            if (BandTempo.Clamp(tempo) != BandTempo.Normal) return false;
            if (tones != null)
                for (int p = 0; p < tones.Count; p++)
                    if (BandTones.VoiceOf((BandPart)p, tones[p]).HasValue) return false;
            return true;
        }

        /// <summary>꾸민 곡의 이름표(같은 꾸밈이면 같은 글). 갈래 소리 키 꼬리와 다시 그릴지 판단에 쓴다.</summary>
        public static string Tag(int tempo, IList<int> tones)
        {
            var sb = new System.Text.StringBuilder("@t");
            sb.Append(BandTempo.Clamp(tempo));
            for (int p = 0; p < BandRules.PartCount; p++)
            {
                int t = tones != null && p < tones.Count && BandTones.VoiceOf((BandPart)p, tones[p]).HasValue ? tones[p] : 0;
                sb.Append(p == 0 ? ":" : ",").Append(t);
            }
            return sb.ToString();
        }

        /// <summary>
        /// 꾸민 곡을 만든다: 박 빠르기를 배율만큼, 음색을 고른 파트는 그 음색으로. 음 높이·박 위치(박 단위)는 그대로라
        /// 악보(BandScoreBook.ToNotes)와 화음 표는 원래 곡 것을 그대로 쓴다. 원래 악보는 건드리지 않는다(복사).
        /// </summary>
        public static BandScore Make(BandScore src, int tempo, IList<int> tones)
        {
            var song = new Song
            {
                Key = src.Song.Key, Bpm = src.Song.Bpm * BandTempo.Scale(BandTempo.Clamp(tempo)), LengthBeats = src.Song.LengthBeats,
                Loop = src.Song.Loop, RoomSize = src.Song.RoomSize, TargetRmsDb = src.Song.TargetRmsDb, TargetPeak = src.Song.TargetPeak,
            };
            var v = new BandScore { Id = src.Id, TitleKo = src.TitleKo, Song = song };
            v.Chords.AddRange(src.Chords);
            // 파트를 원래 곡과 같은 순서로 복사한다(음마다 흔들림 씨앗이 파트 순서를 따르므로 소리가 원곡과 같게).
            var owner = new Dictionary<Part, BandPart>();
            foreach (var kv in src.Parts) foreach (var p in kv.Value) owner[p] = kv.Key;
            foreach (var p in src.Song.Parts)
            {
                BandPart bp;
                bool known = owner.TryGetValue(p, out bp);
                var voice = known && tones != null && (int)bp < tones.Count ? BandTones.VoiceOf(bp, tones[(int)bp]) : null;
                var copy = song.NewPart(voice ?? p.Voice, p.Gain, p.Pan, p.Reverb);
                copy.Humanize = p.Humanize;
                copy.Notes.AddRange(p.Notes);
                if (!known) continue;
                List<Part> list;
                if (!v.Parts.TryGetValue(bp, out list)) v.Parts[bp] = list = new List<Part>();
                list.Add(copy);
            }
            string tag = Tag(tempo, tones);
            v.StemKeys = new string[src.StemKeys.Length];
            for (int i = 0; i < src.StemKeys.Length; i++) v.StemKeys[i] = src.StemKeys[i] + tag;
            return v;
        }

        /// <summary>꾸민 곡의 갈래 다섯(BandPart 번호 순)을 그린다. 무거운 계산이라 게임에서는 일 스레드에서 부른다.
        /// maxThreads: 동시에 그릴 갈래 수(게임은 2 — 메모리, 미리듣기 도구는 CPU 수).</summary>
        public static RenderedSound[] RenderStems(BandScore variant, int maxThreads)
        {
            var keeps = new System.Predicate<Part>[BandScoreBook.StemParts.Length];
            for (int i = 0; i < keeps.Length; i++)
            {
                List<Part> mine;
                variant.Parts.TryGetValue((BandPart)i, out mine);
                keeps[i] = p => mine != null && mine.Contains(p);
            }
            return Mixer.RenderStems(variant.Song, keeps, maxThreads);
        }
    }
}
