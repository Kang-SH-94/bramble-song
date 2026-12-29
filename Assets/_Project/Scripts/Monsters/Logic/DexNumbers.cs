// 역할: 라비마다 붙는 도감 번호 표. 표에 적힌 차례가 곧 번호다(첫 줄 = 001).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 도감(DexPanel)과 도감 차례 규칙(DexOrderRules)이 읽는다.
//
// 새 라비를 넣을 때: 표 맨 끝에만 더한다. 가운데에 끼우거나 차례를 바꾸거나 지우면 이미 매긴 번호가 바뀐다
// (플레이어가 외운 번호가 달라진다). DexOrderTests가 빠진 라비와 바뀐 번호를 잡는다.
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    public static class DexNumbers
    {
        // 처음 49종의 차례: 사는 곳(빈터 → 샘가 → 늪 → 동굴) → 사나운 라비 → 별빛 숲 → 전설. 그 안에서는 쉬운 라비부터.
        [NoAutoStaticsCleanup] // 바뀌지 않는 표라 빠른 Play에서 남아도 된다
        private static readonly string[] Table =
        {
            "mouse", "squirrel", "butterfly", "moth", "fox", "bird", "hedgehog", "owl", "rabbit", "flowerbadger",   // 001~010
            "snail", "carp", "otter", "bear", "sheep", "deer", "mistheron",                                         // 011~017
            "toad", "newt", "turtle", "wisp", "mooncatfish",                                                        // 018~022
            "mole", "bat", "crab", "raccoon", "lizard", "wolf", "crystalpangolin",                                  // 023~029
            "boar", "snake", "bison", "panther", "croc", "hawk",                                                    // 030~035
            "ladybug", "starcat", "kiwi", "chameleon", "sloth", "cometbird", "tapir", "rhino", "scorpion",          // 036~044
            "elk", "skymanta", "ursa", "galaxyturtle",                                                              // 045~048
            "songbird",                                                                                             // 049
            "dandelion", "catkin", "mushtrio", "echoling", "geode", "konpeito",                                     // 050~055 동물이 아닌 라비(12-28)
            "crackle",                                                                                              // 056 라디오 라비(12-29)
            // 새 라비는 여기(맨 끝)에만 더한다.
        };

        [NoAutoStaticsCleanup] // 위 표에서 한 번 만드는 값이라 빠른 Play에서 남아도 된다
        private static Dictionary<string, int> numbers;

        /// <summary>번호가 있는 라비 수.</summary>
        public static int Count { get { return Table.Length; } }

        /// <summary>도감 번호(1부터). 표에 없으면 0.</summary>
        public static int Of(string speciesId)
        {
            if (numbers == null)
            {
                numbers = new Dictionary<string, int>();
                for (int i = 0; i < Table.Length; i++) numbers[Table[i]] = i + 1;
            }
            int n;
            return speciesId != null && numbers.TryGetValue(speciesId, out n) ? n : 0;
        }
    }
}
