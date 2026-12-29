// 역할: 달래기 몸짓(PhraseKind 0~7)을 그 라비 몸의 어느 부위로 보여 줄지 정하는 표(번역표 키).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). GestureCalmHud.PartName이 지금 달래는 라비의 표를 쓴다.
// 왜: 몸짓 이름이 모든 종에 꼬리·앞발·귀·고개로 고정이라 꼬리 없는 라비(나방, 달팽이, 게 등)에도 "꼬리"가 떴다(시험 소감).
//     기본은 네발짐승 부위이고, 몸이 다른 종만 칸을 바꾼다. 한 종 안에서 이름이 겹치지 않게 한다(테스트).
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    public static class GestureBodyParts
    {
        public const string Prefix = "calm.g.part.";

        /// <summary>기본(네발짐승): 꼬리, 앞발, 귀, 고개, 발, 몸, 등, 입.</summary>
        public static readonly string[] Default = { "tail", "paw", "ear", "head", "feet", "body", "back", "mouth" };

        // 종마다 바꿀 칸만 적는다(null이면 기본).
        [NoAutoStaticsCleanup] // 바뀌지 않는 표라 빠른 Play에서 남아도 된다
        private static readonly Dictionary<string, string[]> Overrides = new Dictionary<string, string[]>
        {
            { "bear",      new[] { "rump", null, null, null, null, null, null, null } },
            { "toad",      new[] { "throat", null, "eyes", null, null, null, null, null } },
            { "bat",       new[] { "wing", "legs", null, null, null, null, null, null } },
            { "turtle",    new[] { null, null, "eyes", null, null, null, "shell", null } },
            { "snake",     new[] { null, "tongue", "eyes", null, "coil", null, null, null } },
            { "snail",     new[] { "shell", "feeler", "eyes", null, null, null, "slime", null } },
            { "moth",      new[] { "wing", "feeler", "legs", null, "dust", null, null, null } },
            { "butterfly", new[] { "wing", "feeler", "legs", null, "dust", null, null, null } },
            { "mole",      new[] { null, null, "nose", null, null, null, null, null } },
            { "hedgehog",  new[] { "spines", null, null, null, null, null, null, null } },
            { "newt",      new[] { null, null, "eyes", null, null, null, null, null } },
            { "carp",      new[] { null, "fin", "whiskers", null, "gills", null, null, null } },
            { "lizard",    new[] { null, null, "eyes", null, null, null, null, null } },
            { "croc",      new[] { null, null, "eyes", null, null, null, null, null } },
            { "crab",      new[] { "shell", "claw", "eyes", "legs", "bubbles", null, "belly", null } },
            { "bird",      new[] { null, "wing", "beak", null, null, null, null, "throat" } },
            { "songbird",  new[] { null, "wing", "beak", null, null, null, null, "throat" } },
            { "hawk",      new[] { null, "wing", "beak", null, null, null, null, "throat" } },
            { "owl",       new[] { null, "wing", "beak", null, null, null, null, "throat" } },
            { "wisp",      new[] { "trail", "flame", "glow", "face", null, null, null, null } },
            // 흔적 우두머리(12-18)
            { "flowerbadger",    new[] { null, "claw", null, null, null, null, null, null } },
            { "mistheron",       new[] { null, "wing", "beak", null, "legs", null, null, "throat" } },
            { "mooncatfish",     new[] { null, "fin", "whiskers", null, "gills", null, null, "bubbles" } },
            { "crystalpangolin", new[] { null, "claw", "nose", null, null, null, "shell", null } },
            // 별빛 숲 라비(12-20). 별고양이·운석코뿔소·성운큰사슴은 기본(네발짐승) 부위.
            { "ladybug",      new[] { "wing", "feeler", "eyes", null, "legs", null, "shell", null } },
            { "kiwi",         new[] { "rump", "wing", "beak", null, "legs", null, null, "throat" } },
            { "chameleon",    new[] { null, null, "eyes", null, null, null, null, "tongue" } },
            { "sloth",        new[] { "rump", "claw", null, null, null, null, null, null } },
            { "cometbird",    new[] { null, "wing", "beak", null, null, null, null, "throat" } },
            { "tapir",        new[] { null, null, null, null, null, null, null, "nose" } },
            { "scorpion",     new[] { null, "claw", "eyes", null, "legs", null, "shell", null } },
            { "skymanta",     new[] { null, "fin", "eyes", null, "trail", null, null, null } },
            { "ursa",         new[] { "rump", null, null, null, null, null, null, null } },
            { "galaxyturtle", new[] { null, null, "eyes", null, null, null, "shell", null } },
            // 동물이 아닌 라비(12-28): 꼬리·귀·등이 없는 한 덩어리 몸이라 솜털·손·볼로 바꾼다
            { "dandelion", new[] { "fluff", "hands", "eyes", "face", null, null, "cheeks", null } },
            { "catkin",    new[] { "fluff", "hands", "eyes", "face", null, null, "cheeks", null } },
            { "mushtrio",  new[] { "cap", "hands", "eyes", "face", null, null, "cheeks", null } },
            { "echoling",  new[] { "petal", "hands", "eyes", "face", null, null, "cheeks", null } },
            { "geode",     new[] { "crystal", "hands", "eyes", "face", null, null, "cheeks", null } },
            { "konpeito",  new[] { "candy", "hands", "eyes", "face", null, null, "cheeks", null } },
            { "crackle",   new[] { "antenna", "hands", "eyes", "face", null, null, "cheeks", null } },
        };

        [NoAutoStaticsCleanup] // 종마다 늘 같은 값을 만드는 캐시라 빠른 Play에서 남아도 된다
        private static readonly Dictionary<string, string[]> keysCache = new Dictionary<string, string[]>();
        [NoAutoStaticsCleanup] // 늘 같은 값이라 빠른 Play에서 남아도 된다
        private static string[] defaultKeys;

        /// <summary>그 종의 몸짓 8칸 번역표 키(calm.g.part.*). 종마다 한 번만 만든다(그리는 동안 글 합치기 없음).</summary>
        public static string[] KeysFor(string speciesId)
        {
            string[] keys;
            if (speciesId != null && keysCache.TryGetValue(speciesId, out keys)) return keys;
            string[] over = null;
            if (speciesId != null) Overrides.TryGetValue(speciesId, out over);
            if (over == null && defaultKeys != null)
            {
                keys = defaultKeys;
            }
            else
            {
                keys = new string[Default.Length];
                for (int i = 0; i < keys.Length; i++) keys[i] = Prefix + (over != null && over[i] != null ? over[i] : Default[i]);
                if (over == null) defaultKeys = keys;
            }
            if (speciesId != null) keysCache[speciesId] = keys;
            return keys;
        }

        /// <summary>표에 쓰인 모든 부위 이름(번역표 검사용).</summary>
        public static IEnumerable<string> AllPartNames()
        {
            foreach (var d in Default) yield return d;
            foreach (var kv in Overrides)
                foreach (var p in kv.Value)
                    if (p != null) yield return p;
        }
    }
}
