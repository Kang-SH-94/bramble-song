// 역할: 숨은 라비 부르기(한 키를 누르고 있기)의 숫자와 스위치. 부르는 거리, 라비마다의 조심성, 부름 곡, 좋아하는 소리.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). CallSession(진행)·CallRoutePlanner(오는 길)·HabitatCall(화면)이 읽는다.
// 왜: 예전 부르기는 아무 키나 세 토막 이어 누르면 끝나 무엇에 반응했는지 알 수 없었다(12-25 사용자·친구 소감).
//     이제 불면 다가오고, 멈추면 손을 떼는 놀이다. 네 키는 테이밍에서만 쓴다.
using System;

namespace BrambleSong.Logic
{
    /// <summary>라비 한 마리의 조심성. 시간은 초, Speed는 부는 동안 1초에 차는 양(1이면 다 옴).</summary>
    public struct CallTemper
    {
        public double RestMin, RestMax, LookMin, LookMax, Speed;
        /// <summary>성질 급한 라비가 다른 가락을 참아 주는 시간(초).</summary>
        public double Patience;
    }

    /// <summary>부름 곡 하나와 그 효과.</summary>
    public sealed class CallSong
    {
        public string Id;
        /// <summary>번역표 키(화면에 보이는 가락 이름).</summary>
        public string NameKey;
        /// <summary>효과를 쉬운 말로 적은 번역표 키. 가락을 고를 때 한 줄로 보여 준다. 효과가 없는 가락이면 null.</summary>
        public string EffectKey;
        /// <summary>소리 키(되풀이 곡).</summary>
        public string SoundKey;
        /// <summary>되풀이 곡 한 바퀴의 박 수. 목동이 이 박에 맞춰 몸을 움직인다(곡 자리 비율 × 박 수). 몸을 네 박마다 흔들므로 4의 배수.</summary>
        public int LoopBeats;
        /// <summary>다가오는 빠르기 배율.</summary>
        public double Speed = 1;
        /// <summary>편안하게 듣는 시간 배율(클수록 덜 자주 멈춘다).</summary>
        public double Rest = 1;
        /// <summary>느낌표가 뜬 순간부터 놀라기까지의 시간(초). 이 안에 손을 떼야 한다.</summary>
        public double Grace = CallRules.GraceSeconds;
    }

    public static class CallRules
    {
        /// <summary>기능 스위치(작업 규칙 9번): 끄면 가락 토막을 이어 부는 옛 부르기로 돌아간다.</summary>
        public static readonly bool Enabled = true;
        /// <summary>곡마다 효과를 조금씩 다르게 할지. 끄면 곡은 소리만 다르다.</summary>
        public static readonly bool SongEffectsEnabled = true;

        /// <summary>부름이 들리는 거리(타일). 덤불 둘을 거쳐 오는 모습이 보이려면 예전 3.6으로는 짧다.</summary>
        public const double Range = 9;
        /// <summary>
        /// 기능 스위치(작업 규칙 9번): 악기를 다듬으면 부름이 더 멀리 들린다. 끄면 다듬기도 공방에서 사라진다(BuildingRules.RefineOpen).
        /// 왜: 테이밍을 4키로 고정하면서 다듬어도 얻는 것이 없어졌다(사용자 결정 12-26). 테이밍의 어려움은 건드리지 않는 이점이다.
        /// </summary>
        public static readonly bool RangeGrowsWithRefine = true;
        // 악기 단계(1~3)마다 부르는 거리(타일). 화면 가운데서 옆 끝까지가 15칸쯤이라, 동료 도움(+1.2)까지 더해도
        // 범위 원의 양옆이 화면 안에 보이는 13을 끝으로 둔다(위아래는 9칸일 때도 화면을 조금 넘는다).
        private static readonly double[] RangeByGrade = { Range, 11, 13 };

        /// <summary>그 악기 단계로 불 때 부름이 들리는 거리(타일). 동료 능력은 AbilityRules.HearRange가 더한다.</summary>
        public static double RangeFor(int grade)
        {
            return RangeGrowsWithRefine ? RangeByGrade[Math.Max(1, Math.Min(RangeByGrade.Length, grade)) - 1] : Range;
        }

        /// <summary>늘 이만큼 옮겨 온다. 어디서 불어도 부는 양이 같게 하려는 것이다.</summary>
        public const int Moves = 3;
        /// <summary>불기 시작하고 이만큼은 귀만 기울인다. 연타로는 다가오지 않는다.</summary>
        public const double WarmUpSeconds = 0.45;
        /// <summary>
        /// 느낌표가 뜬 순간부터 놀라기까지 모두 합친 시간(초). 부르기의 어려움은 이 숫자 하나로 정한다.
        /// 왜: 예전에는 0.5초를 봐준 뒤에야 놀람이 차기 시작해 실제로는 1.8초였고, 표시도 늦게 떠서 너무 쉬웠다(사용자 지적 12-26).
        /// 사람이 보고 떼는 데 0.3초쯤 걸리니 0.35초 아래로는 내리지 않는다.
        /// </summary>
        public const double GraceSeconds = 0.5;
        /// <summary>첫 라비를 길들이기 전에는 배우는 중이라 넉넉히 준다(초).</summary>
        public const double LearningGraceSeconds = 1.0;
        /// <summary>밤 가락이 늘려 주는 시간(초).</summary>
        public const double NightGraceSeconds = 0.9;
        /// <summary>놀람 막대의 가득 참(처음 자리로 돌아감)과, 편안할 때 1초에 가라앉는 양.</summary>
        public const double AlarmCalmPerSecond = 22, AlarmMax = 100;
        /// <summary>한 번 옮겨 오는 시간. 몸이 보이는 구간(길·동굴 바닥)이 있으면 조금 길다.</summary>
        public const double MoveSeconds = 0.75, SeenMoveSeconds = 0.85, FleeSeconds = 0.9;
        /// <summary>좋아하는 소리(나무·전자·신시사이저)가 아닐 때 다가오는 빠르기 배율. 나오기는 한다.</summary>
        public const double OtherSoundSpeed = 0.75;
        /// <summary>메아리 방울: 편안하게 듣는 시간이 이만큼 길어진다.</summary>
        public const double EchoBellRest = 1.35;

        /// <summary>등급이 높을수록 자주 멈추고 오래 살피고 천천히 온다.</summary>
        public static CallTemper TemperOf(int grade)
        {
            double t = Math.Max(0, Math.Min(1, (grade - 1) / 5.0));
            return new CallTemper
            {
                RestMin = 2.6 - 1.2 * t, RestMax = 4.2 - 1.6 * t,
                LookMin = 0.9 + 0.2 * t, LookMax = 1.3 + 0.6 * t,
                Speed = 0.16 - 0.03 * t,
                Patience = CallTraitRules.HastyPatience + CallTraitRules.HastyPatiencePerGrade * Math.Max(0, grade - CallTraitRules.MinGrade),
            };
        }

        /// <summary>그 종이 좋아하는 소리(InstrumentVersionRules 번호). 전기 라비는 전자, 별라비는 신시사이저, 나머지는 나무.</summary>
        public static int LikedVersion(MonsterSpec spec)
        {
            switch (spec.Element)
            {
                case LabiElement.Electric: return InstrumentVersionRules.Electric;
                case LabiElement.Star: return InstrumentVersionRules.Synth;
                default: return InstrumentVersionRules.Wood;
            }
        }

        /// <summary>
        /// 그 소리가 아니면 아예 안 나오는지. 지금 있는 라비는 모두 아니다(공방을 올리기 전에도 만날 수 있어야 한다, 사용자 결정).
        /// 전자·신시사이저 전용 새 라비가 생기면 여기에 적는다.
        /// </summary>
        public static bool NeedsVersion(MonsterSpec spec) { return false; }

        public static bool Hears(MonsterSpec spec, Instrument instrument, int version)
        {
            return spec.LikedInstrument == instrument && (!NeedsVersion(spec) || LikedVersion(spec) == version);
        }

        public static double SoundSpeed(MonsterSpec spec, int version) { return LikedVersion(spec) == version ? 1 : OtherSoundSpeed; }

        /// <summary>
        /// 부름 곡 표. 수노 부름 곡이 나오면 여기에 줄을 더한다(코드로 만든 곡은 넣지 않는다).
        /// 나무 피리와 나무 하프는 자기 가락 셋이 있고, 아직 가락이 없는 소리는 녹음곡 "마을 축제" 되풀이판을 쓴다
        /// (전자 피리를 들었는데 나무 피리 소리가 나면 이상해서 나무 가락을 같이 쓰지 않는다).
        /// </summary>
        public static CallSong[] SongsFor(Instrument instrument, int version)
        {
            if (version != InstrumentVersionRules.Wood) return AnyInstrument;
            return instrument == Instrument.Flute ? WoodFlute : instrument == Instrument.Harp ? WoodHarp : AnyInstrument;
        }

        // 빠르기·쉬는 때·봐주는 시간을 하나씩만 두드러지게 둔다: 그래야 한 줄 설명(EffectKey)이 그대로 맞는다.
        private static readonly CallSong[] WoodFlute =
        {
            new CallSong { Id = "flute_warm", NameKey = "call.song.flute_warm", EffectKey = "call.effect.flute_warm", SoundKey = Sound.SoundKeys.CallFluteWarm, LoopBeats = 64, Speed = 0.75, Rest = 1.7 },
            new CallSong { Id = "flute_bouncy", NameKey = "call.song.flute_bouncy", EffectKey = "call.effect.flute_bouncy", SoundKey = Sound.SoundKeys.CallFluteBouncy, LoopBeats = 60, Speed = 1.5, Rest = 0.75 },
            new CallSong { Id = "flute_night", NameKey = "call.song.flute_night", EffectKey = "call.effect.flute_night", SoundKey = Sound.SoundKeys.CallFluteNight, LoopBeats = 60, Grace = NightGraceSeconds },
        };

        // 이름과 효과는 피리와 같게 둔다: 악기를 바꿔도 "포근한 가락은 덜 멈춘다"를 다시 배우지 않는다.
        private static readonly CallSong[] WoodHarp =
        {
            new CallSong { Id = "harp_warm", NameKey = "call.song.flute_warm", EffectKey = "call.effect.flute_warm", SoundKey = Sound.SoundKeys.CallHarpWarm, LoopBeats = 28, Speed = 0.75, Rest = 1.7 },
            new CallSong { Id = "harp_bouncy", NameKey = "call.song.flute_bouncy", EffectKey = "call.effect.flute_bouncy", SoundKey = Sound.SoundKeys.CallHarpBouncy, LoopBeats = 32, Speed = 1.5, Rest = 0.75 },
            new CallSong { Id = "harp_night", NameKey = "call.song.flute_night", EffectKey = "call.effect.flute_night", SoundKey = Sound.SoundKeys.CallHarpNight, LoopBeats = 32, Grace = NightGraceSeconds },
        };

        /// <summary>부름 가락 전용 녹음(소리 키, SongRecordings 파일). SoundBank가 등록한다.</summary>
        public static readonly string[,] Recordings =
        {
            { Sound.SoundKeys.CallFluteWarm, "call_flute_warm.ogg" },
            { Sound.SoundKeys.CallFluteBouncy, "call_flute_bouncy.ogg" },
            { Sound.SoundKeys.CallFluteNight, "call_flute_night.ogg" },
            { Sound.SoundKeys.CallHarpWarm, "call_harp_warm.ogg" },
            { Sound.SoundKeys.CallHarpBouncy, "call_harp_bouncy.ogg" },
            { Sound.SoundKeys.CallHarpNight, "call_harp_night.ogg" },
        };

        private static readonly CallSong[] AnyInstrument = { new CallSong { Id = "festival", NameKey = "call.song.festival", SoundKey = Sound.SoundKeys.MusicVillage, LoopBeats = 160 } };

        /// <summary>고른 가락(저장의 이름). 그 악기에 없는 가락이면 첫 가락.</summary>
        public static CallSong SongFor(Instrument instrument, int version, string chosen)
        {
            var songs = SongsFor(instrument, version);
            foreach (var s in songs) if (s.Id == chosen) return s;
            return songs[0];
        }

        /// <summary>다음 가락. 하나뿐이면 그 가락 그대로.</summary>
        public static CallSong NextSong(Instrument instrument, int version, string chosen)
        {
            var songs = SongsFor(instrument, version);
            int at = System.Array.IndexOf(songs, SongFor(instrument, version, chosen));
            return songs[(at + 1) % songs.Length];
        }
    }

    /// <summary>Q 한 번으로 악기와 소리를 함께 바꾸는 순서: 나무 피리 → 전자 피리 → … → 나무 북 → …</summary>
    public static class InstrumentCycleRules
    {
        /// <summary>다음 악기·소리를 고르고, 고른 소리를 저장에 적는다. 바꿀 것이 없으면 false.</summary>
        public static bool Next(SaveData save, Instrument now, out Instrument next)
        {
            next = now;
            var owned = save.OwnedInstruments;
            if (owned.Count == 0) return false;
            int at = owned.IndexOf(now);
            for (int v = InstrumentVersionRules.Current(save, now) + 1; at >= 0 && v <= InstrumentVersionRules.Count; v++)
                if (InstrumentVersionRules.Select(save, now, v)) return true;
            if (owned.Count == 1 && InstrumentVersionRules.Current(save, now) == InstrumentVersionRules.Wood) return false;
            next = owned[(at + 1) % owned.Count];
            InstrumentVersionRules.Select(save, next, InstrumentVersionRules.Wood);
            return true;
        }
    }
}
