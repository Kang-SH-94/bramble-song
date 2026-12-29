// 역할: 라비 종마다 잘하는 일(적성)과 ★ 표.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 목장 창·도감·지도가 이 표를 읽어 보여 주고, RanchWorkRules가 일 속도를 정한다.
// 왜: 사용자 결정(12-21) — 적성은 종마다 고정이라, 더 잘하는 종을 모으는 것이 목장의 성장이다.
//     몸 특징으로 정한다: 이빨 큰 종 = 나무, 손 쓰는 종 = 엮기, 땅 파는 종 = 돌, 풀·이끼 = 밭, 다리 긴 종 = 나르기, 노래하는 종 = 노래.
//     높은 등급일수록 적성이 높다: ★1~2 한 가지 ★1, ★3 ★2 하나, ★4 ★2+★1, ★5 ★3 하나 또는 ★2+★2, ★6 ★3+★2.
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    public struct WorkAptitude
    {
        public WorkKind Kind;
        /// <summary>1~3. 0이면 없음.</summary>
        public int Stars;
        public WorkAptitude(WorkKind kind, int stars) { Kind = kind; Stars = stars; }
    }

    public static class WorkAptitudeRules
    {
        public const int MaxStars = 3;

        // 표에 없는 새 종은 속성과 등급으로 정한다(DefaultFor). 새 종을 더하면 되도록 이 표에 넣는다.
        [NoAutoStaticsCleanup] // 한 번 만들면 바뀌지 않는 표라 빠른 Play에서 남아도 된다
        private static Dictionary<string, WorkAptitude[]> table;

        private static Dictionary<string, WorkAptitude[]> Table
        {
            get
            {
                if (table != null) return table;
                var t = new Dictionary<string, WorkAptitude[]>();
                // ★1
                // 12-21 가상 테스트: 첫 서식지에 나무·엮기 라비가 하나씩뿐이라(동료로 데려가면 빔) 제재대·엮기대가 거의 쉬었다.
                // 생쥐는 갉기(나무 ★1)도, 반딧불나방은 실 잣기(엮기 ★1)로 바꿨다. ★1~2는 적성 둘까지(★ 합 2 이하).
                Add(t, "mouse", WorkKind.Weave, 1, WorkKind.Wood, 1); Add(t, "squirrel", WorkKind.Wood, 1); Add(t, "snail", WorkKind.Farm, 1);
                Add(t, "moth", WorkKind.Weave, 1); Add(t, "mole", WorkKind.Stone, 1); Add(t, "butterfly", WorkKind.Song, 1);
                // ★2
                Add(t, "fox", WorkKind.Carry, 1); Add(t, "bird", WorkKind.Song, 1); Add(t, "bat", WorkKind.Carry, 1);
                Add(t, "toad", WorkKind.Farm, 1); Add(t, "otter", WorkKind.Weave, 1); Add(t, "hedgehog", WorkKind.Wood, 1);
                Add(t, "newt", WorkKind.Farm, 1); Add(t, "carp", WorkKind.Carry, 1); Add(t, "ladybug", WorkKind.Farm, 1); Add(t, "starcat", WorkKind.Song, 1);
                // ★3
                Add(t, "bear", WorkKind.Wood, 2); Add(t, "turtle", WorkKind.Stone, 2); Add(t, "owl", WorkKind.Song, 2);
                Add(t, "sheep", WorkKind.Farm, 2); Add(t, "crab", WorkKind.Stone, 2); Add(t, "raccoon", WorkKind.Carry, 2);
                Add(t, "flowerbadger", WorkKind.Farm, 2); Add(t, "kiwi", WorkKind.Weave, 2); Add(t, "chameleon", WorkKind.Weave, 2); Add(t, "sloth", WorkKind.Farm, 2);
                // ★4
                Add(t, "deer", WorkKind.Carry, 2, WorkKind.Song, 1); Add(t, "wolf", WorkKind.Carry, 2, WorkKind.Wood, 1);
                Add(t, "rabbit", WorkKind.Farm, 2, WorkKind.Carry, 1); Add(t, "lizard", WorkKind.Stone, 2, WorkKind.Carry, 1);
                Add(t, "wisp", WorkKind.Song, 2, WorkKind.Farm, 1); Add(t, "mistheron", WorkKind.Weave, 2, WorkKind.Song, 1);
                Add(t, "cometbird", WorkKind.Song, 2, WorkKind.Carry, 1); Add(t, "tapir", WorkKind.Farm, 2, WorkKind.Wood, 1);
                // ★5
                Add(t, "boar", WorkKind.Wood, 3); Add(t, "snake", WorkKind.Weave, 3); Add(t, "hawk", WorkKind.Carry, 3); Add(t, "bison", WorkKind.Carry, 3);
                Add(t, "panther", WorkKind.Carry, 2, WorkKind.Stone, 2); Add(t, "croc", WorkKind.Stone, 3); Add(t, "songbird", WorkKind.Song, 3);
                Add(t, "mooncatfish", WorkKind.Weave, 2, WorkKind.Song, 2); Add(t, "rhino", WorkKind.Stone, 3); Add(t, "scorpion", WorkKind.Stone, 2, WorkKind.Carry, 2);
                // ★6
                Add(t, "crystalpangolin", WorkKind.Stone, 3, WorkKind.Song, 2); Add(t, "elk", WorkKind.Wood, 3, WorkKind.Carry, 2);
                Add(t, "skymanta", WorkKind.Carry, 3, WorkKind.Song, 2); Add(t, "ursa", WorkKind.Wood, 3, WorkKind.Farm, 2);
                Add(t, "galaxyturtle", WorkKind.Song, 3, WorkKind.Stone, 2);
                // 동물이 아닌 라비(12-28): 솜털은 엮기, 버섯은 밭, 수정은 돌, 메아리와 사탕 방울은 노래
                Add(t, "dandelion", WorkKind.Weave, 1); Add(t, "catkin", WorkKind.Weave, 1); Add(t, "konpeito", WorkKind.Song, 1);
                Add(t, "mushtrio", WorkKind.Farm, 2); Add(t, "geode", WorkKind.Stone, 2);
                Add(t, "crackle", WorkKind.Song, 2); // 늘 노래를 틀어 주는 라디오
                Add(t, "echoling", WorkKind.Song, 2, WorkKind.Carry, 1);
                table = t;
                return t;
            }
        }

        private static void Add(Dictionary<string, WorkAptitude[]> t, string id, WorkKind a, int sa, WorkKind b = WorkKind.None, int sb = 0)
        {
            t[id] = b == WorkKind.None ? new[] { new WorkAptitude(a, sa) } : new[] { new WorkAptitude(a, sa), new WorkAptitude(b, sb) };
        }

        /// <summary>표에 그 종이 있는지(테스트용: 첫 출시 종은 모두 표에 있어야 한다).</summary>
        public static bool InTable(string speciesId) { return speciesId != null && Table.ContainsKey(speciesId); }

        /// <summary>그 종의 적성 목록(1~2개). 모르는 종이면 속성·등급으로 정한 기본값.</summary>
        public static WorkAptitude[] Of(string speciesId)
        {
            WorkAptitude[] a;
            if (speciesId != null && Table.TryGetValue(speciesId, out a)) return a;
            return DefaultFor(speciesId);
        }

        /// <summary>그 종이 그 일을 몇 ★로 하는지. 못 하면 0.</summary>
        public static int StarsFor(string speciesId, WorkKind kind)
        {
            if (kind == WorkKind.None) return 0;
            foreach (var a in Of(speciesId)) if (a.Kind == kind) return a.Stars;
            return 0;
        }

        /// <summary>속성 → 대표 일. 새 지역 종도 바로 일할 수 있게.</summary>
        public static WorkKind KindOfElement(LabiElement e)
        {
            switch (e)
            {
                case LabiElement.Leaf: return WorkKind.Wood;
                case LabiElement.Water: return WorkKind.Weave;
                case LabiElement.Moss: return WorkKind.Farm;
                case LabiElement.Earth: return WorkKind.Stone;
                case LabiElement.Wind: return WorkKind.Carry;
                case LabiElement.Electric: return WorkKind.Stone;
                case LabiElement.Sea: return WorkKind.Weave;
                default: return WorkKind.Song;
            }
        }

        /// <summary>표에 없는 종: 속성의 대표 일, ★는 등급에 따라(★1~2 1, ★3~4 2, ★5~6 3).</summary>
        public static WorkAptitude[] DefaultFor(string speciesId)
        {
            var spec = speciesId == null ? null : MonsterCatalog.Get(speciesId);
            int grade = spec != null ? spec.Grade : 1;
            int stars = grade <= 2 ? 1 : grade <= 4 ? 2 : 3;
            return new[] { new WorkAptitude(KindOfElement(speciesId == null ? LabiElement.Leaf : ElementRules.ElementOf(speciesId)), stars) };
        }
    }
}
