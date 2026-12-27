// 역할: 저장 파일의 내용과 옛 형식을 새 형식으로 옮기는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 파일로 읽고 쓰는 일은 Unity 쪽 SaveService가 맡는다.
// 형식이 바뀌면 CurrentVersion을 올리고 Migrate에 옮기는 단계를 더한다. 옛 저장이 깨지면 안 된다 (작업 규칙 8번).
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    [Serializable]
    public sealed class DexEntry
    {
        public string SpeciesId;
        public bool Caught;
        /// <summary>좋아하는 악기를 알아냈는지. 알아냈으면 다음부터 자동으로 골라진다.</summary>
        public bool KnowsInstrument;
        /// <summary>번역표 키 목록(단서).</summary>
        public List<string> HintKeys = new List<string>();
        /// <summary>달래며 알아낸 취향(TasteCue 숫자). 버전을 올리지 않는 덧붙임 칸: 옛 저장에는 없어서 빈 목록으로 읽힌다.</summary>
        public List<int> CalmTastes = new List<int>();
        /// <summary>숨은 좋아하는 가락을 찾은 기분(Mood 숫자). 찾으면 도감과 다음 달래기에 그 가락이 보인다.</summary>
        public List<int> FoundMotifs = new List<int>();
        /// <summary>도감에서 펼쳐 봤을 때의 힌트 수(DexOrderRules). 지금 힌트가 더 많으면 "새 힌트"로 보인다. 덧붙임 칸: 옛 저장은 0.</summary>
        public int SeenHints;
    }

    /// <summary>알. 부모를 팔아도 새끼가 나오도록 태어날 능력치(종 기본값 + 물려받은 몫)를 알에 적어 둔다.</summary>
    [Serializable]
    public sealed class EggData
    {
        public string SpeciesId;
        public double Hp;
        public double Attack;
        public double Speed;
        public bool ParentVariant;
        /// <summary>부모 둘 다 루미였는지. 옛 저장의 알은 false(한쪽만 루미인 확률).</summary>
        public bool BothParentsVariant;
    }



    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 3;

        public int Version = CurrentVersion;
        public int Day = 1;
        public int Coins = 12;
        public int NextMonsterId = 1;
        public int CompanionSlots = 1;
        public List<MonsterInstance> Ranch = new List<MonsterInstance>();
        public List<int> CompanionIds = new List<int>();
        public List<Instrument> OwnedInstruments = new List<Instrument> { Instrument.Flute };
        /// <summary>
        /// 악기 등급(1 나무 4키, 2 전자 6키, 3 신시사이저 8키). 순서는 Instrument 숫자. 칸이 없거나 0이면 1등급.
        /// 새로 더한 칸이라 옛 저장에는 비어 있고, 비어 있으면 1등급으로 읽어 저장 버전을 올리지 않는다.
        /// </summary>
        public List<int> InstrumentGrades = new List<int>();
        /// <summary>
        /// 악기 버전(소리): 1 나무, 2 전자, 3 신시사이저. 순서는 Instrument 숫자. 공방 단계로 열리고 공방 창에서 고른다(InstrumentVersionRules).
        /// 키 수(InstrumentGrades)와 따로다. 새 칸이라 옛 저장에는 비어 있고, 비어 있거나 0이면 나무 버전으로 읽는다(저장 버전 그대로).
        /// </summary>
        public List<int> InstrumentVersions = new List<int>();
        public bool HasSoftBoots;
        public bool HasMossCloak;
        /// <summary>
        /// 상점 단계 장비(GearShopRules): 신발·망토·채집 가방 단계(0 = 없음, 1~3). 옛 저장의 HasSoftBoots·HasMossCloak은
        /// 1단계로 읽는다(GearShopRules.BootsLevel). 버전을 올리지 않는 덧붙임 칸이라 옛 저장에는 0.
        /// </summary>
        public int BootsLevel;
        public int CloakLevel;
        public int BagLevel;
        /// <summary>산 연주 도구(ShopItem 숫자: 소리굽쇠·악보 받침·메아리 방울). 한 번 사면 계속 쓴다.</summary>
        public List<int> OwnedTools = new List<int>();
        /// <summary>하루 쓰는 물건을 산 날(그날만 쓴다). 0 = 산 적 없음(날은 1부터).</summary>
        public int LunchboxDay;
        public int SnackDay;
        public int LampDay;
        /// <summary>도시락·간식을 쓴 날. 산 날과 같으면 오늘 이미 썼다.</summary>
        public int LunchboxUsedDay;
        public int SnackUsedDay;
        /// <summary>건물 레벨. 순서는 BuildingId 숫자. 목장과 먹이 창고는 처음부터 1레벨.</summary>
        public List<int> BuildingLevels = NewBuildingLevels();
        /// <summary>재료 개수. 순서는 CraftMaterial 숫자.</summary>
        public List<int> Materials = new List<int>();
        /// <summary>GatheredSpots가 어느 날 것인지. 날이 바뀌면 목록을 비운다 (VillageRules.GatherSpot).</summary>
        public int GatheredDay;
        /// <summary>오늘 이미 주운 재료 자리(서식지 숫자 × 100 + 자리 번호). 같은 자리를 두 번 줍지 못하게 한다.</summary>
        public List<int> GatheredSpots = new List<int>();

        public static List<int> NewBuildingLevels()
        {
            return new List<int> { 1, 0, 0, 1, 0, 0, 0 };
        }

        public int InstrumentGradeOf(Instrument i)
        {
            int k = (int)i;
            int g = InstrumentGrades != null && k < InstrumentGrades.Count ? InstrumentGrades[k] : 0;
            return g < 1 ? 1 : g;
        }

        public void SetInstrumentGrade(Instrument i, int grade)
        {
            if (InstrumentGrades == null) InstrumentGrades = new List<int>();
            int k = (int)i;
            while (InstrumentGrades.Count <= k) InstrumentGrades.Add(1);
            InstrumentGrades[k] = grade;
        }

        public int InstrumentVersionOf(Instrument i)
        {
            int k = (int)i;
            int v = InstrumentVersions != null && k < InstrumentVersions.Count ? InstrumentVersions[k] : 0;
            return v < 1 ? 1 : v;
        }

        public void SetInstrumentVersion(Instrument i, int version)
        {
            if (InstrumentVersions == null) InstrumentVersions = new List<int>();
            int k = (int)i;
            while (InstrumentVersions.Count <= k) InstrumentVersions.Add(1);
            InstrumentVersions[k] = version;
        }

        public int LevelOf(BuildingId b)
        {
            int i = (int)b;
            return i < BuildingLevels.Count ? BuildingLevels[i] : 0;
        }

        public void SetLevel(BuildingId b, int level)
        {
            int i = (int)b;
            while (BuildingLevels.Count <= i) BuildingLevels.Add(0);
            BuildingLevels[i] = level;
        }

        public int MaterialCount(CraftMaterial m)
        {
            int i = (int)m;
            return i < Materials.Count ? Materials[i] : 0;
        }

        public void AddMaterial(CraftMaterial m, int amount)
        {
            int i = (int)m;
            while (Materials.Count <= i) Materials.Add(0);
            Materials[i] += amount;
        }
        public List<DexEntry> Dex = new List<DexEntry>();
        /// <summary>도감 목록 차례(DexSort 숫자). 버전을 올리지 않는 덧붙임 칸: 옛 저장에는 없어서 0(모은 순)으로 읽힌다.</summary>
        public int DexSort;
        /// <summary>
        /// 괴물을 모두 모아 보상을 받은 서식지(HabitatId 숫자). 없던 칸을 더한 것뿐이라 옛 저장은 빈 목록으로 읽히고
        /// 뜻이 바뀌는 값이 없어 버전을 올리지 않는다(Migrate가 null만 채운다).
        /// </summary>
        public List<int> CompletedSets = new List<int>();
        /// <summary>오늘 다음에 갈 시간대(0 아침 ~ 3 밤, 4면 끝). 껐다 켜도 같은 시간대를 다시 돌지 못하게 저장한다(버전 2부터).</summary>
        public int DayNextSlot;
        /// <summary>오늘 달아난 괴물 종 Id.</summary>
        public List<string> DayFled = new List<string>();
        /// <summary>오늘 쓰러진 동료 괴물 Id.</summary>
        public List<int> DayDowned = new List<int>();
        /// <summary>오늘 흔적 길을 끝낸 서식지(HabitatId 숫자). 흔적 길은 서식지마다 하루 한 번이다(버전 3부터).</summary>
        public List<int> DayTrailsDone = new List<int>();
        /// <summary>서식지에서 들은 가락(SongId 숫자). 마을 악기 공방에서 악보로 만들 수 있다(버전 3부터).</summary>
        public List<int> HeardSongs = new List<int>();
        /// <summary>악보로 만든 곡(SongId 숫자). 지도에서 오늘의 노래로 부를 수 있다(TodaySongRules, 버전 3부터).</summary>
        public List<int> KnownSongs = new List<int>();
        // ---- 오늘의 노래(TodaySongRules). 버전을 올리지 않는 덧붙임 칸: 옛 저장에는 없어서 0(아직 안 부름)으로 읽힌다. ----
        /// <summary>오늘의 노래를 부른 날과 그 노래(SongId 숫자). 날이 지금 날과 다르면 오늘은 아직 안 부른 것이다.</summary>
        public int TodaySongDay;
        public int TodaySongId;
        /// <summary>메아리 노래가 라비를 불러온 날(하루 한 번).</summary>
        public int TodayEchoDay;
        /// <summary>한 번만 보여 주는 안내를 봤는지(TodaySongGuide 비트).</summary>
        public int TodaySongGuides;
        /// <summary>
        /// 서식지 잠금 방식(HabitatUnlockMode 숫자). 옛 저장은 이 칸이 없어 0(잠금 없음)으로 읽혀 네 곳 모두 열린다.
        /// 새로 시작하면 튜토리얼(1), 튜토리얼을 건너뛰면 건너뛰기(2). 규칙은 HabitatUnlockRules.
        /// </summary>
        public int HabitatUnlock;
        /// <summary>목동 레벨 누적 경험치(ShepherdLevelRules). 레벨은 여기서 계산한다.</summary>
        public int ShepherdExp;
        /// <summary>목동 레벨 형식 버전. 0 = 레벨이 생기기 전 저장이라 진행으로 경험치를 어림해 채운다(InitFromProgress).</summary>
        public int ShepherdVersion;
        /// <summary>목동 남녀(ShepherdGender 숫자). 새로 시작할 때 고른다. 옛 저장은 이 칸이 없어 0(남자)으로 읽힌다.</summary>
        public int ShepherdGender;
        /// <summary>열린 것으로 적어 둔 서식지(HabitatId 숫자, 숲속 빈터 빼고). 한 번 열리면 닫히지 않는다.</summary>
        public List<int> OpenHabitats = new List<int>();
        /// <summary>
        /// 지역(구역)마다 알아낸 것: 가 봤는지, 걸어 본 칸, 만난 라비(ZoneMemoryRules). 지도에서 바로 가기·미니맵·정보 표가 읽는다.
        /// 버전을 올리지 않는 덧붙임 칸: 옛 저장에는 없어서 Migrate가 빈 목록으로 채운다(모든 지역을 아직 안 가 본 것으로 본다).
        /// </summary>
        public List<ZoneMemory> ZoneMemories = new List<ZoneMemory>();
        /// <summary>
        /// 라비를 못 만나고 이어서 지나온 구역 수(MeetingRules). 다음 구역에서 도와줄지 정한다. 하루가 지나도 이어진다.
        /// 버전을 올리지 않는 덧붙임 칸: 옛 저장에는 없어서 0으로 읽힌다.
        /// </summary>
        public int LabiMissStreak;
        /// <summary>만났지만 아직 친구가 되지 못한 첫 흔적 우두머리가 기다리는 서식지(1 << HabitatId, TrailBossRules.Waiting). 덧붙임 칸: 옛 저장은 0.</summary>
        public int BossWaiting;
        /// <summary>안개 장막·가시 갑옷 우두머리와 끝까지 겨룬 횟수(TrailBossRules.Bouts). 기회 수를 정한다. 덧붙임 칸: 옛 저장은 0.</summary>
        public int BossFogBouts, BossThornsBouts;

        /// <summary>하루가 끝나면 "오늘" 기록을 비운다.</summary>
        public void ClearToday()
        {
            DayNextSlot = 0;
            DayFled.Clear();
            DayDowned.Clear();
            DayTrailsDone.Clear();
        }
        public List<EggData> Eggs = new List<EggData>();

        /// <summary>마을 의뢰 게시판에 붙은 의뢰(RequestRules). 버전 2 저장에 없던 칸이라 비어 있으면 Migrate가 채운다.</summary>
        public List<RequestData> Requests = new List<RequestData>();
        /// <summary>게시판에 마지막으로 새 의뢰를 붙인 날. 같은 날 다시 붙이지 않는다.</summary>
        public int RequestBoardDay;
        /// <summary>지금까지 마친 의뢰 수(게시판 아래 기록).</summary>
        public int RequestsDone;
        /// <summary>의뢰를 다른 의뢰로 바꾼 날(하루 한 번, RequestRules.Swap).</summary>
        public int RequestSwapDay;
        /// <summary>떠돌이 상인에게 산 물건(PeddlerSold 번호)이 어느 날 것인지. 날이 바뀌면 목록을 비운다.</summary>
        public int PeddlerSoldDay;
        /// <summary>오늘 상인에게 산 물건 번호. 같은 물건은 하루 한 번만 판다.</summary>
        public List<int> PeddlerSold = new List<int>();
        /// <summary>"상인이 왔어요" 알림을 띄운 날. 하루에 한 번만 알린다.</summary>
        public int PeddlerGreetDay;
        /// <summary>상인의 물건을 마지막으로 본 날(장터 창을 연 날). 오늘이면 "상인이 왔어요" 이름표를 띄우지 않는다. 덧붙임 칸: 옛 저장에는 0.</summary>
        public int PeddlerVisitDay;
        /// <summary>보상을 받은 수집 기록(MilestoneId 숫자). 한 번 받은 기록은 다시 받지 않는다.</summary>
        public List<int> ClaimedMilestones = new List<int>();
        /// <summary>실타래: 수집 기록으로만 모으는 꾸밈 재화(WardrobeRules). 버전을 올리지 않는 덧붙임 칸: 옛 저장에는 0.</summary>
        public int Threads;
        /// <summary>산 옷 색(WardrobeRules.Code = 부위 × 10 + 색). 기본 색(0)은 적지 않는다.</summary>
        public List<int> OwnedOutfits = new List<int>();
        /// <summary>입은 모자·목도리·웃옷 색 번호(0 = 기본).</summary>
        public int OutfitHat;
        public int OutfitScarf;
        public int OutfitShirt;
        /// <summary>입은 의상 세트(OutfitSet 숫자, 0 = 평상복)와 산 의상 세트. 버전을 올리지 않는 덧붙임 칸: 비어 있으면 Migrate가 채운다.</summary>
        public int OutfitSet;
        public List<int> OwnedOutfitSets = new List<int>();
        /// <summary>옷장이 생기기 전 받은 수집 기록의 실타래를 채웠는지(WardrobeRules.InitFromProgress). 0 = 아직.</summary>
        public int WardrobeVersion;
        /// <summary>멜로 산 리듬 화면 테두리(RhythmFrame 숫자). 퀘스트로 받는 것은 퀘스트 칸을 보므로 적지 않는다. 비어 있으면 Migrate가 채운다.</summary>
        public List<int> OwnedFrames = new List<int>();
        /// <summary>두른 테두리(RhythmFrame 숫자, 0 = 오페라 극장). 버전을 올리지 않는 덧붙임 칸.</summary>
        public int FrameWorn;
        /// <summary>퀘스트로 받았다고 알린 테두리(RhythmFrameRules.TakeNews). 같은 알림을 두 번 띄우지 않는다.</summary>
        public List<int> FramesTold = new List<int>();
        /// <summary>멜로 산 노트 이펙트(RhythmBurst 숫자). 테두리와 같은 방식의 덧붙임 칸.</summary>
        public List<int> OwnedBursts = new List<int>();
        /// <summary>쓰는 노트 이펙트(RhythmBurst 숫자, 0 = 꽃).</summary>
        public int BurstWorn;
        /// <summary>퀘스트로 받았다고 알린 이펙트(RhythmBurstRules.TakeNews).</summary>
        public List<int> BurstsTold = new List<int>();
        /// <summary>이웃 마음(♥) 수, NeighborId 숫자 순(FriendshipRules). 옛 저장에 없던 칸이라 비어 있으면 Migrate가 채운다.</summary>
        public List<int> NeighborHearts = new List<int>();
        /// <summary>들은 이웃 사연(NeighborRules.StoryIndex: 이웃 번호 × 3 + 사연 번호). 버전을 올리지 않는 덧붙임 칸: 비어 있으면 Migrate가 채운다.</summary>
        public List<int> HeardNeighborStories = new List<int>();

        /// <summary>목장 저녁 연주를 마지막으로 한 날(SerenadeRules). 하루 한 번만 연주한다.</summary>
        public int SerenadeDay;
        /// <summary>그날 연주한 악기. 이 악기를 좋아하는 괴물이 그날 기분이 좋다.</summary>
        public Instrument SerenadeInstrument;
        /// <summary>지금까지 저녁 연주를 한 횟수(수집 기록 "저녁 연주 10번").</summary>
        public int SerenadesDone;

        /// <summary>엔딩(첫 자장가 장면)을 보았는지(StoryRules.EndingDue). 버전을 올리지 않는 덧붙임 칸: 옛 저장에는 없어서 false로 읽힌다.</summary>
        public bool StoryEndingSeen;

        // ---- 별빛 숲(StarGroveRules). 버전을 올리지 않는 덧붙임 칸: 옛 저장에는 없어서 false·0으로 읽힌다. ----
        /// <summary>미루에게서 할머니 기록(별똥별 귀띔)을 들었다.</summary>
        public bool StarHintHeard;
        /// <summary>첫 별똥별에서 별 조각을 주웠다.</summary>
        public bool StarFragment;
        /// <summary>미루에게 별 조각을 보여 주고 전설("작은 빛을 단 라비가 길을 열었다")을 들었다.</summary>
        public bool StarLegendHeard;
        /// <summary>별자리 가락을 배웠다(전설 뒤 반딧불사슴 테이밍). 별똥별 곁에서 불면 별빛 숲이 열린다.</summary>
        public bool StarMelodyKnown;
        /// <summary>별빛 숲에 들어간 횟수.</summary>
        public int StarGroveVisits;
        /// <summary>천문대 마당에서 할머니의 관측 노트를 주웠다.</summary>
        public bool StarNoteFound;
        /// <summary>관측 노트를 미루에게 전했다(별빛 숲 이야기 끝).</summary>
        public bool StarNoteGiven;

        // ---- 폭풍매 퀘스트(StormQuestRules). 버전을 올리지 않는 덧붙임 칸: 옛 저장에는 없어서 false·0·null로 읽힌다. ----
        /// <summary>소소에게서 폭풍 속에서 노래하는 새 소문을 들었다.</summary>
        public bool StormRumorHeard;
        /// <summary>폭풍매 깃털을 주운 서식지(HabitatId 숫자).</summary>
        public List<int> StormFeathers = new List<int>();
        /// <summary>폭풍 방울을 만들었다(폭풍이 오는 날과 자리를 알려 준다).</summary>
        public bool StormBellMade;
        /// <summary>폭풍 날짜를 세기 시작한 날(방울을 만든 날, 테이밍한 뒤에는 테이밍한 날).</summary>
        public int StormFirstDay;
        /// <summary>마지막으로 폭풍 공연을 끝까지 한 날. 그날은 폭풍이 다시 오지 않는다.</summary>
        public int StormTriedDay;
        /// <summary>폭풍 공연으로 폭풍매를 테이밍했다(퀘스트 끝).</summary>
        public bool StormHawkTamed;

        // ---- 나래와 버섯고슴도치 퀘스트(NaraeSongRules). 버전을 올리지 않는 덧붙임 칸: 옛 저장에는 없어서 false·0·null로 읽힌다. ----
        /// <summary>다온에게서 밤마다 언덕에서 노랫소리가 들린다는 소문을 들었다.</summary>
        public bool NaraeRumorHeard;
        /// <summary>언덕에서 가락을 되불러 주어 나래가 나왔다.</summary>
        public bool NaraeMet;
        /// <summary>나래와 버섯고슴도치가 친구가 된 날(0 = 아직).</summary>
        public int NaraeFriendDay;
        /// <summary>나래의 노래를 들어 준 이웃(NeighborId 숫자).</summary>
        public List<int> NaraeAudience = new List<int>();
        /// <summary>첫 관객(다온) 앞에서 부른 날(0 = 아직). 나머지 이웃은 다음 날부터 부른다.</summary>
        public int NaraeFirstSongDay;
        /// <summary>마지막 무대 장면이 나왔다(퀘스트 끝, 별보다 크게 해금).</summary>
        public bool NaraeSongSeen;

        // ---- 부치지 못한 편지 퀘스트(UnsentLetterRules). 버전을 올리지 않는 덧붙임 칸: 옛 저장에는 없어서 0(아직 시작 안 함)으로 읽힌다. ----
        /// <summary>어디까지 왔는지(LetterStep 숫자).</summary>
        public int LetterStep;
        /// <summary>소소와 헤어진 날, 끝난 뒤에는 마친 날. 다음 날·며칠 뒤를 이것으로 잰다.</summary>
        public int LetterDay;

        // ---- 이야기 수첩(StoryJournalRules). 버전을 올리지 않는 덧붙임 칸: 옛 저장에는 없어서 빈 값으로 읽힌다. ----
        /// <summary>화면 구석에 띄운 이야기 번호 글자. 비어 있으면 진행 중인 첫 이야기, "-"면 띄우지 않음.</summary>
        public string JournalPin = string.Empty;
        /// <summary>수첩에서 읽은 단계("storm:2"). 지금 단계가 여기 없으면 "새 단서"로 보인다.</summary>
        public List<string> JournalSeen = new List<string>();

        // ---- 하모니 밴드(BandRules). 버전을 올리지 않는 덧붙임 칸: 옛 저장에는 없어서 Migrate가 빈 값으로 채운다. ----
        /// <summary>무대 자리마다 선 라비 Id(0 = 빈 자리). 길이는 BandRules.MaxSeats.</summary>
        public List<int> BandSeats = new List<int>();
        /// <summary>마지막으로 고른 공연 곡(BandSongId 숫자).</summary>
        public int BandSong;
        /// <summary>공연을 마지막으로 한 날. 하루 한 번만 공연한다.</summary>
        public int ConcertDay;
        /// <summary>지금까지 공연한 횟수.</summary>
        public int ConcertsDone;
        /// <summary>한 번이라도 이룬 궁합(BandCombo 숫자). 무대 창 궁합 목록에서 찾은 것과 못 찾은 것을 나눈다.</summary>
        public List<int> FoundCombos = new List<int>();
        /// <summary>공연 기록(곡 × 난이도, BandRecords). 덧붙임 칸.</summary>
        public List<BandRecord> BandRecords = new List<BandRecord>();
        /// <summary>마지막으로 고른 공연 난이도(BandDifficulty 숫자).</summary>
        public int BandDifficultyPick; // 새 게임은 쉬움부터(처음 치는 사람 기준). 옛 저장에는 고른 값이 적혀 있어 그대로다
        /// <summary>공연 키 수(4·6·8). 읽을 때는 BandChart.PickedKeys를 거친다: 0(고른 적 없음, 예전 "난이도대로")은 4키. 노트 양은 난이도가 정한다.</summary>
        public int BandKeyPick;
        /// <summary>공연 노트가 내려오는 속도(%, BandNoteSpeed.Steps). 노래 빠르기와는 상관없다. 덧붙임 칸(옛 저장은 보통 100).</summary>
        public int BandNoteSpeed = BrambleSong.Logic.BandNoteSpeed.Normal;
        /// <summary>
        /// 긴 곡을 짧게(BandShortSongs) 치기로 골랐으면 true. 처음은 전체. 짧은 버전이 없는 곡에는 상관없다. 덧붙임 칸.
        /// 예전 칸 BandFullSongs(처음 값 짧게)는 읽지 않는다: 거기 적힌 "짧게"는 고른 것인지 처음 값 그대로인지 알 수 없다.
        /// </summary>
        public bool BandShortPick;
        /// <summary>마지막으로 켠 챌린지 수식어(BandModifier 비트).</summary>
        public int BandModifierPick;
        /// <summary>이번 주 공연 의뢰(BandWeeklyRules). 처음 무대 창을 열 때 정해진다. null이면 아직 없음.</summary>
        public BandWeeklyData BandWeekly;
        /// <summary>연습할 부분(0.1초 칸)과 그 부분을 고른 곡(−1 = 아직 없음). 다른 곡이면 곡 전체로 시작한다(BandPracticeRange). 예전 마디 칸은 쓰지 않는다.</summary>
        public int BandPracticeSong = -1;
        public int BandPracticeFromTenths;
        public int BandPracticeToTenths;
        /// <summary>연습을 다 치고 나면 처음부터 다시 할지.</summary>
        public bool BandPracticeLoop = true;
        /// <summary>내 공연 순위표(LocalBandLeaderboard, 곡 × 난이도마다 상위 5개). 덧붙임 칸.</summary>
        public List<BandBoardEntry> BandBoard = new List<BandBoardEntry>();
        /// <summary>목장 합주(RanchJamRules) 여부를 마지막으로 정한 날. 하루 한 번만 정한다.</summary>
        public int RanchJamDay;
        /// <summary>목장 합주에서 들은 궁합 힌트(무대 창 궁합 탭). 덧붙임 칸.</summary>
        public List<JamHint> JamHints = new List<JamHint>();
        /// <summary>한 번이라도 이룬 특별 궁합(BandSpecialCombo.Id). 테마곡이 열린다(BandSongUnlocks). 덧붙임 칸.</summary>
        public List<int> FoundSpecialCombos = new List<int>();
        /// <summary>열린 완성곡 꾸미기(곡마다 끈 무대 반주 파트, BandSongStyleRules). 덧붙임 칸.</summary>
        public List<BandSongStyle> BandSongStyles = new List<BandSongStyle>();
        /// <summary>노래 언어 버전이 있는 곡의 열린 버전과 고른 버전(BandSongVersions). 덧붙임 칸.</summary>
        public List<BandSongVersionState> BandSongVersions = new List<BandSongVersionState>();
        /// <summary>하트를 누른 공연 곡(BandSongId 숫자, SongFinderRules). 덧붙임 칸.</summary>
        public List<int> BandFavorites = new List<int>();
        /// <summary>처음부터 하트를 켜 준 곡(BandSongId 숫자, StarterHearts). 끈 하트를 다시 켜지 않게 적어 둔다. 덧붙임 칸.</summary>
        public List<int> BandHeartsGiven = new List<int>();
        /// <summary>들어 본 공연 곡과 언어 버전(BandSongId 숫자, NewSongRules). 열렸는데 여기 없으면 NEW. 덧붙임 칸.</summary>
        public List<int> SongsHeard = new List<int>();
        /// <summary>SongsHeard를 쓰기 시작했는지. 옛 저장은 그때 열려 있던 곡을 모두 들은 것으로 적고 켠다.</summary>
        public bool SongsHeardReady;
        /// <summary>최근에 친 공연 곡(BandSongId 숫자, 방금 친 곡이 앞). 덧붙임 칸.</summary>
        public List<int> BandRecents = new List<int>();
        /// <summary>음악 플레이어 재생 목록(BandSongId 숫자, 언어 버전은 버전 번호). 비어 있으면 가진 노래를 모두 튼다. 덧붙임 칸.</summary>
        public List<int> PlayerSongs = new List<int>();
        /// <summary>음악 플레이어 재생 방식(PlayerMode 숫자)과 위쪽 칸 모습(PlayerView 숫자). 덧붙임 칸.</summary>
        public int PlayerMode, PlayerView;
        /// <summary>동료가 연주에 신난 날(CompanionMusicRules). 동료마다 하루 한 번만 신나게 막는다. 덧붙임 칸.</summary>
        public int CompanionExcitedDay;
        /// <summary>CompanionExcitedDay에 신난 동료 Id. 날이 바뀌면 비운다. 덧붙임 칸.</summary>
        public List<int> CompanionExcitedIds = new List<int>();
        // ── 목장 일(RanchWorkRules). 모두 덧붙임 칸: 옛 저장은 비어 있게 읽히고 Migrate가 null만 채운다 ──
        /// <summary>노래 기운(0~RanchWorkRules.EnergyCap). 테이밍·덤불·공연·저녁 연주로 차고 작업대가 쓴다.</summary>
        public int SongEnergy;
        /// <summary>고른 부름 가락(CallSong.Id). 비었거나 없는 이름이면 그 악기의 첫 가락.</summary>
        public string CallSong = "";
        /// <summary>창고의 부품 수(RanchPart 숫자 자리).</summary>
        public List<int> RanchParts = new List<int>();
        /// <summary>지어 둔 작업대.</summary>
        public List<RanchStation> RanchStations = new List<RanchStation>();
        /// <summary>오늘 아침 먹이를 못 먹어 일을 쉬는 라비 Id.</summary>
        public List<int> RanchHungryIds = new List<int>();
        /// <summary>차려 둔 마중 자리(WelcomeRules). 옛 저장에는 없어 빈 목록으로 시작한다.</summary>
        public List<WelcomeSpot> WelcomeSpots = new List<WelcomeSpot>();
        /// <summary>챙겨 둔 나들이 채비(OutingItem 숫자). 옛 저장에는 없어 빈 목록으로 시작한다.</summary>
        public List<int> OutingItems = new List<int>();
        /// <summary>만들어 둔 채비 수(자리 = OutingItem 숫자). 쓰지 않은 것은 다음 나들이에도 남는다.</summary>
        public List<int> OutingStock = new List<int>();
        /// <summary>간식을 마지막으로 나눠 먹은 날과 그날 횟수(OutingRules.SnackPerDay).</summary>
        public int OutingSnackDay, OutingSnacks;

        public DexEntry DexFor(string speciesId)
        {
            foreach (var d in Dex) if (d.SpeciesId == speciesId) return d;
            var e = new DexEntry { SpeciesId = speciesId };
            Dex.Add(e);
            return e;
        }

        public MonsterInstance FindMonster(int id)
        {
            foreach (var m in Ranch) if (m.Id == id) return m;
            return null;
        }

        /// <summary>괴물을 목장에서 빼고 동료 목록에서도 지운다(판매 등).</summary>
        public bool RemoveMonster(int id)
        {
            var m = FindMonster(id);
            if (m == null) return false;
            Ranch.Remove(m);
            CompanionIds.Remove(id);
            return true;
        }

        /// <summary>동료 고르기. 칸이 차 있거나 아직 새끼면 false.</summary>
        public bool ToggleCompanion(int id)
        {
            if (CompanionIds.Remove(id)) return true;
            var m = FindMonster(id);
            if (CompanionIds.Count >= CompanionSlots || m == null || LabiGrowthRules.IsKid(m)) return false;
            CompanionIds.Add(id);
            return true;
        }
    }

    public static class SaveMigrator
    {
        /// <summary>옛 버전 저장을 지금 형식으로 옮긴다. 지금보다 새 버전이면 건드리지 않고 false.</summary>
        public static bool Migrate(SaveData data)
        {
            if (data.Version > SaveData.CurrentVersion) return false;
            // 버전 1 → 2: 오늘 진행(시간대, 달아난 괴물, 쓰러진 동료)을 저장하기 시작했다. 옛 저장은 그날 아침부터.
            if (data.Version <= 1)
            {
                data.DayNextSlot = 0;
                data.DayFled = new List<string>();
                data.DayDowned = new List<int>();
                data.Version = 2;
            }
            // 버전 2 → 3: 서식지 흔적 길(하루 한 번)을 저장하기 시작했다. 옛 저장은 오늘 끝낸 흔적 길이 없다.
            if (data.Version <= 2)
            {
                data.DayTrailsDone = new List<int>();
                data.HeardSongs = new List<int>();
                data.KnownSongs = new List<int>();
                data.Version = 3;
            }
            if (data.Ranch == null) data.Ranch = new List<MonsterInstance>();
            if (data.CompanionIds == null) data.CompanionIds = new List<int>();
            if (data.OwnedInstruments == null || data.OwnedInstruments.Count == 0) data.OwnedInstruments = new List<Instrument> { Instrument.Flute };
            if (data.BuildingLevels == null || data.BuildingLevels.Count == 0) data.BuildingLevels = SaveData.NewBuildingLevels();
            // 악기 등급·소리 버전 칸(비어 있으면 1등급·나무로 읽는다). 빠져 있어 null 저장에서 등급을 올리면 멈출 수 있었다(SaveMigrateFieldsTests).
            if (data.InstrumentGrades == null) data.InstrumentGrades = new List<int>();
            if (data.InstrumentVersions == null) data.InstrumentVersions = new List<int>();
            if (data.Materials == null) data.Materials = new List<int>();
            if (data.GatheredSpots == null) data.GatheredSpots = new List<int>();
            if (data.Dex == null) data.Dex = new List<DexEntry>();
            if (data.CompletedSets == null) data.CompletedSets = new List<int>();
            if (data.Eggs == null) data.Eggs = new List<EggData>();
            // 의뢰 게시판 칸은 옛 저장에 없다: 빈 게시판으로 시작하면 다음에 마을에 오면 붙는다.
            if (data.Requests == null) data.Requests = new List<RequestData>();
            if (data.RequestsDone < 0) data.RequestsDone = 0;
            if (data.PeddlerSold == null) data.PeddlerSold = new List<int>();
            if (data.ClaimedMilestones == null) data.ClaimedMilestones = new List<int>();
            if (data.OwnedOutfits == null) data.OwnedOutfits = new List<int>();
            if (data.OwnedOutfitSets == null) data.OwnedOutfitSets = new List<int>();
            if (data.OwnedFrames == null) data.OwnedFrames = new List<int>();
            if (data.FramesTold == null) data.FramesTold = new List<int>();
            if (data.OwnedBursts == null) data.OwnedBursts = new List<int>();
            if (data.BurstsTold == null) data.BurstsTold = new List<int>();
            if (data.OwnedTools == null) data.OwnedTools = new List<int>();
            if (data.NeighborHearts == null) data.NeighborHearts = new List<int>();
            if (data.HeardNeighborStories == null) data.HeardNeighborStories = new List<int>();
            if (data.DayFled == null) data.DayFled = new List<string>();
            if (data.DayDowned == null) data.DayDowned = new List<int>();
            if (data.DayTrailsDone == null) data.DayTrailsDone = new List<int>();
            if (data.HeardSongs == null) data.HeardSongs = new List<int>();
            if (data.KnownSongs == null) data.KnownSongs = new List<int>();
            if (data.BandSeats == null) data.BandSeats = new List<int>();
            if (data.FoundCombos == null) data.FoundCombos = new List<int>();
            if (data.JamHints == null) data.JamHints = new List<JamHint>();
            if (data.NaraeAudience == null) data.NaraeAudience = new List<int>();
            if (data.StormFeathers == null) data.StormFeathers = new List<int>();
            if (data.JournalSeen == null) data.JournalSeen = new List<string>();
            if (data.FoundSpecialCombos == null) data.FoundSpecialCombos = new List<int>();
            if (data.BandSongStyles == null) data.BandSongStyles = new List<BandSongStyle>();
            if (data.BandSongVersions == null) data.BandSongVersions = new List<BandSongVersionState>();
            if (data.BandFavorites == null) data.BandFavorites = new List<int>();
            if (data.BandHeartsGiven == null) data.BandHeartsGiven = new List<int>();
            if (data.SongsHeard == null) data.SongsHeard = new List<int>();
            if (data.BandRecents == null) data.BandRecents = new List<int>();
            if (data.PlayerSongs == null) data.PlayerSongs = new List<int>();
            if (data.BandRecords == null) data.BandRecords = new List<BandRecord>();
            // 노래 빠르기를 바꾸던 기능을 없앴다: 단계별 기록은 하나로 모으고, 없앤 도전 "빠르게"는 끈다.
            BrambleSong.Logic.BandRecords.MergeOldTempos(data.BandRecords);
            data.BandModifierPick = BandModifiers.KeepAvailable(data.BandModifierPick);
            BandWeeklyRules.ReplaceRemovedModifier(data.BandWeekly);
            if (data.BandBoard == null) data.BandBoard = new List<BandBoardEntry>();
            if (data.CompanionExcitedIds == null) data.CompanionExcitedIds = new List<int>();
            if (data.OpenHabitats == null) data.OpenHabitats = new List<int>();
            if (data.ZoneMemories == null) data.ZoneMemories = new List<ZoneMemory>();
            if (data.RanchParts == null) data.RanchParts = new List<int>();
            if (data.RanchStations == null) data.RanchStations = new List<RanchStation>();
            if (data.RanchHungryIds == null) data.RanchHungryIds = new List<int>();
            if (data.WelcomeSpots == null) data.WelcomeSpots = new List<WelcomeSpot>();
            if (data.OutingItems == null) data.OutingItems = new List<int>();
            if (data.OutingStock == null) data.OutingStock = new List<int>();
            data.WelcomeSpots.RemoveAll(w => w == null || string.IsNullOrEmpty(w.SpeciesId) || MonsterCatalog.Get(w.SpeciesId) == null);
            if (data.SongEnergy < 0) data.SongEnergy = 0;
            // 암수가 생기기 전 저장: 같은 종 두 마리면 짝이 맞게 정해 준다. 자라는 중 칸은 0이라 모두 다 큰 라비다.
            LabiGrowthRules.FillMissingGenders(data);
            // 목동 레벨이 생기기 전 저장: 이미 한 일(친구 종·공연·의뢰·가락)로 경험치를 어림해 채운다(한 번만).
            ShepherdLevelRules.InitFromProgress(data);
            // 옷장이 생기기 전 저장: 이미 받은 수집 기록의 실타래를 한 번만 채운다.
            WardrobeRules.InitFromProgress(data);
            if (data.DayNextSlot < 0 || data.DayNextSlot > 4) data.DayNextSlot = 0;
            data.Version = SaveData.CurrentVersion;
            return true;
        }
    }
}
