// 역할: 동료 라비마다 보스전 "합주 스킬"의 이름 키와 연출 갈래(빛·바람·물·흙·잎·노래·그림자·수정)를 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BossDuetHud가 무대 연출 색·모양을, 번역표가 스킬 이름(boss.skill.<종>)을 쓴다.
// 왜: 사용자 요청 "동료합주를 발동하면 그 라비만의 스킬을 시전하는 모션까지 보여주는 거야"(12-17).
//     종마다 이름이 다르고, 연출은 그 라비의 몸짓·공격 그림 + 갈래별 빛깔로 그 라비답게 보인다.
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>스킬 연출 갈래. 화면이 빛깔·가루 모양을 고른다. 저장하지 않는다.</summary>
    public enum SkillFx { Light = 0, Wind = 1, Water = 2, Earth = 3, Leaf = 4, Song = 5, Shadow = 6, Crystal = 7 }

    public static class CompanionSkillRules
    {
        [NoAutoStaticsCleanup] // 한 번 만들면 바뀌지 않는 표라 빠른 Play(도메인 다시 읽기 끔)에서 남아도 된다
        private static Dictionary<string, SkillFx> fx;

        /// <summary>종마다 스킬 갈래. 표에 없는 종(새로 더한 종)은 노래 갈래.</summary>
        public static SkillFx FxOf(string speciesId)
        {
            if (fx == null) fx = Build();
            SkillFx f;
            return speciesId != null && fx.TryGetValue(speciesId, out f) ? f : SkillFx.Song;
        }

        /// <summary>스킬 이름 번역 키.</summary>
        public static string NameKey(string speciesId) { return "boss.skill." + speciesId; }

        /// <summary>갈래 빛깔(0~255). 눈이 편하게 채도를 낮춘 색만 쓴다(작업 규칙 10번).</summary>
        public static void ColorOf(SkillFx f, out int r, out int g, out int b)
        {
            switch (f)
            {
                case SkillFx.Light: r = 255; g = 230; b = 160; return;
                case SkillFx.Wind: r = 200; g = 228; b = 236; return;
                case SkillFx.Water: r = 140; g = 196; b = 232; return;
                case SkillFx.Earth: r = 206; g = 168; b = 120; return;
                case SkillFx.Leaf: r = 156; g = 212; b = 132; return;
                case SkillFx.Shadow: r = 170; g = 150; b = 214; return;
                case SkillFx.Crystal: r = 180; g = 224; b = 220; return;
                default: r = 246; g = 202; b = 150; return;
            }
        }

        private static Dictionary<string, SkillFx> Build()
        {
            return new Dictionary<string, SkillFx>
            {
                { "mouse", SkillFx.Leaf }, { "fox", SkillFx.Leaf }, { "bird", SkillFx.Wind }, { "bear", SkillFx.Song },
                { "toad", SkillFx.Leaf }, { "bat", SkillFx.Song }, { "turtle", SkillFx.Earth }, { "deer", SkillFx.Light },
                { "wolf", SkillFx.Shadow }, { "boar", SkillFx.Earth }, { "snake", SkillFx.Leaf }, { "squirrel", SkillFx.Earth },
                { "snail", SkillFx.Water }, { "moth", SkillFx.Light }, { "mole", SkillFx.Earth }, { "butterfly", SkillFx.Wind },
                { "otter", SkillFx.Water }, { "hedgehog", SkillFx.Earth }, { "newt", SkillFx.Water }, { "carp", SkillFx.Water },
                { "owl", SkillFx.Wind }, { "sheep", SkillFx.Leaf }, { "crab", SkillFx.Earth }, { "raccoon", SkillFx.Crystal },
                { "rabbit", SkillFx.Light }, { "lizard", SkillFx.Crystal }, { "wisp", SkillFx.Light }, { "hawk", SkillFx.Wind }, { "bison", SkillFx.Wind },
                { "panther", SkillFx.Shadow }, { "croc", SkillFx.Water }, { "songbird", SkillFx.Song },
                // 흔적 우두머리(12-18): 동료로 데려가면 이 스킬로 다음 우두머리 방어를 깬다
                { "flowerbadger", SkillFx.Leaf }, { "mistheron", SkillFx.Wind }, { "mooncatfish", SkillFx.Water }, { "crystalpangolin", SkillFx.Crystal },
                // 별빛 숲 라비(12-20)
                { "ladybug", SkillFx.Light }, { "starcat", SkillFx.Light }, { "kiwi", SkillFx.Light }, { "chameleon", SkillFx.Crystal },
                { "sloth", SkillFx.Leaf }, { "cometbird", SkillFx.Light }, { "tapir", SkillFx.Song }, { "rhino", SkillFx.Earth },
                { "scorpion", SkillFx.Shadow }, { "elk", SkillFx.Light }, { "skymanta", SkillFx.Wind }, { "ursa", SkillFx.Light },
                { "galaxyturtle", SkillFx.Crystal },
                // 동물이 아닌 라비(12-28)
                { "dandelion", SkillFx.Wind }, { "catkin", SkillFx.Water }, { "mushtrio", SkillFx.Leaf }, { "echoling", SkillFx.Song },
                { "geode", SkillFx.Crystal }, { "konpeito", SkillFx.Light }, { "crackle", SkillFx.Song },
            };
        }
    }
}
