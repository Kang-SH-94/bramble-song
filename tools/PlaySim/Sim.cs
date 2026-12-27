// 역할: 가상 플레이어 한 명의 한 판(여러 날)을 규칙 코드(Logic)로 돌리고 날마다 기록을 남긴다.
// 붙이는 곳: 없음(콘솔 도구 tools/PlaySim). Program이 성향·씨앗마다 부른다.
// 쓰는 진짜 규칙: 라비 표(MonsterCatalog), 출현 조건(EncounterRules.Eligibility·LevelAllows), 날씨(DayRules),
//   구역 지도(HabitatCatalog.Zone), 사건(HabitatEventRules.Plan·보상), 레벨(ShepherdLevelRules), 서식지 열림(HabitatUnlockRules),
//   건물·악기 값(BuildingRules), 덤불·재료 자리 양(BuildingRules.Gather·ZoneGatherRules), 의뢰(RequestRules), 곡 만들기(SongRules),
//   라비 부르기(CallSession·CallTraitRules: 좋아하는 악기가 없으면 못 부름, 놀라면 달아남), 편지·나래 이야기(UnsentLetterRules·NaraeSongRules),
//   공연 멜(BandRules.BaseCoins), 밤 산물·알(DayFlow.EndDay), 목장 칸(VillageRules), 먹이(RanchRules.Feed).
// 어림한 것(코드 밖, 사람 손): 숨은 라비를 찾을 확률, 부르기에서 손을 떼는 빠르기, 테이밍 성공 확률, 사나운 라비 이기기, 사건 끝내기, 걸린 시간(분).
using System;
using System.Collections.Generic;
using System.Linq;
using BrambleSong.Logic;

sealed class DayLog
{
    public int Day;
    public int Level;
    public int Exp;
    public int Coins;
    public int Species;
    public int NewToday;
    public int RepeatTames;
    public int Attempts;
    public int SlotsUsed;
    /// <summary>그 시간대·구역에 숨은 라비가 아예 없던 구역 방문 수.</summary>
    public int EmptyVisits;
    /// <summary>들어간 구역 수, 아직 아무도 못 만난 서식지에 들어간 수와 그때 만난 수.</summary>
    public int ZoneVisits, FirstVisits, FirstMet;
    /// <summary>숨은 라비가 이미 친구인 종이었던 방문 수.</summary>
    public int KnownOnlyVisits;
    /// <summary>숨은 라비가 아직 없는 악기를 좋아해서 부를 수 없던 방문 수, 부르다 놀라 달아난 수.</summary>
    public int NoInstrument, CallFled, Calls;
    /// <summary>목동 레벨이 모자라 테이밍을 시작할 수 없던 라비.</summary>
    public int TooHard;
    /// <summary>오늘 하루 어느 열린 서식지·시간대에도 못 잡은 종이 나올 수 없었다(갈 곳이 없는 날).</summary>
    public bool NoNewPossible;
    public int MatGained;
    public int MatSpent;
    public int MatStock;
    public int CoinsGained;
    public int CoinsSpent;
    public int RanchFullLost;
    /// <summary>그 가운데 목장에 없는 종(정말 아까운 것).</summary>
    public int RanchFullLostNew;
    /// <summary>하루 끝에 게시판에 남은 의뢰: 지금 열린 곳에서 안 나는 재료, 재료가 모자람, 못 데려온 라비, 그 밖.</summary>
    public int StuckNoSource, StuckMaterial, StuckLabi, StuckOther, RequestsDone;
    /// <summary>목장 2단계를 짓지 못하게 막은 것(멜, 재료, 부품).</summary>
    public string Ranch2Missing;
    public double Minutes;
    public List<string> Notes = new List<string>();
    /// <summary>레벨은 됐는데 다른 조건(악기·곡·동료) 때문에 못 여는 서식지와 빠진 조건.</summary>
    public string Blocked;
    public int OpenCount;
}

sealed class SimConfig
{
    /// <summary>못 잡은 라비가 뽑힐 무게(게임은 2, 목장 스레드가 4로 바꾸려 함).</summary>
    public int UntamedWeight = 2;
    /// <summary>날씨·출현 씨앗을 밀어 다른 날씨 흐름을 본다(0 = 실제 게임과 같은 날짜).</summary>
    public int DayOffset;
    public RanchWorkModel RanchWork;
    public bool Tutorial = true;
    /// <summary>조정안 시험: 하프를 공방 1단계에서 만들 수 있게(샘가 열림이 멜에 막히지 않게).</summary>
    public bool HarpAtWorkshop1;
    /// <summary>조정안 시험: 공방2·하프 멜 값 배율(1 = 지금).</summary>
    public double HarpPathCoinScale = 1;
    /// <summary>조정안 시험: 목장이 가득하면 결과 창에서 겹치는 라비를 풀어 준다(누구나).</summary>
    public bool ReleaseWhenFull;
    /// <summary>아침 라비 소식(LabiNewsRules, PR 479)을 쓴다: 소식 속 라비는 그 서식지·시간대에 흔적 무게, 꼼꼼 성향은 그 자리로 간다.</summary>
    public bool UseNews = true;
}

sealed class Sim
{
    readonly Persona p;
    readonly SimConfig cfg;
    readonly Random rng;
    public readonly SaveData Save = new SaveData();
    public readonly List<DayLog> Days = new List<DayLog>();
    public readonly Dictionary<string, int> FirstDay = new Dictionary<string, int>();
    public readonly Dictionary<string, int> TameCount = new Dictionary<string, int>();
    public readonly int[] MatIn = new int[CraftMaterials.Count];
    public readonly int[] MatOut = new int[CraftMaterials.Count];
    public double TotalMinutes;
    public readonly List<(int day, string id)> TameLog = new List<(int, string)>();
    public RanchWorkModel RanchWork { get { return cfg.RanchWork; } }
    static readonly Dictionary<HabitatSpec, HabitatLayout> Layouts = new Dictionary<HabitatSpec, HabitatLayout>();
    DayLog today;
    bool companionChosen;

    // 걸린 시간 어림(분): 친구 테스트 7일 49분에 맞췄다(구역 하나 ~1.3분, 테이밍 한 판 ~1.5분, 마을 한 바퀴 ~1.5분).
    const double MinZone = 1.3, MinTame = 0.7, MinFierce = 1.5, MinEvent = 0.8, MinVillage = 1.5, MinConcertMenu = 0.7;

    public Sim(Persona persona, SimConfig config, int seed)
    {
        p = persona; cfg = config; rng = new Random(seed);
        Save.HabitatUnlock = (int)(config.Tutorial ? HabitatUnlockMode.Tutorial : HabitatUnlockMode.Skipped);
        if (!config.Tutorial) { Save.OpenHabitats.Add((int)HabitatId.Spring); }
        cfg.RanchWork?.Reset();
    }

    sealed class R : IRandom { readonly Random r; public R(Random r) { this.r = r; } public double NextDouble() { return r.NextDouble(); } }

    int GameDay { get { return Save.Day + cfg.DayOffset; } }
    Weather TodayWeather { get { return Save.Day <= 1 ? Weather.Sun : DayRules.WeatherOf(GameDay); } }
    int Level { get { return ShepherdLevelRules.Level(Save); } }

    public void Run(int days)
    {
        for (int d = 0; d < days; d++) PlayDay();
    }

    /// <summary>하루 시간대 수(아침·낮·저녁·밤).</summary>
    const int TimeSlots = (int)TimeSlot.Night + 1;

    void PlayDay()
    {
        today = new DayLog { Day = Save.Day };
        today.NoNewPossible = !AnyNewPossibleToday();

        Village(morning: true);
        news = cfg.UseNews ? LabiNewsRules.Today(Save) : null; // 오두막 아침 알림과 같은 때(마을 아침 일을 마친 뒤)
        Quests(TimeSlot.Morning);
        int slots = p.SlotsPerDay;
        for (int s = 0; s < TimeSlots; s++)
        {
            var time = (TimeSlot)s;
            // 평소 하던 만큼 다 나갔어도, 게임이 "다음 나들이가 밤이에요"라고 알려 주면(할 일 줄·알림·자기 확인) 이야기를 이어 갈 사람은 한 번 더 나간다.
            if (s >= slots && !(NaraeNightRules.Hint(Save, s) == NightHint.Next && rng.NextDouble() < p.QuestDone)) break;
            var (h, z) = GuestDestination(time) ?? PickDestination(time);
            // 나래의 언덕: 이야기를 아는 밤에는 빈터 1구역으로 간다.
            if (NaraeSongRules.SingsHere(Save, NaraeSongRules.HillHabitat, NaraeSongRules.HillZone, time) && (s >= slots || rng.NextDouble() < p.QuestDone))
            {
                (h, z) = (NaraeSongRules.HillHabitat, NaraeSongRules.HillZone);
                NaraeSongRules.Meet(Save);
                NaraeSongRules.Befriend(Save);
            }
            if (z < 0) continue;
            Visit(h, z, time);
            today.SlotsUsed++;
        }
        Village(morning: false);
        Quests(TimeSlot.Evening);

        // 밤: 목장 산물·알 깨기·날짜 넘기기(진짜 DayFlow).
        int[] before = Save.Materials.ToArray();
        var rep = DayFlow.EndDay(Save, new R(rng));
        for (int i = 0; i < rep.Produce.Length; i++) { MatIn[i] += rep.Produce[i]; today.MatGained += rep.Produce[i]; }
        cfg.RanchWork?.Night(Save, today, MatIn, MatOut);

        today.Level = Level;
        today.Exp = Save.ShepherdExp;
        today.Coins = Save.Coins;
        today.Species = Save.Dex.Count(e => e.Caught);
        today.MatStock = Save.Materials.Sum();
        today.OpenCount = OpenHabitats().Count;
        foreach (var r in Save.Requests)
        {
            if (r.Kind == RequestKind.DeliverMaterial)
            {
                if (!OpenHabitats().Any(h => BuildingRules.MaterialsOf(h).Contains(r.Material))) today.StuckNoSource++;
                else today.StuckMaterial++;
            }
            else if (r.Kind == RequestKind.ShowMonster) today.StuckLabi++;
            else today.StuckOther++;
        }
        if (Save.LevelOf(BuildingId.Ranch) == 1)
        {
            var c = Cost(BuildingId.Ranch, 2);
            var miss = new List<string>();
            if (Save.Coins < c.Coins) miss.Add("멜");
            string[] names = { "나무", "갈대", "돌", "이끼", "송곳니", "솜털", "비늘", "노래 결정" };
            foreach (var m in c.Materials) if (Save.MaterialCount(m.Kind) < m.Amount) miss.Add(names[(int)m.Kind]);
            if (cfg.RanchWork != null && !cfg.RanchWork.CanPayParts(c)) miss.Add("부품");
            today.Ranch2Missing = string.Join("+", miss);
        }
        today.Blocked = BlockedNote();
        today.Minutes += MinVillage * 2;
        TotalMinutes += today.Minutes;
        Days.Add(today);
    }

    // ---------------- 마을 ----------------

    void Village(bool morning)
    {
        HabitatUnlockRules.Refresh(Save, null);
        if (morning)
        {
            RequestRules.Refill(Save);
            cfg.RanchWork?.Morning(Save, rng);
            SetCompanions();
            Feed();
        }
        if (p.DoesRequests && rng.NextDouble() < p.RequestDone) DoRequests();
        if (rng.NextDouble() < p.ClaimDone) ClaimMilestones();
        Build();
        CraftSongs();
        if (morning) { InviteLabi(); PackOuting(); }
        if (morning && rng.NextDouble() < p.SongDone) SingTodaySong();
        if (!morning && rng.NextDouble() < p.SerenadeDone) Serenade();
        if (rng.NextDouble() < p.BreedDone) Breed();
        if (!morning && rng.NextDouble() < p.ConcertChance) Concert();
        HabitatUnlockRules.Refresh(Save, null);
    }

    void Feed()
    {
        int fed = 0;
        foreach (var m in Save.Ranch.OrderByDescending(m => Spec(m).Grade))
        {
            if (fed >= p.FeedCount) break;
            if (Save.Coins < 25) break; // 짓기 돈은 남긴다
            int c = Save.Coins;
            // 12-25 좋아하는 먹이(+2)가 생겨 가상 플레이어도 그 먹이를 준다(꿀 5멜이 제일 비쌈).
            if (RanchRules.Feed(m, RanchRules.FavoriteFood(m.SpeciesId), Save.Day, ref c, Save.LevelOf(BuildingId.Pantry)) == FeedResult.Fed)
            {
                Spend(Save.Coins - c); Paid("먹이", Save.Coins - c); Save.Coins = c; fed++;
            }
        }
    }

    void DoRequests()
    {
        // 먹이 의뢰가 붙어 있으면 평소에 먹이를 안 주는 사람도 그만큼은 준다(가장 싼 먹이).
        foreach (var r in Save.Requests)
        {
            if (r.Kind != RequestKind.FeedMonsters) continue;
            foreach (var m in Save.Ranch)
            {
                if (RequestRules.CanComplete(Save, r)) break;
                int c = Save.Coins;
                if (RanchRules.Feed(m, Food.Berry, Save.Day, ref c, Save.LevelOf(BuildingId.Pantry)) != FeedResult.Fed) continue;
                Spend(Save.Coins - c); Paid("먹이", Save.Coins - c); Save.Coins = c;
            }
        }
        foreach (var r in Save.Requests.ToList())
        {
            if (!RequestRules.CanComplete(Save, r)) continue;
            // 짓기에 쓸 재료는 남긴다(꼼꼼한 사람은 재료 의뢰를 다음 건물 값보다 남을 때만).
            if (r.Kind == RequestKind.DeliverMaterial && p.Route == Route.Smart && Save.MaterialCount(r.Material) - r.Amount < NeedFor(r.Material)) continue;
            int[] mats = Save.Materials.ToArray();
            int c0 = Save.Coins;
            int lv = Level;
            if (RequestRules.Complete(Save, r)) // 경험치도 이 안에서 준다(여기서 또 더하면 두 배가 된다)
            {
                TrackMaterialDelta(mats);
                Count("의뢰", Save.Coins - c0);
                today.RequestsDone++;
                Note(lv);
            }
        }
        // 못 끝낸 의뢰 하나를 다른 의뢰로 바꾼다(하루 한 번, 이 단추를 아는 사람만).
        if (Save.Requests.Count > 0 && rng.NextDouble() < p.SwapChance) RequestRules.Swap(Save, Save.Requests[0]);
    }

    // 짓는 차례: 튜토리얼 필수(목장1·공방1·하프) → 무대1 → 공방2·북(늪) → 목장2 → 나머지. 게임에서 지을 수 있는 건물만(VillageRules.VisibleBuildings).
    static readonly (BuildingId b, int lv)[] BuildOrder =
    {
        (BuildingId.Ranch, 1), (BuildingId.Workshop, 1), (BuildingId.Stage, 1), (BuildingId.Workshop, 2),
        (BuildingId.Nursery, 1), (BuildingId.Ranch, 2), (BuildingId.Stage, 2), (BuildingId.Workshop, 3), (BuildingId.Nursery, 2),
        (BuildingId.Ranch, 3), (BuildingId.Stage, 3), (BuildingId.Nursery, 3),
    };
    // 오두막 상점에서 사고 싶어 하는 차례(진짜 값·레벨 조건은 GearShopRules).
    static readonly ShopItem[] WishOrder = { ShopItem.Boots, ShopItem.CompanionSlot, ShopItem.Bag, ShopItem.Cloak, ShopItem.EchoBell, ShopItem.MusicStand, ShopItem.TuningFork, ShopItem.SongOrgel };

    (BuildingId b, int lv)? NextBuild()
    {
        foreach (var (b, lv) in BuildOrder)
            if (Save.LevelOf(b) == lv - 1) return (b, lv);
        return null;
    }

    /// <summary>차례대로 보되, 앞 건물이 재료(아직 못 얻는 비늘 등)에 막혔으면 뒤의 지을 수 있는 것을 짓는다(사람도 그렇게 한다).</summary>
    IEnumerable<(BuildingId b, int lv)> Buildable()
    {
        foreach (var (b, lv) in BuildOrder)
            if (Save.LevelOf(b) == lv - 1) yield return (b, lv);
    }

    int NeedFor(CraftMaterial m)
    {
        var nb = NextBuild();
        if (nb == null) return 0;
        var cost = Cost(nb.Value.b, nb.Value.lv);
        foreach (var mc in cost.Materials) if (mc.Kind == m) return mc.Amount;
        return 0;
    }

    BuildCost Cost(BuildingId b, int lv)
    {
        if (cfg.RanchWork != null) cfg.RanchWork.RanchLevelNow = Save.LevelOf(BuildingId.Ranch);
        var c = BuildingRules.CostToReach(b, lv);
        if (b == BuildingId.Workshop && lv == 2 && cfg.HarpPathCoinScale != 1) c = new BuildCost { Coins = (int)Math.Round(c.Coins * cfg.HarpPathCoinScale), Materials = c.Materials, Parts = c.Parts };
        return cfg.RanchWork != null ? cfg.RanchWork.AdjustCost(c, lv) : c;
    }

    void Build()
    {
        for (int guard = 0; guard < 6; guard++)
        {
            bool did = false;
            // 악기: 북(공방1), 하프(공방2). 서식지 열림 조건이라 먼저 만든다.
            foreach (var inst in VillageRules.CraftableInstruments)
            {
                if (Save.OwnedInstruments.Contains(inst)) continue;
                int needWs = cfg.HarpAtWorkshop1 && inst == Instrument.Harp ? 1 : BuildingRules.WorkshopLevelFor(inst);
                if (Save.LevelOf(BuildingId.Workshop) < needWs) continue;
                var cost = BuildingRules.InstrumentCost(inst);
                if (inst == Instrument.Harp && cfg.HarpPathCoinScale != 1) cost = new BuildCost { Coins = (int)Math.Round(cost.Coins * cfg.HarpPathCoinScale), Materials = cost.Materials, Parts = cost.Parts };
                // 튜토리얼 악기(북)는 원재료 그대로, 그 뒤 악기(하프)부터 부품을 받는다.
                if (cfg.RanchWork != null && inst != Instrument.Drum) cost = cfg.RanchWork.AdjustCost(cost, 2);
                if (!CanPay(cost)) continue;
                Pay(cost);
                Paid("악기", cost.Coins);
                Save.OwnedInstruments.Add(inst);
                today.Notes.Add(InstName(inst) + " 만듦");
                did = true;
            }
            bool saving = false;
            foreach (var (b, lv) in Buildable().ToList())
            {
                var cost = Cost(b, lv);
                if (!CanPay(cost))
                {
                    // 재료는 다 있고 멜만 모자라면, 모으는 사람은 다른 데 쓰지 않고 기다린다.
                    if (BuildingRules.HasItems(Save, cost) && rng.NextDouble() < p.Saves) { saving = true; break; }
                    continue;
                }
                Pay(cost);
                Save.SetLevel(b, lv);
                today.Notes.Add(BuildName(b) + lv);
                Paid("짓기", cost.Coins);
                did = true;
                break;
            }
            if (!did && !saving) did = Shop();
            if (!did) break;
        }
    }

    bool CanPay(BuildCost c)
    {
        if (Save.Coins < c.Coins) return false;
        foreach (var m in c.Materials) if (Save.MaterialCount(m.Kind) < m.Amount) return false;
        if (cfg.RanchWork != null && !cfg.RanchWork.CanPayParts(c)) return false;
        // 목장 일을 끈 판: 게임 부품 값(BuildCost.Parts)은 모을 길이 없으니 그대로 막힌다.
        if (cfg.RanchWork == null && !BuildingRules.HasItems(Save, c)) return false;
        return true;
    }

    void Pay(BuildCost c)
    {
        Spend(c.Coins);
        Save.Coins -= c.Coins;
        foreach (var m in c.Materials)
        {
            Save.AddMaterial(m.Kind, -m.Amount);
            MatOut[(int)m.Kind] += m.Amount;
            today.MatSpent += m.Amount;
        }
        cfg.RanchWork?.PayParts(c);
    }

    void Spend(int coins) { today.CoinsSpent += coins; }

    /// <summary>멜을 어디에 썼는지 나눠 센다.</summary>
    public readonly Dictionary<string, int> CoinSinks = new Dictionary<string, int>();
    void Paid(string sink, int coins) { CoinSinks[sink] = CoinSinks.TryGetValue(sink, out var c) ? c + coins : coins; }

    /// <summary>오두막 상점에서 갖고 싶은 것 하나를 사거나, 살 수 있는 악기 다듬기를 한다. 튜토리얼 악기를 만들기 전에는 신발만.</summary>
    bool Shop()
    {
        int c0 = Save.Coins;
        foreach (var item in WishOrder)
        {
            if (item != ShopItem.Boots && !Save.OwnedInstruments.Contains(Instrument.Harp)) break;
            if (GearShopRules.Buy(Save, item) != BuyResult.Bought) continue;
            Spend(c0 - Save.Coins);
            Paid("상점", c0 - Save.Coins);
            today.Notes.Add("산 것 " + item);
            return true;
        }
        foreach (var inst in Save.OwnedInstruments.ToList())
        {
            int[] mats = Save.Materials.ToArray();
            if (BuildingRules.RefineInstrument(Save, inst) != UpgradeResult.Done) continue;
            TrackMaterialDelta(mats);
            Spend(c0 - Save.Coins);
            Paid("다듬기", c0 - Save.Coins);
            today.Notes.Add(InstName(inst) + " 다듬기");
            return true;
        }
        return false;
    }

    void ClaimMilestones()
    {
        int coins, threads;
        if (MilestoneRules.ClaimAll(Save, out coins, out threads) > 0) Count("수집 기록", coins);
    }

    void Serenade()
    {
        int listeners, ups;
        foreach (var i in Save.OwnedInstruments.OrderByDescending(x => SerenadeRules.ListenerCount(Save, x)))
            if (SerenadeRules.Play(Save, i, new R(rng), out listeners, out ups) == SerenadeResult.Played) return;
    }

    void Breed()
    {
        foreach (var a in Save.Ranch)
            foreach (var b in Save.Ranch)
            {
                int c0 = Save.Coins;
                if (VillageRules.CheckBreed(Save, a, b) != BreedCheck.Ok) continue;
                VillageRules.Breed(Save, a, b);
                Spend(c0 - Save.Coins);
                Paid("짝짓기", c0 - Save.Coins);
                return;
            }
    }

    void CraftSongs()
    {
        foreach (var id in SongRules.All)
        {
            if (SongRules.Check(Save, id) != CraftSongResult.Done) continue;
            int[] mats = Save.Materials.ToArray();
            int c0 = Save.Coins;
            if (SongRules.Craft(Save, id) == CraftSongResult.Done)
            {
                Spend(c0 - Save.Coins);
                Paid("악보", c0 - Save.Coins);
                TrackMaterialDelta(mats);
                today.Notes.Add("곡 " + id);
            }
        }
    }

    /// <summary>아침에 지도에서 오늘의 노래를 하나 부른다. 가진 악보 가운데 아무거나, 절반은 잘 부른 것으로 친다.</summary>
    void SingTodaySong()
    {
        var known = SongRules.All.Where(id => TodaySongRules.CanSing(Save, id)).ToList();
        if (known.Count == 0) return;
        int c0 = Save.Coins;
        TodaySongRules.Sing(Save, known[rng.Next(known.Count)], rng.NextDouble() < 0.5);
        Count("오늘의 노래", Save.Coins - c0);
    }

    public readonly int[] ConcertRanks = new int[6];
    public readonly int[] TameTries = new int[7], TameWins = new int[7];

    void Concert()
    {
        if (Save.LevelOf(BuildingId.Stage) <= 0 || BandRules.PlayedToday(Save) || Save.Ranch.Count == 0) return;
        // 등급 높은 라비를 자리 수만큼 세운다(진짜 자리 수·합주 보너스·등급 배율).
        for (int i = 0; i < BandRules.MaxSeats; i++) BandRules.Seat(Save, i, 0);
        int seat = 0;
        foreach (var m in Save.Ranch.Where(m => !LabiGrowthRules.IsKid(m)).OrderByDescending(m => Spec(m).Grade).ThenBy(m => m.Id).Take(BandRules.SeatCount(Save.LevelOf(BuildingId.Stage))).ToList())
            BandRules.Seat(Save, seat++, m.Id);
        var open = BandSongBook.Order.Where(id => BandSongBook.IsUnlocked(Save, id)).ToList();
        if (open.Count == 0) return;
        var song = open[rng.Next(open.Count)];
        var result = Skill.Concert(p, song, p.ConcertDifficulty, rng);
        int lv = Level, coins, ups;
        var combos = new List<BandCombo>();
        var members = new List<MonsterInstance>();
        double mult = BandRecords.RewardMultiplier(result.Rank, result.Difficulty, 0);
        if (BandRules.Perform(Save, song, new R(rng), members, combos, new List<BandCombo>(), mult, out coins, out ups) != ConcertResult.Played) return;
        Count("공연", coins);
        ConcertRanks[(int)result.Rank]++;
        int weekly; string egg;
        if (BandWeeklyRules.TryComplete(Save, result, members, combos, new R(rng), out weekly, out egg)) Count("주간 공연", weekly);
        Note(lv);
        today.Minutes += MinConcertMenu + Skill.SecondsOf(song) / 60;
        cfg.RanchWork?.OnConcert(Save);
    }

    void SetCompanions()
    {
        if (Save.Ranch.Count == 0) return;
        int slots = Math.Max(1, Save.CompanionSlots); // 칸은 상점에서 산다(Shop)
        // 못 잡은 라비가 요구하는 동료를 먼저, 그다음 높은 등급.
        var want = new List<MonsterInstance>();
        var need = MonsterCatalog.All.Values.Where(s => s.RequiredCompanionId != null && !Caught(s.Id)).Select(s => s.RequiredCompanionId).ToHashSet();
        foreach (var m in Save.Ranch) if (need.Contains(m.SpeciesId) && want.All(w => w.SpeciesId != m.SpeciesId)) want.Add(m);
        foreach (var m in Save.Ranch.OrderByDescending(m => Spec(m).Grade)) if (!want.Contains(m)) want.Add(m);
        want.RemoveAll(LabiGrowthRules.IsKid); // 새끼는 다 클 때까지 동료가 못 된다
        Save.CompanionIds.Clear();
        foreach (var m in want.Take(slots)) Save.CompanionIds.Add(m.Id);
        if (!companionChosen) { companionChosen = true; }
    }

    // ---------------- 어디로 갈지 ----------------

    List<HabitatId> OpenHabitats()
    {
        var list = new List<HabitatId>();
        foreach (HabitatId h in Enum.GetValues(typeof(HabitatId))) if (HabitatUnlockRules.IsOpen(Save, h)) list.Add(h);
        return list;
    }

    HabitatId deepHabitat;
    int deepZone;

    (HabitatId, int) PickDestination(TimeSlot time)
    {
        var open = OpenHabitats();
        // 꼼꼼한 사람은 아침 소식을 보고 그 서식지·시간대에 간다(아직 못 잡은 라비일 때).
        if (news != null && p.Route == Route.Smart && news.Time == time && open.Contains(news.Habitat) && !Caught(news.SpeciesId)) { NewsVisits++; return (news.Habitat, 0); }
        switch (p.Route)
        {
            case Route.Casual:
            {
                var h = open[rng.Next(open.Count)];
                return (h, rng.NextDouble() < 0.75 ? 0 : 1);
            }
            case Route.Homebody:
            {
                // 친구 테스트: 첫 서식지에 머물다가, 새 서식지가 열리면 하루에 한 번쯤만 가 본다.
                var h = open.Count > 1 && rng.NextDouble() < 0.3 ? open[1 + rng.Next(open.Count - 1)] : HabitatId.Glade;
                return (h, rng.NextDouble() < 0.6 ? 0 : 1);
            }
            case Route.Deep:
            {
                if (time == TimeSlot.Morning) { deepHabitat = open[open.Count - 1]; if (rng.NextDouble() < 0.4) deepHabitat = open[rng.Next(open.Count)]; deepZone = 0; }
                else deepZone = Math.Min(2, deepZone + 1);
                return (deepHabitat, deepZone);
            }
            default:
            {
                // 못 잡은 종이 나올 곳 중 가장 등급이 낮은(잡기 쉬운) 곳, 없으면 아무 열린 곳 2구역(재료·사건).
                double best = -1; var pick = (open[0], 0);
                foreach (var h in open)
                    for (int z = 0; z < 3; z++)
                    {
                        var ctx = Context(h, z, time);
                        double score = 0;
                        int ready = 0;
                        foreach (var s in MonsterCatalog.All.Values)
                        {
                            var why = EncounterRules.Eligibility(s, h, ctx);
                            if (why == null || why.Count > 0) continue;
                            ready++;
                            if (!Caught(s.Id)) score += 1.0 / s.Grade;
                        }
                        if (ready > 0) score /= ready; // 못 잡은 종이 뽑힐 몫
                        score += 0.01 * z;
                        if (score > best) { best = score; pick = (h, z); }
                    }
                return pick;
            }
        }
    }

    VisitContext Context(HabitatId h, int z, TimeSlot time)
    {
        var ctx = new VisitContext
        {
            Day = GameDay, Time = time, Weather = TodayWeather, Zone = z, ShepherdLevel = Level,
            NeedStoneSong = HabitatUnlockRules.StoneSongPending(Save),
        };
        foreach (var id in Save.CompanionIds) { var m = Save.FindMonster(id); if (m != null) ctx.CompanionSpecies.Add(m.SpeciesId); }
        foreach (var f in Save.DayFled) ctx.FledToday.Add(f);
        foreach (var a in BuildingRules.OpenAreas(Save.LevelOf(BuildingId.Ranch))) ctx.RanchAreas.Add(a);
        foreach (var e in Save.Dex) if (e.Caught) ctx.CaughtSpecies.Add(e.SpeciesId);
        return ctx;
    }

    bool AnyNewPossibleToday()
    {
        foreach (var h in OpenHabitats())
            for (int t = 0; t < p.SlotsPerDay; t++)
                for (int z = 0; z < 3; z++)
                {
                    var ctx = Context(h, z, (TimeSlot)t);
                    foreach (var s in MonsterCatalog.All.Values)
                    {
                        if (Caught(s.Id)) continue;
                        var why = EncounterRules.Eligibility(s, h, ctx);
                        if (why != null && why.Count == 0) return true;
                    }
                }
        return false;
    }

    // ---------------- 서식지 한 구역 ----------------

    void Visit(HabitatId h, int z, TimeSlot time)
    {
        var zone = HabitatCatalog.Zone(h, z);
        var ctx = Context(h, z, time);
        today.Minutes += MinZone;
        var guest = Report.UseWelcome ? WelcomeRules.At(Save, h, z) : null;

        // 숨은 라비(게임 Plan과 같은 뽑기, 못 잡은 라비 무게만 설정으로 바꿀 수 있게 다시 적음).
        string target = PickTarget(zone, ctx);
        if (FirstLabiRules.Applies(ctx, zone)) { var easy = FirstLabiRules.PickSpecies(target, h, ctx, Save.OwnedInstruments); if (easy != null) target = easy.Id; }
        if (target != null) { var plan = new VisitPlan { TargetId = target }; FirstLabiRules.KeepCallable(plan, zone, ctx, Save.OwnedInstruments); target = plan.TargetId; }
        // 못 만나는 일 줄이기(진짜 MeetingRules). 가리켜 주면 거의 다 찾는다고 어림한다.
        double findChance = p.FindChance;
        int misses = MeetingRules.Enter(Save);
        bool firstHere = MeetingRules.IsNewcomer(Save, h);
        if (Report.UseMeeting && !FirstLabiRules.Applies(ctx, zone))
        {
            var plan = new VisitPlan { TargetId = target, TargetSpot = zone.Spots[0] };
            for (int i = target != null ? 1 : 0; i < zone.Spots.Length; i++) plan.Traces.Add(new FaintTrace { Spot = zone.Spots[i] });
            var help = MeetingRules.Apply(plan, zone, ctx, Save.OwnedInstruments, firstHere, misses, zone.Entrance);
            target = plan.TargetId;
            if ((help & MeetingHelp.Nearby) != 0) findChance = Math.Max(findChance, 0.95);
        }
        today.ZoneVisits++;
        if (firstHere) today.FirstVisits++;
        if (target == null) today.EmptyVisits++;
        else if (Caught(target)) today.KnownOnlyVisits++;

        // 사건(진짜 Plan): 돌 노래·무리·길 잃은 라비·반딧불.
        // 배치는 구역마다 늘 같다(씨앗 고정)라 한 번만 만든다.
        if (!Layouts.TryGetValue(zone, out var layout)) Layouts[zone] = layout = HabitatLayout.Generate(zone);
        var ev = HabitatEventRules.Plan(zone, layout, ctx, new List<GridPoint>(zone.Spots));
        if (ev != null && (rng.NextDouble() < p.EventDone || ev.Kind == HabitatEventKind.SingingStone && ctx.NeedStoneSong))
        {
            today.Minutes += MinEvent;
            int[] mats = Save.Materials.ToArray();
            int c0 = Save.Coins;
            int lv = Level;
            switch (ev.Kind)
            {
                case HabitatEventKind.SingingStone:
                    HabitatEventRules.StoneReward(Save, h, HabitatEventRules.PhraseLength(GameDay), new R(rng));
                    Hear(HabitatEventKind.SingingStone);
                    ShepherdLevelRules.Gain(Save, ShepherdLevelRules.StoneExp);
                    break;
                case HabitatEventKind.PassingHerd:
                    if (ev.HerdSpecies != null) HabitatEventRules.HerdReward(Save, ev.HerdSpecies);
                    Hear(HabitatEventKind.PassingHerd);
                    break;
                case HabitatEventKind.LostOne:
                    HabitatEventRules.LostReward(Save, h, ev.HerdSpecies, new R(rng));
                    break;
                case HabitatEventKind.FireflyChoir:
                    HabitatEventRules.FireflyReward(Save);
                    break;
            }
            Note(lv);
            Count("사건", Save.Coins - c0);
            TrackMaterialDelta(mats);
        }

        // 덤불 재료(진짜 Gather + 뒤 지역 보너스).
        int bushes = (int)Math.Round(zone.Spots.Length * p.BushFrac);
        for (int i = 0; i < bushes; i++)
        {
            var got = BuildingRules.Gather(h, new R(rng));
            int amount = got.Amount + RegionPlan.BushBonus[(int)h];
            if (cfg.RanchWork != null) amount = cfg.RanchWork.BushAmount(amount, rng);
            if (amount <= 0) continue;
            amount += TodaySongRules.PlentyExtra(Save, new R(rng)); // 오늘의 노래가 풍요면 가끔 하나 더
            Save.AddMaterial(got.Kind, amount);
            MatIn[(int)got.Kind] += amount;
            today.MatGained += amount;
        }
        cfg.RanchWork?.OnBushes(Save, bushes);
        ReadTraces(zone, h, z, ctx);
        // 재료 자리 두 곳(진짜 양).
        for (int n = 0; n < zone.Nodes.Length; n++)
        {
            if (rng.NextDouble() > Math.Max(p.BushFrac, 0.5)) continue;
            int amount = ZoneGatherRules.AmountOf(zone.NodeKinds[n], z);
            var m = ZoneGatherRules.MaterialOf(zone.NodeKinds[n]);
            Save.AddMaterial(m, amount);
            MatIn[(int)m] += amount;
            today.MatGained += amount;
        }
        // 막힌 자리(진짜 규칙): 데려간 동료가 열 수 있으면 연다.
        var party = new PartyInfo();
        foreach (var cid in ctx.CompanionSpecies) { party.Species.Add(cid); party.Abilities.Add(MonsterCatalog.Get(cid).Ability); }
        for (int g = 0; g < zone.Gates.Length; g++)
        {
            bool byTool = !GateRules.CanOpen(zone.Gates[g].Kind, party);
            if (byTool && (!Report.UseOuting || !OutingRules.CanOpen(Save, zone.Gates[g].Kind)) || rng.NextDouble() >= p.EventDone) continue;
            if (byTool)
            {
                if (GateRules.OpenedToday(Save, h, zone.GateOffset + g)) continue;
                var tool = OutingRules.ToolFor(zone.Gates[g].Kind).Value;
                OutingRules.Use(Save, tool);
                OutingUses[(int)tool]++;
            }
            int[] mats = Save.Materials.ToArray();
            var got = GateRules.Open(Save, h, zone.GateOffset + g, zone.Gates[g].Kind, new R(rng));
            if (got == null) continue;
            Count("막힌 자리", got.Coins);
            TrackMaterialDelta(mats);
        }
        // 늪 작은 섬(진짜 규칙): 챙긴 판자로 다리를 놓고 건너가 이끼·갈대·상자를 직접 줍는다.
        if (Report.UseOuting && IsletRules.For(h, z) != null && OutingRules.Ready(Save, OutingItem.Bridge) && rng.NextDouble() < p.EventDone && IsletRules.Lay(Save, z))
        {
            OutingUses[(int)OutingItem.Bridge]++;
            int[] mats = Save.Materials.ToArray();
            ZoneGatherRules.Gather(Save, h, z, IsletRules.MossNode, TerrainNode.Moss);
            ZoneGatherRules.Gather(Save, h, z, IsletRules.ReedNode, TerrainNode.Reed);
            Count("작은 섬 상자", IsletRules.OpenBox(Save, z, new R(rng)));
            TrackMaterialDelta(mats);
        }
        // 테이밍.
        if (target != null && rng.NextDouble() < findChance) Meet(MonsterCatalog.Get(target), h, z, firstHere, null);
        // 마중 자리: 초대한 라비는 우연히 숨은 라비와 따로 와 있다. 화살표로 가리켜 주니 거의 다 찾는다.
        if (guest != null && Welcomed(guest, ctx) && rng.NextDouble() < 0.97) Meet(MonsterCatalog.Get(guest.SpeciesId), h, z, firstHere, guest);

        // 사나운 라비(진짜 확률: Plan과 같이 위험도·레벨 문).
        double danger = zone.Danger(time);
        if (EncounterRules.PartyHas(ctx.CompanionSpecies, CompanionAbility.Ward)) danger *= EncounterRules.WardFierceMultiplier;
        if (!FierceGateRules.Allows(h, Level)) danger = 0;
        if (zone.FierceIds != null && zone.FierceIds.Length > 0 && rng.NextDouble() < danger)
        {
            today.Minutes += MinFierce;
            var fid = zone.FierceIds[rng.Next(zone.FierceIds.Length)];
            if (TameLevelRules.CanTame(MonsterCatalog.Get(fid).Grade, Level) && rng.NextDouble() < p.FierceWin)
            {
                Save.AddMaterial(CraftMaterial.Fang, BuildingRules.FangsFromFierce);
                MatIn[(int)CraftMaterial.Fang] += BuildingRules.FangsFromFierce;
                Tamed(MonsterCatalog.Get(fid), true, h);
            }
        }
    }

    /// <summary>찾은 라비를 부르고 테이밍해 본다. guest = 마중 자리로 온 라비면 그 자리(친구가 되면 비운다).</summary>
    void Meet(MonsterSpec spec, HabitatId h, int z, bool firstHere, WelcomeSpot guest)
    {
        if (!Save.OwnedInstruments.Contains(spec.LikedInstrument)) { today.NoInstrument++; return; }
        if (!TameLevelRules.CanTame(spec.Grade, Level)) { today.TooHard++; return; }
        if (guest != null) GuestMeets++;
        if (!CallOver(spec) && !(LunchBack() && CallOver(spec))) { Save.DayFled.Add(EncounterRules.FledKey(h, spec.Id)); return; }
        today.Attempts++;
        today.Minutes += MinTame;
        MeetingRules.Met(Save);
        ZoneMemoryRules.RecordMet(Save, h, z, spec.Id);
        if (firstHere) today.FirstMet++;
        var tried = Skill.Tame(p, spec, Save, new R(rng), rng);
        today.Minutes += tried.Seconds / 60;
        int g = Math.Min(6, spec.Grade);
        TameTries[g]++;
        if (!tried.Ok && LunchBack() && CallOver(spec)) tried = Skill.Tame(p, spec, Save, new R(rng), rng);
        if (!tried.Ok) { Save.DayFled.Add(EncounterRules.FledKey(h, spec.Id)); return; }
        TameWins[g]++;
        if (guest != null)
        {
            GuestFriends++;
            WelcomeRules.Befriended(Save, guest);
        }
        Tamed(spec, false, h, CalmGrade.Bonus(tried.Rank));
    }

    // ---------------- 나들이 채비 ----------------

    /// <summary>쓴 횟수(OutingItem 순서).</summary>
    public readonly int[] OutingUses = new int[5];

    const int FoodForGuests = 8;

    bool LunchBack()
    {
        if (!Report.UseOuting || !OutingRules.Use(Save, OutingItem.Lunch)) return false;
        OutingUses[(int)OutingItem.Lunch]++;
        return true;
    }

    /// <summary>가지마다 둘씩 채워 둔다. 성향마다 고르는 순서가 다르다. 라비 아침 먹이와 초대할 먹이는 남긴다.</summary>
    void PackOuting()
    {
        if (!Report.UseOuting || !OutingRules.Available(Save) || rng.NextDouble() >= p.InviteDone) return;
        var order = p.Route == Route.Deep ? new[] { OutingItem.Ladder, OutingItem.Bridge, OutingItem.Snack } : p.Route == Route.Casual ? new[] { OutingItem.Lunch, OutingItem.Snack } : new[] { OutingItem.Snack, OutingItem.Ladder, OutingItem.Lunch };
        foreach (var i in order)
            while (OutingRules.Count(Save, i) < 2 && !OutingRules.LeavesWorkersHungry(Save, i)
                && (OutingRules.CostOf(i).Kind != RanchPart.LabiFood || RanchWorkRules.PartCount(Save, RanchPart.LabiFood) - OutingRules.CostOf(i).Amount >= FoodForGuests)
                && OutingRules.Make(Save, i)) { }
    }

    // ---------------- 마중 자리 ----------------

    /// <summary>차린 자리, 초대한 라비를 만난 횟수, 친구가 된 횟수.</summary>
    public int GuestPlaced, GuestMeets, GuestFriends;
    /// <summary>자리에 놓은 부품 수(RanchPart 순서).</summary>
    public readonly int[] GuestParts = new int[6];

    bool Welcomed(WelcomeSpot w, VisitContext ctx)
    {
        return WelcomeRules.StateOf(w, ctx, ctx.Time) == WelcomeState.Here && TameLevelRules.CanTame(MonsterCatalog.Get(w.SpeciesId).Grade, Level);
    }

    /// <summary>아침에 지도에서 아직 친구가 아닌 라비를 초대한다(부품이 되는 만큼). 잊는 사람은 그날 건너뛴다.</summary>
    void InviteLabi()
    {
        if (!Report.UseWelcome || !WelcomeRules.Available(Save) || rng.NextDouble() >= p.InviteDone) return;
        for (int guard = 0; guard < WelcomeRules.MaxSlots; guard++)
        {
            var o = WelcomeRules.Options(Save).FirstOrDefault(x => x.Block == WelcomeBlock.None && !x.Caught && TameLevelRules.CanTame(x.Spec.Grade, Level));
            if (o == null || WelcomeRules.Place(Save, o.Spec.Id, false) == null) return;
            GuestPlaced++;
            foreach (RanchPart k in Enum.GetValues(typeof(RanchPart))) GuestParts[(int)k] += WelcomeRules.Need(o.Spec, k, false);
        }
    }

    /// <summary>초대한 라비가 지금 와 있는 곳. 지도에 하트와 시간이 적혀 있어도 잊는 사람은 평소처럼 고른다.</summary>
    (HabitatId, int)? GuestDestination(TimeSlot time)
    {
        if (!Report.UseWelcome || rng.NextDouble() >= p.InviteDone) return null;
        foreach (var w in WelcomeRules.List(Save))
            if (Welcomed(w, Context((HabitatId)w.Habitat, w.Zone, time))) return ((HabitatId)w.Habitat, w.Zone);
        return null;
    }

    /// <summary>덤불에서 흔적을 읽는다(지금 조건이 안 맞아 안 나오는 라비). 읽은 라비는 만나지 않았어도 초대할 수 있다.</summary>
    void ReadTraces(HabitatSpec zone, HabitatId h, int z, VisitContext ctx)
    {
        foreach (var s in MonsterCatalog.All.Values)
        {
            var why = EncounterRules.Eligibility(s, zone.Id, ctx);
            if (why != null && why.Count > 0 && rng.NextDouble() < p.BushFrac) TraceRestRules.RecordTrace(Save, h, z, s.Id);
        }
    }

    /// <summary>부르기 한 판(진짜 CallSession): 느낌표가 뜨면 성향만큼 늦게 손을 떼고, 때로 놓친다. 곁에 오면 true, 달아나면 false.</summary>
    bool CallOver(MonsterSpec spec)
    {
        const double Dt = 0.05, GiveUp = 120;
        today.Calls++;
        int version = InstrumentVersionRules.Current(Save, spec.LikedInstrument);
        var songs = CallRules.SongsFor(spec.LikedInstrument, version);
        // 꼼꼼한 사람만 성격에 맞는 가락을 고른다. 나머지는 첫 가락 그대로.
        var song = p.Route == Route.Smart ? CallTraitRules.FittingSong(spec, CallTraitRules.TraitOf(spec)) ?? songs[0] : songs[0];
        var call = new CallSession(CallRules.TemperOf(spec.Grade), song, CallRules.SoundSpeed(spec, version), false, null, new R(rng), CallTraitRules.Trouble(spec, song), !Save.Dex.Any(e => e.Caught));
        bool everTamed = Save.Dex.Any(e => e.Caught);
        int startles = 0;
        double lag = 0;
        for (double t = 0; t < GiveUp; t += Dt)
        {
            bool look = call.Looking || call.MustRelease;
            var cue = call.Step(Dt, !look || lag > 0);
            if (call.Looking) lag -= Dt;
            if (cue == CallCue.Arrived) { today.Minutes += t / 60; return true; }
            if (cue == CallCue.Stopped) lag = rng.NextDouble() < p.CallMiss ? 5 : p.CallReact * (0.6 + 0.8 * rng.NextDouble());
            if (cue != CallCue.Startled && cue != CallCue.Bored) continue;
            lag = 0;
            if (!CallTraitRules.Flees(Level, ++startles, everTamed)) continue;
            today.CallFled++;
            today.Minutes += t / 60;
            return false;
        }
        return false;
    }

    /// <summary>오늘 이어 갈 수 있는 편지·나래 이야기를 한다(진짜 규칙). 날을 넘겨야 하는 곳에서는 멈춘다.</summary>
    void Quests(TimeSlot time)
    {
        if (rng.NextDouble() >= p.QuestDone) return;
        var before = UnsentLetterRules.StepOf(Save);
        int coins0 = Save.Coins;
        int[] mats0 = Save.Materials.ToArray();
        for (int guard = 0; guard < 12; guard++)
        {
            var scene = UnsentLetterRules.AutoScene(Save);
            if (scene == LetterScene.None) scene = UnsentLetterRules.TalkScene(Save, time);
            if (scene == LetterScene.None) scene = UnsentLetterRules.LookScene(Save);
            LetterReward reward;
            if (scene == LetterScene.None || !UnsentLetterRules.Finish(Save, scene, time, out reward)) break;
        }
        if (Save.Coins > coins0) Count("편지 선물", Save.Coins - coins0);
        TrackMaterialDelta(mats0);
        if (before < LetterStep.Done && UnsentLetterRules.SongOpen(Save)) today.Notes.Add("편지 끝");
        var stage = NaraeSongRules.StageOf(Save);
        if (stage == NaraeStage.Rumor) NaraeSongRules.HearRumor(Save);
        foreach (NeighborId id in Enum.GetValues(typeof(NeighborId))) NaraeSongRules.Invite(Save, id);
        if (NaraeSongRules.SceneReady(Save, time) && NaraeSongRules.SceneShown(Save)) today.Notes.Add("나래 끝");
    }

    LabiNews news;
    public int NewsVisits;

    /// <summary>게임과 같은 무게: 못 잡은 라비 UntamedWeight, 잡은 라비 1, 오늘 소식 속 라비(그 서식지·시간대)는 흔적 배수(HabitatController).</summary>
    int Weight(MonsterSpec s, HabitatSpec zone, VisitContext ctx)
    {
        int w = Caught(s.Id) ? 1 : cfg.UntamedWeight;
        if (news != null && news.SpeciesId == s.Id && LabiNewsRules.Boosts(news, zone.Id, ctx.Time)) w *= TraceRestRules.TracedWeight;
        return w;
    }

    string PickTarget(HabitatSpec zone, VisitContext ctx)
    {
        var ready = new List<MonsterSpec>();
        var ids = new List<string>(MonsterCatalog.All.Keys);
        ids.Sort(StringComparer.Ordinal);
        foreach (var id in ids)
        {
            var s = MonsterCatalog.All[id];
            var why = EncounterRules.Eligibility(s, zone.Id, ctx);
            if (why != null && why.Count == 0) ready.Add(s);
        }
        if (ready.Count == 0) return null;
        ready.Sort((a, b) => (b.IsRare ? 1 : 0).CompareTo(a.IsRare ? 1 : 0));
        double rareChance = EncounterRules.RareFirstChance + EncounterRules.RareChancePerZone * Math.Max(0, ctx.Zone);
        if (ready[0].IsRare && rng.NextDouble() < rareChance) return ready[0].Id;
        int total = 0;
        foreach (var s in ready) total += Weight(s, zone, ctx);
        double roll = rng.NextDouble() * total;
        foreach (var s in ready)
        {
            roll -= Weight(s, zone, ctx);
            if (roll < 0) return s.Id;
        }
        return ready[ready.Count - 1].Id;
    }

    void Hear(HabitatEventKind kind)
    {
        var id = SongRules.HearFrom(kind, Save, new R(rng));
        if (id.HasValue && SongRules.MarkHeard(Save, id.Value)) today.Notes.Add("들은 곡 " + id.Value);
    }

    void Tamed(MonsterSpec spec, bool fierce, HabitatId h, int rankBonus = 1)
    {
        bool first = !Caught(spec.Id);
        int lv = Level;
        // 진짜 보상(HabitatController 테이밍 끝): 멜 2(사나운 6) + 등급 보너스(사나운 라비만 어림 1),
        // 경험치 = 등급 표(첫 종 2배) + 사나운 라비면 더. 목장이 가득해도 도감·경험치는 받는다.
        int reward = (fierce ? 6 : 2) + rankBonus;
        Gain("테이밍", reward);
        ShepherdLevelRules.Gain(Save, ShepherdLevelRules.TameExp(spec.Grade, first) + (fierce ? ShepherdLevelRules.FierceCalmExp : 0));
        cfg.RanchWork?.OnTame(Save);
        TameLog.Add((Save.Day, spec.Id));
        TameCount[spec.Id] = TameCount.TryGetValue(spec.Id, out var c) ? c + 1 : 1;
        if (!first)
        {
            today.RepeatTames++;
            RanchProduce gift;
            int[] mats = Save.Materials.ToArray();
            if (!fierce && Report.UseOuting && OutingRules.ShareSnack(Save, spec, out gift))
            {
                OutingUses[(int)OutingItem.Snack]++;
                TrackMaterialDelta(mats);
            }
        }
        else
        {
            Save.DexFor(spec.Id).Caught = true;
            FirstDay[spec.Id] = Save.Day;
            today.NewToday++;
            today.Notes.Add("새 " + spec.Id + "★" + spec.Grade);
        }

        if (!VillageRules.HasRanchRoom(Save))
        {
            // 게임 결과 창 바꾸기(RanchSwapRules, PR 472): 겹치는 라비가 있으면 누구나 바꾼다고 본다.
            int outId = RanchSwapRules.Candidate(Save, spec, false);
            if (outId >= 0)
            {
                var nm = MonsterInstance.CreateWild(Save.NextMonsterId++, spec, false, new R(rng));
                int price = RanchSwapRules.Swap(Save, outId, nm);
                Save.Coins -= price; Gain("판매", price); // Swap이 더한 멜을 벌이로 센다
                SwapCount++;
                Note(lv);
                return;
            }
            // 겹치는 라비가 없으면 꼼꼼한 사람만 마을에서 등급 낮은 라비를 직접 판다(결과 창 바꾸기로는 못 함).
            if (p.ManagesRanch && SellLowerGrade(spec)) ManualSellCount++;
        }
        if (!VillageRules.HasRanchRoom(Save))
        {
            today.RanchFullLost++;
            if (!Save.Ranch.Any(x => x.SpeciesId == spec.Id)) today.RanchFullLostNew++;
            Note(lv);
            return;
        }
        var m = MonsterInstance.CreateWild(Save.NextMonsterId++, spec, rng.NextDouble() < RanchRules.WildVariantChance, new R(rng));
        LabiGrowthRules.GiveGender(Save, m, new R(rng));
        Save.Ranch.Add(m);
        if (Save.CompanionIds.Count == 0) Save.CompanionIds.Add(m.Id);
        Note(lv);
    }

    /// <summary>멜 벌이를 어디서 얻었는지 나눠 센다.</summary>
    public readonly Dictionary<string, int> CoinSources = new Dictionary<string, int>();
    void Gain(string source, int coins)
    {
        Save.Coins += coins;
        today.CoinsGained += coins;
        CoinSources[source] = CoinSources.TryGetValue(source, out var c) ? c + coins : coins;
    }
    void Count(string source, int coins)
    {
        today.CoinsGained += coins;
        CoinSources[source] = CoinSources.TryGetValue(source, out var c) ? c + coins : coins;
    }

    public int SwapCount, ManualSellCount;

    /// <summary>새 라비보다 등급이 낮은 목장 라비(동료·일꾼 아님) 하나를 판다. 목장이 겹치지 않는 종으로 가득 찼을 때.</summary>
    bool SellLowerGrade(MonsterSpec incoming)
    {
        var sell = Save.Ranch.Where(m => !Save.CompanionIds.Contains(m.Id) && RanchWorkRules.StationOfWorker(Save, m.Id) == null && Spec(m).Grade < incoming.Grade)
            .OrderBy(m => Spec(m).Grade).ThenBy(m => m.Id).FirstOrDefault();
        if (sell == null) return false;
        int price = RanchRules.SellPrice(sell, Spec(sell));
        Save.RemoveMonster(sell.Id);
        Gain("판매", price);
        return true;
    }

    void SellDuplicate()
    {
        var groups = Save.Ranch.GroupBy(m => m.SpeciesId).Where(g => g.Count() > 1).ToList();
        MonsterInstance sell = groups.Count > 0 ? groups.SelectMany(g => g.Skip(1)).OrderBy(m => Spec(m).Grade).First() : null;
        if (sell == null || Save.CompanionIds.Contains(sell.Id)) return;
        int price = RanchRules.SellPrice(sell, Spec(sell));
        Save.Ranch.Remove(sell);
        Gain("판매", price);
    }

    /// <summary>판 끝에 아직 못 지은 건물마다 모자란 것(멜·재료).</summary>
    public List<string> BuildBlockers()
    {
        var list = new List<string>();
        string[] names = { "나무", "갈대", "돌", "이끼", "송곳니", "솜털", "비늘", "노래 결정" };
        foreach (var (b, lv) in Buildable())
        {
            var c = Cost(b, lv);
            var miss = new List<string>();
            if (Save.Coins < c.Coins) miss.Add("멜");
            foreach (var m in c.Materials) if (Save.MaterialCount(m.Kind) < m.Amount) miss.Add(names[(int)m.Kind]);
            if (cfg.RanchWork == null && c.Parts != null && c.Parts.Length > 0 && !BuildingRules.HasItems(Save, c)) miss.Add("부품");
            if (cfg.RanchWork != null && !cfg.RanchWork.CanPayParts(c)) miss.Add("부품[" + cfg.RanchWork.PartsNeedText(c) + "]");
            if (miss.Count > 0) list.Add(BuildName(b) + lv + ":" + string.Join("+", miss));
        }
        return list;
    }

    string BlockedNote()
    {
        var parts = new List<string>();
        foreach (HabitatId h in Enum.GetValues(typeof(HabitatId)))
        {
            if (HabitatUnlockRules.IsOpen(Save, h)) continue;
            var conds = HabitatUnlockRules.Conditions(Save, h);
            bool levelOk = true; var miss = new List<string>();
            foreach (var c in conds)
            {
                if (HabitatUnlockRules.Met(Save, c)) continue;
                if (c.Kind == UnlockCondKind.Level) levelOk = false;
                else miss.Add(c.Kind == UnlockCondKind.HasInstrument ? "악기 " + InstName((Instrument)c.Need) : c.Kind == UnlockCondKind.SongsMade ? "만든 곡 " + c.Need : c.Kind == UnlockCondKind.HeardSong ? "돌의 노래" : c.Kind.ToString());
            }
            if (levelOk && miss.Count > 0) parts.Add(h + "(" + string.Join(",", miss) + ")");
            break; // 차례대로 열리므로 첫 닫힌 곳만 본다
        }
        return parts.Count > 0 ? string.Join(" ", parts) : null;
    }

    // ---------------- 도움 ----------------

    void Note(int levelBefore)
    {
        int lv = Level;
        if (lv > levelBefore) today.Notes.Add("Lv" + lv);
    }

    void TrackMaterialDelta(int[] before)
    {
        for (int i = 0; i < Save.Materials.Count && i < before.Length; i++)
        {
            int d = Save.Materials[i] - before[i];
            if (d > 0) { MatIn[i] += d; today.MatGained += d; }
            else if (d < 0) { MatOut[i] += -d; today.MatSpent += -d; }
        }
        for (int i = before.Length; i < Save.Materials.Count; i++) if (Save.Materials[i] > 0) { MatIn[i] += Save.Materials[i]; today.MatGained += Save.Materials[i]; }
    }

    bool Caught(string id) { var e = Save.Dex.Find(d => d.SpeciesId == id); return e != null && e.Caught; }
    static MonsterSpec Spec(MonsterInstance m) { return MonsterCatalog.Get(m.SpeciesId); }
    static string InstName(Instrument i) { return i == Instrument.Drum ? "북" : i == Instrument.Harp ? "하프" : "피리"; }
    public static string BuildName(BuildingId b)
    {
        switch (b)
        {
            case BuildingId.Ranch: return "목장";
            case BuildingId.Workshop: return "공방";
            case BuildingId.Nursery: return "부화장";
            case BuildingId.Pantry: return "먹이창고";
            case BuildingId.TrainingYard: return "훈련장";
            case BuildingId.Lookout: return "망루";
            default: return "무대";
        }
    }
}
