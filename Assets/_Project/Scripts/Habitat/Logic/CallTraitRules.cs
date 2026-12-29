// 역할: 높은 등급 라비의 성격(눈치 빠름·겁 많음·성질 급함)과 거기 맞는 부름 가락, 놀라게 했을 때 달아나는지를 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). CallSession(진행)·HabitatControllerCalling(달아남)·HabitatCallHud(성격 한 줄)가 읽는다.
// 왜: 아무 가락이나 써도 되면 가락을 고를 이유가 없다. 낮은 등급은 그대로 두고 높은 등급만 맞는 가락이 있어야 편하게 했다(12-25 사용자).
namespace BrambleSong.Logic
{
    /// <summary>부를 때 드러나는 성격. 맞는 가락을 쓰면 없는 것과 같다.</summary>
    public enum CallTrait
    {
        None = 0,
        /// <summary>눈치가 빠름: 느낌표 뒤에 봐주는 시간이 아주 짧다. 밤 가락.</summary>
        Sharp = 1,
        /// <summary>겁이 많음: 아주 자주 멈춘다. 포근한 가락.</summary>
        Timid = 2,
        /// <summary>성질이 급함: 오래 끌면 지루해서 돌아간다. 통통 가락.</summary>
        Hasty = 3,
    }

    public static class CallTraitRules
    {
        /// <summary>기능 스위치(작업 규칙 9번): 끄면 모든 라비가 성격 없이 아무 가락에나 똑같이 온다.</summary>
        public static readonly bool Enabled = true;
        /// <summary>놀라게 하면 달아나는 규칙의 스위치. 끄면 늘 처음 자리로만 돌아간다.</summary>
        public static readonly bool FleeEnabled = true;

        /// <summary>이 등급부터 성격이 드러난다.</summary>
        public const int MinGrade = 3;
        /// <summary>목동이 이 레벨부터는 한 번만 놀라게 해도 달아난다. 그 앞 레벨은 처음 한 번을 봐준다.</summary>
        public const int StrictLevel = 5;
        /// <summary>봐주는 레벨에서 달아나기까지 놀라게 한 횟수.</summary>
        public const int StartlesToFlee = 2;

        /// <summary>눈치 빠른 라비: 느낌표가 뜨고 이 시간(초) 안에 떼야 한다(보통은 CallRules.GraceSeconds). 손이 아주 빠르면 되는 정도.</summary>
        public const double SharpGrace = 0.38;
        /// <summary>겁 많은 라비: 편안하게 듣는 시간 배율.</summary>
        public const double TimidRest = 0.4;
        /// <summary>성질 급한 라비: 다가오기 시작하고 이만큼(초) 지나면 지루해서 돌아간다.</summary>
        public const double HastyPatience = 13;
        /// <summary>등급이 하나 오를 때마다 더 기다려 주는 시간(초). 높은 등급은 오래 멈추고 천천히 와서, 13초 그대로면 다른 가락으로는 아예 못 부른다.</summary>
        public const double HastyPatiencePerGrade = 1.9;
        /// <summary>지루함이 이만큼 차면(0~1) 화면에 알린다.</summary>
        public const double BoredWarnAt = 0.55;

        /// <summary>이 라비를 부를 때의 성격. 좋아하는 소리에 가락 셋이 다 있어야 켜진다(맞는 가락이 없는데 어렵기만 하면 억울하다).</summary>
        public static CallTrait TraitOf(MonsterSpec spec)
        {
            if (!Enabled || !CallRules.SongEffectsEnabled || spec.Grade < MinGrade) return CallTrait.None;
            var trait = Nature(spec.Id);
            return trait != CallTrait.None && FittingSong(spec, trait) != null ? trait : CallTrait.None;
        }

        // 도감 설명과 습성에 맞춘 표. 지금은 나무 피리와 나무 하프를 좋아하는 라비만 켜지고, 나머지는 그 소리의 가락이 생기면 저절로 켜진다.
        private static CallTrait Nature(string id)
        {
            switch (id)
            {
                case "owl": case "wolf": case "rabbit": case "cometbird": case "chameleon": case "elk": case "skymanta": case "mooncatfish":
                case "crackle": // 안테나로 먼 소리까지 듣는다
                    return CallTrait.Sharp;
                case "mistheron": case "turtle": case "deer": case "sheep": case "kiwi": case "sloth": case "tapir": case "galaxyturtle": case "crystalpangolin":
                case "geode":
                    return CallTrait.Timid;
                case "raccoon": case "bear": case "crab": case "lizard": case "wisp": case "songbird": case "flowerbadger": case "ursa":
                case "mushtrio": case "echoling":
                    return CallTrait.Hasty;
                default: return CallTrait.None;
            }
        }

        /// <summary>그 라비가 좋아하는 소리의 가락 가운데 성격에 맞는 것. 없으면 null.</summary>
        public static CallSong FittingSong(MonsterSpec spec, CallTrait trait)
        {
            foreach (var s in CallRules.SongsFor(spec.LikedInstrument, CallRules.LikedVersion(spec)))
                if (Fits(trait, s)) return s;
            return null;
        }

        /// <summary>가락의 효과가 성격을 달래는지. 이름이 아니라 효과로 보아 새 악기의 가락도 따로 적지 않는다.</summary>
        public static bool Fits(CallTrait trait, CallSong song)
        {
            switch (trait)
            {
                case CallTrait.Sharp: return song.Grace > CallRules.GraceSeconds;
                case CallTrait.Timid: return song.Rest > 1;
                case CallTrait.Hasty: return song.Speed > 1;
                default: return true;
            }
        }

        /// <summary>이 가락으로 부를 때 실제로 어려워지는 성격(맞는 가락이면 None).</summary>
        public static CallTrait Trouble(MonsterSpec spec, CallSong song)
        {
            var trait = TraitOf(spec);
            return Fits(trait, song) ? CallTrait.None : trait;
        }

        /// <summary>
        /// 이번에 놀란(지루해진) 것으로 달아나는지. startles = 이번까지 센 횟수.
        /// 아직 한 마리도 길들이지 못했으면 달아나지 않는다: 부르기를 처음 배우는 중에 만날 라비가 사라지면 튜토리얼이 막힌다.
        /// </summary>
        public static bool Flees(int shepherdLevel, int startles, bool everTamed)
        {
            if (!FleeEnabled || !everTamed) return false;
            return shepherdLevel >= StrictLevel || startles >= StartlesToFlee;
        }
    }
}
