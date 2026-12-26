// 역할: 다른 코드가 소리를 부를 때 쓰는 키 이름 모음. 글자를 직접 적다 틀리면 소리가 조용히 안 나므로 여기 상수만 쓴다.
// 붙이는 곳: 없음 (엔진 없는 코드). 테스트가 이 키가 모두 SoundBank에 있는지 검사한다.
// 달래기 반주·어울림 겹·악기 음 키는 CalmChart.BackingKey / HarmonyKey, CalmSongBook.NoteKey로 얻는다.
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic.Sound
{
    public static class SoundKeys
    {
        // 배경음악
        public const string MusicTitle = "music.title";       // 메인화면
        public const string MusicOptions = "music.options";   // 옵션 창
        public const string MusicTutorial = "music.tutorial"; // 튜토리얼
        public const string MusicVillage = "music.village";   // 마을 (중간 크기)
        public const string MusicVillageSmall = "music.village.small"; // 막 시작한 작은 마을
        public const string MusicVillageFull = "music.village.full";   // 다 자란 마을

        /// <summary>
        /// 마을에서 틀 배경음악. totalBuildingLevels = 모든 건물 레벨의 합(처음 2, 최대 18).
        /// 녹음 곡을 끈 때만: 곡은 "마을 축제" 되풀이판: 4 이하 작은 마을(주선율·베이스·하프 찍기·셰이커), 9 이하 중간(+ 킥·테두리), 그 위는 다 자란 마을(+ 오르골·테 북).
        /// </summary>
        public static string VillageMusic(int totalBuildingLevels)
        {
            // 녹음 곡은 한 파일이라 파트를 더하고 뺄 수 없다. 마을 크기와 상관없이 같은 곡을 튼다.
            if (BrambleSong.Logic.BandScoreBook.UseRecordedSongs) return MusicVillage;
            if (totalBuildingLevels <= 4) return MusicVillageSmall;
            if (totalBuildingLevels <= 9) return MusicVillage;
            return MusicVillageFull;
        }
        // 숨은 라비를 부르는 가락(나무 피리·나무 하프). 되풀이 곡이라 배경음악과 같은 종류다.
        public const string CallFluteWarm = "music.call.flute.warm", CallFluteBouncy = "music.call.flute.bouncy", CallFluteNight = "music.call.flute.night";
        public const string CallHarpWarm = "music.call.harp.warm", CallHarpBouncy = "music.call.harp.bouncy", CallHarpNight = "music.call.harp.night";
        public const string MusicMap = "music.map";           // 서식지 지도
        public const string MusicGlade = "music.glade";       // 숲속 빈터
        public const string MusicSpring = "music.spring";     // 샘가
        public const string MusicSwamp = "music.swamp";       // 늪
        public const string MusicCave = "music.cave";         // 동굴 입구
        public const string MusicGladeNight = "music.glade.night";   // 숲속 빈터 밤(자장가)
        public const string MusicSpringNight = "music.spring.night"; // 샘가 밤
        public const string MusicSwampNight = "music.swamp.night";   // 늪 밤
        public const string MusicBattle = "music.battle";     // 사나운 괴물과 싸움

        // 짧은 곡
        public const string JingleBefriend = "jingle.befriend";   // 친해짐
        public const string JingleTame = "jingle.tame";           // 사나운 괴물 길들임
        public const string JingleFlee = "jingle.flee";           // 괴물이 달아남(달래기 실패)
        public const string JingleLevelUp = "jingle.levelup";     // 건물 레벨 오름, 괴물 레벨 오름
        public const string JingleDayStart = "jingle.daystart";   // 아침
        public const string JingleDayEnd = "jingle.dayend";       // 하루 끝, 목장 수입
        public const string JingleDiscovery = "jingle.discovery"; // 도감에 처음 오름

        // 화면(UI)
        public const string UiMove = "ui.move";
        public const string UiConfirm = "ui.confirm";
        public const string UiCancel = "ui.cancel";
        public const string UiOpen = "ui.open";
        public const string UiClose = "ui.close";
        public const string UiError = "ui.error";       // 할 수 없음(돈 모자람 등)
        public const string UiTab = "ui.tab";
        public const string UiSlider = "ui.slider";
        public const string UiToggle = "ui.toggle";
        public const string UiArm = "ui.arm";                   // "한 번 더 누르면 확정" 첫 누름
        public const string UiTutorialStep = "ui.tutorialstep"; // 튜토리얼 단계 넘어감

        // 걷기 (살금살금은 같은 소리를 volume 0.35로)
        public const string StepGrass = "step.grass";
        public const string StepStone = "step.stone";
        public const string StepMud = "step.mud";
        public const string StepWood = "step.wood";

        // 서식지
        public const string BushRustle = "bush.rustle";           // 덤불 흔들림(단서)
        public const string BushRustleWarn = "bush.rustle.warn";  // 경계 60% 넘음
        public const string Gather = "gather";                    // 재료 줍기
        public const string Clue = "clue";                        // 단서 찾음
        public const string ProbeRight = "probe.right";           // 맞는 악기, 괴물 모습이 드러남
        public const string ProbeWrong = "probe.wrong";           // 틀린 악기
        public const string MonsterFlee = "monster.flee";         // 괴물이 달아남(휙)

        // 달래기
        public const string CalmCountIn = "calm.countin";
        public const string CalmCountInAccent = "calm.countin.accent";
        public const string CalmGuide = "calm.guide";             // 몸짓 달래기 가이드 박(짧은 나무 블록)
        public const string CalmGuideDown = "calm.guide.down";    // 마디 첫 박(낮은 테 북, 강)
        public const string CalmGuideShaker = "calm.guide.shaker"; // 박 사이 반 박(작은 셰이커)
        public const string CalmCountInMi = "calm.countin.mi";    // 세기 둘째 박(미)
        public const string CalmCountInRe = "calm.countin.re";    // 세기 셋째 박(레)
        public const string CalmGo = "calm.go";
        public const string CalmPerfect = "calm.perfect";
        public const string CalmGood = "calm.good";
        public const string CalmMiss = "calm.miss";
        public const string CalmEmpty = "calm.empty";             // 음표 없는 곳 헛누름
        public const string CalmHarmony = "calm.harmony";         // 어울림 시작(콤보 8)
        public const string CalmMoodChange = "calm.moodchange";
        public const string BandHit = "band.hit";                  // 공연에서 노트를 맞힘: 짧은 나무 "탁"(음 높이 없음, 곡 화음과 안 부딪힘)
        public const string BandHitPerfect = "band.hit.perfect";   // 완벽: "탁" + 아주 작은 반짝임
        public const string BandHitKick = "band.hit.kick";         // 노래에 맞춘 타격음: 큰북(BandHitVoice)
        public const string BandHitSnare = "band.hit.snare";       // 노래에 맞춘 타격음: 작은북
        public const string BandMiss = "band.miss";                // 놓침: 낮고 부드러운 "툭"(놓친 걸 알리되 귀가 피곤하지 않게)

        // 사나운 괴물, 전투
        public const string FierceNotice = "fierce.notice";       // 눈치챔
        public const string FierceTired = "fierce.tired";         // 지침(길들일 수 있음)
        public const string FierceWindup = "fierce.windup";       // 공격 예고(으르렁 + 커지는 낮은 현)
        public const string BattleHit = "battle.hit";
        public const string BattleHitHeavy = "battle.hit.heavy";
        public const string BattleCheer = "battle.cheer";         // 응원 연주
        public const string BattleCompanionDown = "battle.companion.down";

        // 마을, 목장
        public const string BuildHammer = "build.hammer";
        public const string BuildDone = "build.done";
        public const string Craft = "craft";                      // 악기 만들기
        public const string Feed = "feed";
        public const string EggHatch = "egg.hatch";
        public const string Coin = "coin";
        public const string Sell = "sell";
        public const string ItemGet = "item.get";
        public const string Door = "door";                        // 건물 들어가기·나오기

        // 폭풍매 퀘스트
        public const string StormThunder = "storm.thunder";       // 멀리서 구르는 낮은 천둥
        public const string StormWing = "storm.wing";             // 큰 날개가 바람을 가르는 소리

        // 지도
        public const string MapSelect = "map.select";
        public const string MapTravel = "map.travel";

        // 환경음 (되풀이)
        public const string AmbGlade = "amb.glade";
        public const string AmbSpring = "amb.spring";
        public const string AmbSwamp = "amb.swamp";
        public const string AmbCave = "amb.cave";
        public const string AmbRain = "amb.rain";
        public const string AmbStorm = "amb.storm";               // 폭풍(센 바람과 비)
        public const string AmbNight = "amb.night";
        public const string AmbVillage = "amb.village";

        /// <summary>
        /// 괴물 울음소리 키(눈치챘을 때, 친해졌을 때). 울음이 없는 종은 기본 울음을 준다.
        /// 글자를 매번 합치지 않게 종마다 한 번만 만들어 둔다(성능 규칙).
        /// </summary>
        public static string MonsterCall(string speciesId)
        {
            if (string.IsNullOrEmpty(speciesId)) return MonsterCallDefault;
            string key;
            if (callKeys.TryGetValue(speciesId, out key)) return key;
            key = System.Array.IndexOf(MonsterCallBook.Species, speciesId) >= 0 ? "monster.call." + speciesId : MonsterCallDefault;
            callKeys[speciesId] = key;
            return key;
        }

        public const string MonsterCallDefault = "monster.call.mouse";

        /// <summary>달래기 몸짓 울음 키(MonsterCallBook.GestureEntries). 울음이 없는 종은 쥐 울음. 종마다 한 번만 만든다.</summary>
        public static string MonsterGesture(string speciesId)
        {
            if (string.IsNullOrEmpty(speciesId)) return MonsterGestureDefault;
            string key;
            if (gestureKeys.TryGetValue(speciesId, out key)) return key;
            key = System.Array.IndexOf(MonsterCallBook.Species, speciesId) >= 0 ? "monster.gesture." + speciesId : MonsterGestureDefault;
            gestureKeys[speciesId] = key;
            return key;
        }

        public const string MonsterGestureDefault = "monster.gesture.mouse";

        [NoAutoStaticsCleanup] // 바뀌지 않는 글자 표라 빠른 Play에서 남아도 된다
        private static readonly System.Collections.Generic.Dictionary<string, string> gestureKeys = new System.Collections.Generic.Dictionary<string, string>();

        [NoAutoStaticsCleanup] // 바뀌지 않는 글자 표라 빠른 Play에서 남아도 된다
        private static readonly System.Collections.Generic.Dictionary<string, string> callKeys = new System.Collections.Generic.Dictionary<string, string>();

        /// <summary>서식지 연주 놀이 반주 키(HabitatBackingBook). 가락 없이 화음만 흐른다.</summary>
        public static string HabitatBacking(HabitatId id)
        {
            switch (id)
            {
                case HabitatId.Spring: return "habitat.backing.spring";
                case HabitatId.Swamp: return "habitat.backing.swamp";
                case HabitatId.Cave: return "habitat.backing.cave";
                default: return "habitat.backing.glade";
            }
        }

        /// <summary>
        /// 시간대에 맞는 서식지 배경음악 키. 밤에는 같은 조의 느린 자장가 변주가 나온다(동굴은 늘 어두워 하나).
        /// </summary>
        public static string HabitatMusic(HabitatId id, TimeSlot time)
        {
            if (time != TimeSlot.Night) return HabitatMusic(id);
            switch (id)
            {
                case HabitatId.Spring: return MusicSpringNight;
                case HabitatId.Swamp: return MusicSwampNight;
                case HabitatId.Cave: return MusicCave;
                default: return MusicGladeNight;
            }
        }

        /// <summary>서식지 배경음악 키.</summary>
        public static string HabitatMusic(HabitatId id)
        {
            switch (id)
            {
                case HabitatId.Spring: return MusicSpring;
                case HabitatId.Swamp: return MusicSwamp;
                case HabitatId.Cave: return MusicCave;
                default: return MusicGlade;
            }
        }

        /// <summary>서식지 환경음 키. 밤에는 벌레 소리로 바뀐다(동굴은 그대로).</summary>
        public static string HabitatAmbience(HabitatId id, TimeSlot time)
        {
            if (time == TimeSlot.Night && id != HabitatId.Cave) return AmbNight;
            switch (id)
            {
                case HabitatId.Spring: return AmbSpring;
                case HabitatId.Swamp: return AmbSwamp;
                case HabitatId.Cave: return AmbCave;
                default: return AmbGlade;
            }
        }

        /// <summary>날씨 환경음. 비 오는 날만 있다. 없으면 null.</summary>
        public static string WeatherAmbience(Weather weather)
        {
            return weather == Weather.Rain ? AmbRain : null;
        }
    }
}
