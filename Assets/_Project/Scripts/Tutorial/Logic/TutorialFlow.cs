// 역할: 처음 하는 사람에게 하나씩 가르치는 순서(튜토리얼)와 각 단계를 끝내는 조건.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). Unity 쪽 TutorialDirector가 화면 이름·신호·시간을 넘기고, 보여 줄 안내를 받아 그린다.
// 원칙(참고: docs/design-references.md): 한 번에 하나만, 직접 해 보면 끝나고, 설명 카드는 꼭 필요할 때만 짧게.
// 저장(tutorial.json)에 들어가므로 enum 숫자를 직접 적고 끝에만 더한다 (작업 규칙 9번).
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>튜토리얼이 보고 있는 화면. GameScreen과 따로 두는 이유: 규칙 코드는 Unity 쪽 enum을 모른다.</summary>
    public enum TutorialScreen { Other = 0, Village = 1, Map = 2, Habitat = 3 }

    /// <summary>다른 화면 코드가 알려 주는 일. Tutorial.Report(TutorialSignal.X)로 보낸다.</summary>
    public enum TutorialSignal
    {
        None = 0,
        BushInspected = 1,   // 덤불 앞에서 살펴보기를 눌러 악기 알아보기가 열렸다
        InstrumentFound = 2, // 좋아하는 악기를 찾았다
        CalmStarted = 3,     // 달래기(리듬)가 시작됐다
        CalmSucceeded = 4,   // 친해졌다
        CalmFailed = 5,      // 경계가 가득 차 달아났다
        FierceNoticed = 6,   // 사나운 괴물이 알아챘다 (전투 시작)
        CheerPlayed = 7,     // 응원 연주를 했다
        CompanionPicked = 8, // 오두막·목장에서 동료를 골랐다
        PanelOpened = 9,     // 마을 건물 창을 열었다
        ProbeEnded = 10,     // 악기 알아보기·달래기 창이 닫혔다(성공·실패·그만둠·멀어짐 모두)
        HerdSeen = 11,       // 서식지 "지나가는 무리"가 처음 화면에 보였다
        SongHeard = 12,      // 노래하는 돌 등에서 새 가락(악보 곡)을 처음 들었다
        // 13은 없앤 노래 자리(확성기)가 쓰던 번호라 비워 둔다.
        HiddenBushSeen = 14, // 숨은 라비 덤불 곁에 처음 왔다(덤불이 화면에 보일 때)
        CompanionJoined = 15, // 테이밍한 라비가 서식지에서 바로 동료가 됐다(CompanionJoinRules)
        CompanionCardReady = 16, // 동료 도움말 카드를 띄울 때: 동료가 생긴 채 테이밍 결과 창을 닫았다, 또는 친해진 라비가 있는 채 마을에 왔다
        WorkshopOpened = 17, // 악기 공방 창을 열었다(지은 뒤). 처음 한 번 그 건물 도움말 카드
        RanchOpened = 18, // 목장 창을 열었다(지은 뒤). 처음 한 번 그 건물 도움말 카드
        NurseryOpened = 19, // 부화장 창을 열었다(지은 뒤). 처음 한 번 그 건물 도움말 카드
        StageOpened = 20, // 무대 창을 열었다(지은 뒤). 처음 한 번 그 건물 도움말 카드
        CabinOpened = 21, // 오두막 창을 열었다(지은 뒤). 처음 한 번 그 건물 도움말 카드
        BoardOpened = 22, // 의뢰 게시판 창을 열었다(지은 뒤). 처음 한 번 그 건물 도움말 카드
        PeddlerOpened = 23, // 떠돌이 상인 창을 열었다(지은 뒤). 처음 한 번 그 건물 도움말 카드
        BandTimingShown = 24, // 공연 결과 창에 "누른 때 · 흔들림" 줄이 처음 보였다(다 열린 뒤)
        RanchZonesOpened = 25, // 목장이 2레벨이 되어 새 구역(물·그늘)이 열린 뒤 목장 창을 봤다. 처음 한 번 "구역" 도움말 카드
        BossMet = 26,          // 흔적 우두머리 보스전이 처음 열렸다(1단계 몸짓 대답 앞). 처음 한 번 보스전 도움말 카드
        BossConcertReady = 27, // 보스전 1단계를 넘겨 2단계 공연을 기다린다. 처음 한 번 2단계 도움말 카드
        TraceFound = 28,       // 흔적 덤불에서 라비 흔적을 처음 읽었다. 처음 한 번 흔적 도움말(시간대·날씨 조건)
        ZoneTraveled = 29,     // 구역 길로 다른 구역에 처음 왔다. 시간 도움말을 아직 못 봤으면 여기서(튜토리얼 판은 보통 마을로 돌아가기 단계에서 먼저 본다)
        WorkTabOpened = 30,    // 목장 창의 "일 맡기기" 탭을 열었다. 처음 한 번 일 맡기기·노래 기운 도움말 카드
        ScoreReady = 31,       // 공방에서 악보를 만들었다, 또는 악보가 있는 저장으로 마을에 왔다. 처음 한 번 오늘의 노래 도움말 카드
        CabinRestReady = 32,   // 오두막 소개를 이미 본 채로, 시간대를 골라 쉴 수 있을 때 오두막을 열었다. 처음 한 번 시간 보내기 도움말 카드
        WelcomeReady = 33,     // 마중 자리에 라비를 바로 초대할 수 있는 지도를 처음 봤다. 처음 한 번 마중 자리 도움말 카드
        OutingReady = 34,      // 챙길 것이 있는 지도를 봤다(마중 자리 카드를 본 다음 지도부터). 처음 한 번 나들이 채비 도움말 카드
    }

    /// <summary>순서대로 지나가는 단계. 숫자 = 저장 값.</summary>
    public enum TutorialStage
    {
        Welcome = 0,       // 카드: 이 게임에서 하는 일 (왜)
        GoToMap = 1,       // 마을 출구로 나가 지도 열기
        PickHabitat = 2,   // 지도에서 서식지 고르기
        Move = 3,          // 걸어 보기
        Sneak = 4,         // 살금살금 걸어 보기
        FindBush = 5,      // 흔들리는 덤불 앞에서 살펴보기
        Probe = 6,         // 숫자 키로 악기 들려주기
        Calm = 7,          // 달래기 리듬
        ReturnHome = 8,    // 마을로 돌아가기
        Companion = 9,     // 동료 고르기
        Done = 10,
    }

    /// <summary>한 번만 뜨는 상황 카드 (순서와 상관없이 그 일이 처음 일어날 때).</summary>
    [Flags]
    public enum TutorialOnce
    {
        None = 0,
        FierceIntro = 1,  // 사나운 괴물: 동료가 싸우고 응원 연주, 동료가 없으면 도망
        CalmFailed = 2,   // 달아났을 때: 살금살금, 박자 지키기
        VillageIntro = 4, // 마을 건물 창을 처음 열었을 때
        HerdIntro = 8,    // 지나가는 무리를 처음 봤을 때: 무엇인지, 살금살금 다가가 가락으로 꾀기
        SongUse = 9,      // 새 가락을 처음 들었을 때: 공방에서 악보로 만든다는 것
        // 10은 없앤 노래 자리 카드의 번호다. 옛 저장의 '봤음' 비트에 남아 있어 다시 쓰지 않는다.
        HiddenListen = 11, // 숨은 라비 덤불: 좋아하는 악기로 가락을 박에 맞춰 이어 불어야 나온다
        CompanionIntro = 12, // 첫 테이밍 뒤: 첫 라비는 동료로 함께 다니고, 다음부터는 목장/동료를 묻는다(사용자 12-17)
        WorkshopIntro = 13, // 악기 공방 창을 처음 열었을 때: 무엇을 하는 곳인지(사용자 12-17 "공방을 지었는데 튜토리얼이 없어")
        RanchIntro = 14, // 목장 창을 처음 열었을 때: 무엇을 하는 곳인지(사용자 12-17 "공방을 지었는데 튜토리얼이 없어")
        NurseryIntro = 15, // 부화장 창을 처음 열었을 때: 무엇을 하는 곳인지(사용자 12-17 "공방을 지었는데 튜토리얼이 없어")
        StageIntro = 16, // 무대 창을 처음 열었을 때: 무엇을 하는 곳인지(사용자 12-17 "공방을 지었는데 튜토리얼이 없어")
        CabinIntro = 17, // 오두막 창을 처음 열었을 때: 무엇을 하는 곳인지(사용자 12-17 "공방을 지었는데 튜토리얼이 없어")
        BoardIntro = 18, // 의뢰 게시판 창을 처음 열었을 때: 무엇을 하는 곳인지(사용자 12-17 "공방을 지었는데 튜토리얼이 없어")
        PeddlerIntro = 19, // 떠돌이 상인 창을 처음 열었을 때: 무엇을 하는 곳인지(사용자 12-17 "공방을 지었는데 튜토리얼이 없어")
        BandTimingIntro = 20, // 공연 결과의 "누른 때"·"흔들림" 뜻과 소리 지연 보정 추천(사용자 12-17 "흔들림은 뭐야")
        RanchZones = 21, // 목장을 처음 2레벨로 올렸을 때: 구역이 무엇인지(사용자 12-17 "구역이 열린다는 게 뭐야" → "처음 업그레이드할 때 도움말")
        BossDuel = 22,    // 이제 안 뜨는 옛 우두머리 카드. 이미 본 저장에서도 새 설명이 한 번 나오게 29번(BossGuide)으로 바꿨다. 저장에 남은 번호라 지우지 않는다.
        BossConcert = 23, // 보스전 2단계 공연 앞: 노트로 기세 꺾기·동료 솔로
        TraceIntro = 24,  // 흔적을 처음 읽었을 때: 흔적은 언제·어떤 날씨에 나오는지 단서(12-20 친구 테스트: 안개 조건을 몰라 하루를 헛보냄)
        TimeIntro = 25,   // 처음 마을로 돌아가라고 할 때(그때 이미 낮이 된다, 사용자 12-26), 튜토리얼을 건너뛰었으면 구역을 처음 옮겼을 때: 옮길 때마다 시간대가 흐른다(12-20 친구 테스트: 갑자기 밤이 됐다)
        LevelIntro = 26,  // 경험치를 얻은 뒤 마을이 조용해졌을 때: 목동 레벨은 무엇으로 오르고 무엇이 열리는지(사용자 12-26 "튜토리얼을 못 본 것 같다")
        WorkIntro = 27,   // 목장 "일 맡기기" 탭을 처음 열었을 때: 일 맡기는 법과 노래 기운 올리는 법. 목장 소개 카드의 셋째 장이었는데,
                          // 목장 카드를 이미 본 저장에서는 새 장이 안 나왔다(사용자 12-26 "노래 기운은 어떻게 올려? 튜토리얼이 없네")
        TodaySong = 28,   // 첫 악보를 만들었을 때(이미 악보가 있던 저장은 마을에 왔을 때): 지도에서 오늘의 노래를 부르는 법
        BossGuide = 29,   // 흔적 우두머리를 처음 만났을 때: 평소 테이밍과 다른 점(두 단계·기세·방어·동료 합주). 22번을 대신한다(사용자 12-26 "다른 점 설명이 부족해")
        CabinRest = 30,   // 오두막 소개를 본 뒤 다시 열었을 때: 시간대를 골라 쉬는 법
        Welcome = 31,     // 부품으로 라비를 초대할 수 있게 된 뒤 지도를 처음 열었을 때: 마중 자리 차리는 법과 만나러 가는 법
        Outing = 32,      // 부품이 생긴 뒤 지도를 열었을 때: 나들이 채비 챙기는 법과 쓰이는 때
        // 27부터는 "봤음"을 TutorialData.SeenMore에 적는다(Seen의 비트가 26까지 찼다). 새 카드는 33부터 이어 쓴다.
        // 이미 나간 카드에 새 내용을 더할 때는 장을 덧붙이지 말고 새 카드로 만든다: 옛 저장은 그 카드를 본 것으로 되어 새 장을 못 본다.
    }

    public enum PromptKind { None = 0, Hint = 1, Card = 2 }

    /// <summary>지금 보여 줄 안내. 글은 번역 키이고 {0}에는 그 단계의 키 이름이 들어간다.</summary>
    public struct TutorialPrompt
    {
        public PromptKind Kind;
        public string TextKey;
        /// <summary>키 그림 칸에 넣을 행동 ("Move", "Sneak", "Interact", "Instrument", "Play", "Rhythm", "Cheer"). 없으면 null.</summary>
        public string KeyAction;
        /// <summary>안내가 보일 화면. Other면 아무 화면.</summary>
        public TutorialScreen Screen;
        /// <summary>시간을 채워 끝내는 단계의 진행(0~1). 없으면 -1.</summary>
        public float Progress;
    }

    [Serializable]
    public sealed class TutorialData
    {
        public const int CurrentVersion = 2; // 2 = 새 부르기 도움말을 못 본 옛 저장에 한 번 더 보여 줌(Sanitize)
        public int Version = CurrentVersion;
        public TutorialStage Stage = TutorialStage.Welcome;
        public TutorialOnce Seen = TutorialOnce.None;
        /// <summary>27번 카드부터의 "봤음" 비트(MoreBitOf). 옛 저장은 0이라 새 카드가 한 번씩 나온다.</summary>
        public int SeenMore;
        /// <summary>서식지에서 이미 동료가 생겼다. 마을로 돌아와도 "동료 고르기" 단계를 건너뛴다(옛 저장은 false).</summary>
        public bool CompanionJoined;
        /// <summary>마을로 돌아온 뒤 안내(VillageGuideRules): 0 시작 전, 1 하는 중, 2 끝남. 옛 저장은 0이라 다음에 마을에 올 때 정한다.</summary>
        public int VillageGuide;
    }

    public sealed class TutorialFlow
    {
        /// <summary>걸어 보기·살금살금 단계를 끝내는 데 필요한 시간(초).</summary>
        public const float MoveSeconds = 2.5f;
        public const float SneakSeconds = 2.0f;

        public readonly TutorialData Data;
        private float meter;
        /// <summary>지금 떠 있는 한 번 카드 (닫을 때까지 순서 안내보다 먼저 보인다).</summary>
        private TutorialOnce pendingCard = TutorialOnce.None;
        private bool stageCardDismissed;

        public TutorialFlow(TutorialData data)
        {
            Data = data ?? new TutorialData();
            Sanitize(Data);
        }

        public static void Sanitize(TutorialData d)
        {
            if (d.Version > TutorialData.CurrentVersion || !Enum.IsDefined(typeof(TutorialStage), d.Stage))
            {
                d.Stage = TutorialStage.Done; // 모르는 값이면 가르치지 않는다 (같은 걸 또 보는 것보다 낫다)
            }
            // 부르기를 한 키로 바꾸면서 덤불 카드의 글이 통째로 바뀌었는데 "봤음" 자리는 그대로라, 옛 방식 카드를 본 저장은 새 부르는 법을 못 봤다.
            // 그때 저장은 마을 안내 칸(VillageGuide, 새 부르기 바로 뒤에 생김)이 비어 있다. 그 저장만 한 번 다시 보여 준다.
            if (d.Version < 2 && d.Stage == TutorialStage.Done && d.VillageGuide == VillageGuideRules.NotStarted)
                d.Seen = (TutorialOnce)((int)d.Seen & ~BitOf(TutorialOnce.HiddenListen));
            d.Version = TutorialData.CurrentVersion;
        }

        public bool IsDone { get { return Data.Stage == TutorialStage.Done; } }

        /// <summary>
        /// 튜토리얼 판에서 돌의 노래를 아직 못 배웠다(HabitatUnlockRules.StoneSongPending, TutorialDirector가 매 프레임 넣는다).
        /// 켜져 있으면 "마을로 돌아가기" 단계가 돌 찾기 안내로 바뀌고, 마을에 가도 단계를 넘기지 않아 다음 서식지에서 다시 안내한다.
        /// 왜: 테이밍 뒤 바로 마을로 가라고 해서 돌을 안 배우고 돌아갔고, 샘가 조건을 채울 길을 몰랐다(사용자 테스트 12-20).
        /// </summary>
        public bool StonePending;
        public float Meter01 { get { return meter; } }

        /// <summary>지금 보여 줄 안내.</summary>
        public TutorialPrompt Current(TutorialScreen screen)
        {
            if (pendingCard != TutorialOnce.None) return OnceCard(pendingCard);
            if (IsDone) return default(TutorialPrompt);
            var p = StagePrompt(Data.Stage);
            if (p.Kind == PromptKind.Card && stageCardDismissed) return default(TutorialPrompt);
            if (p.Screen != TutorialScreen.Other && p.Screen != screen) return default(TutorialPrompt);
            return p;
        }

        /// <summary>
        /// 지금 보여 줄 안내. includeStages가 false(옵션에서 튜토리얼을 끔)면 순서 안내(첫 카드 포함)는 숨기고,
        /// 한 번 카드(사나운 괴물 등 안전 안내)만 돌려준다. 끈 사람에게 환영 카드가 뜨던 문제를 막는다.
        /// </summary>
        public TutorialPrompt Current(TutorialScreen screen, bool includeStages)
        {
            if (pendingCard != TutorialOnce.None) return OnceCard(pendingCard);
            return includeStages ? Current(screen) : default(TutorialPrompt);
        }

        private TutorialPrompt StagePrompt(TutorialStage stage)
        {
            switch (stage)
            {
                case TutorialStage.Welcome: return Card("tutorial.welcome", null, TutorialScreen.Other);
                case TutorialStage.GoToMap: return Hint("tutorial.go_to_map", null, TutorialScreen.Village);
                case TutorialStage.PickHabitat: return Hint("tutorial.pick_habitat", null, TutorialScreen.Map);
                case TutorialStage.Move: return Hint("tutorial.move", "Move", TutorialScreen.Habitat, meter / MoveSeconds);
                case TutorialStage.Sneak: return Hint("tutorial.sneak", "Sneak", TutorialScreen.Habitat, meter / SneakSeconds);
                case TutorialStage.FindBush: return Hint("tutorial.find_bush", "Instrument", TutorialScreen.Habitat); // 숨은 라비 덤불은 악기 키(R)로 꺼내 들려준다
                case TutorialStage.Probe:
                    if (CallRules.Enabled) return Hint("tutorial.call", "Cheer", TutorialScreen.Habitat);
                    return Hint("tutorial.probe", "Play", TutorialScreen.Habitat);
                case TutorialStage.Calm: return Hint("tutorial.calm", "Rhythm", TutorialScreen.Habitat);
                case TutorialStage.ReturnHome:
                    // 돌의 노래를 아직 못 배웠으면 돌아가기 전에 노래하는 돌부터 찾게 한다(돌은 빈터에 꼭 놓인다, VisitContext.NeedStoneSong).
                    if (StonePending) return Hint("tutorial.find_stone", "Interact", TutorialScreen.Habitat);
                    return Hint("tutorial.return_home", null, TutorialScreen.Habitat); // 아래 출구는 서식지에만 있다(지도 결과 창 뒤에 남던 버그)
                case TutorialStage.Companion: return Hint("tutorial.companion", "Interact", TutorialScreen.Village);
                default: return default(TutorialPrompt);
            }
        }

        private static TutorialPrompt OnceCard(TutorialOnce once)
        {
            switch (once)
            {
                case TutorialOnce.FierceIntro: return Card("tutorial.once.fierce", "Cheer", TutorialScreen.Other);
                case TutorialOnce.CalmFailed: return Card("tutorial.once.calm_failed", "Sneak", TutorialScreen.Other);
                case TutorialOnce.VillageIntro: return Card("tutorial.once.village", null, TutorialScreen.Other);
                case TutorialOnce.HerdIntro: return Card("tutorial.once.herd", "Sneak", TutorialScreen.Other);
                case TutorialOnce.SongUse: return Card("tutorial.once.song", null, TutorialScreen.Other);
                case TutorialOnce.HiddenListen: return Card(CallRules.Enabled ? "tutorial.once.call" : "tutorial.once.hidden", null, TutorialScreen.Other);
                case TutorialOnce.CompanionIntro: return Card("tutorial.once.companion", "Cheer", TutorialScreen.Other);
                case TutorialOnce.WorkshopIntro: return Card("tutorial.once.b_workshop", null, TutorialScreen.Other);
                case TutorialOnce.RanchIntro: return Card("tutorial.once.b_ranch", null, TutorialScreen.Other);
                case TutorialOnce.NurseryIntro: return Card("tutorial.once.b_nursery", null, TutorialScreen.Other);
                case TutorialOnce.StageIntro: return Card("tutorial.once.b_stage", null, TutorialScreen.Other);
                case TutorialOnce.CabinIntro: return Card("tutorial.once.b_cabin", null, TutorialScreen.Other);
                case TutorialOnce.CabinRest: return Card("tutorial.once.cabin_rest", null, TutorialScreen.Other);
                case TutorialOnce.BoardIntro: return Card("tutorial.once.b_board", null, TutorialScreen.Other);
                case TutorialOnce.PeddlerIntro: return Card("tutorial.once.b_peddler", null, TutorialScreen.Other);
                case TutorialOnce.BandTimingIntro: return Card("tutorial.once.band_timing", null, TutorialScreen.Other);
                case TutorialOnce.RanchZones: return Card("tutorial.once.ranch_zones", null, TutorialScreen.Other);
                case TutorialOnce.BossGuide: return Card("tutorial.once.boss", "Cheer", TutorialScreen.Other); // 동료 스킬 = 응원 키
                case TutorialOnce.BossConcert: return Card("tutorial.once.boss_concert", "Cheer", TutorialScreen.Other); // 동료 솔로 = 응원 키
                case TutorialOnce.TraceIntro: return Card("tutorial.once.trace", null, TutorialScreen.Other);
                case TutorialOnce.TimeIntro: return Card("tutorial.once.time", null, TutorialScreen.Other);
                case TutorialOnce.WorkIntro: return Card("tutorial.once.work", null, TutorialScreen.Other);
                case TutorialOnce.TodaySong: return Card("tutorial.once.today_song", null, TutorialScreen.Other);
                case TutorialOnce.Welcome: return Card("tutorial.once.invite", null, TutorialScreen.Other);
                case TutorialOnce.Outing: return Card("tutorial.once.outing", null, TutorialScreen.Other);
                case TutorialOnce.LevelIntro: return Card("tutorial.once.level", null, TutorialScreen.Other);
                default: return default(TutorialPrompt);
            }
        }

        /// <summary>설명 카드를 지금 띄워도 되는지. 이야기 장면·메뉴 같은 다른 창이 떠 있으면(카드 자신 포함) 닫힐 때까지 기다린다.</summary>
        public static bool CardMayOpen(TutorialPrompt prompt, bool anyScreenOpen)
        {
            return prompt.Kind == PromptKind.Card && !anyScreenOpen;
        }

        /// <summary>한 번 카드의 안내(글 키·키 행동). 도움말 다시 보기(TutorialHelpBook)가 본 카드를 다시 띄울 때 쓴다.</summary>
        public static TutorialPrompt CardFor(TutorialOnce once)
        {
            return OnceCard(once);
        }

        /// <summary>순서 단계의 설명 카드(환영 카드 등). 카드가 아닌 단계면 빈 값.</summary>
        public static TutorialPrompt StageCardFor(TutorialStage stage)
        {
            var p = new TutorialFlow(null).StagePrompt(stage);
            return p.Kind == PromptKind.Card ? p : default(TutorialPrompt);
        }

        /// <summary>
        /// 설명 카드로 뜰 수 있는 글 키 전부(순서 단계 카드 + 한 번 카드). 카드 그림 표(TutorialArt)가 빠짐없이 그림을 갖는지 테스트가 이걸로 본다.
        /// 새 카드를 더하면 여기에 저절로 들어온다(같은 StagePrompt·OnceCard를 돌려 본다).
        /// </summary>
        public static List<string> CardTextKeys()
        {
            var list = new List<string>();
            var probe = new TutorialFlow(null);
            foreach (TutorialStage stage in Enum.GetValues(typeof(TutorialStage)))
            {
                var p = probe.StagePrompt(stage);
                if (p.Kind == PromptKind.Card) list.Add(p.TextKey);
            }
            foreach (TutorialOnce once in Enum.GetValues(typeof(TutorialOnce)))
            {
                var p = OnceCard(once);
                if (p.Kind == PromptKind.Card) list.Add(p.TextKey);
            }
            return list;
        }

        private static TutorialPrompt Hint(string key, string keyAction, TutorialScreen screen, float progress = -1f)
        {
            if (progress > 1f) progress = 1f;
            return new TutorialPrompt { Kind = PromptKind.Hint, TextKey = key, KeyAction = keyAction, Screen = screen, Progress = progress };
        }

        private static TutorialPrompt Card(string key, string keyAction, TutorialScreen screen)
        {
            return new TutorialPrompt { Kind = PromptKind.Card, TextKey = key, KeyAction = keyAction, Screen = screen, Progress = -1f };
        }

        /// <summary>설명 카드를 닫았다 (확인 키). 순서 카드면 다음 단계로, 한 번 카드면 본 것으로 적는다. 바뀌었으면 true.</summary>
        public bool DismissCard()
        {
            if (pendingCard != TutorialOnce.None)
            {
                Data.Seen = (TutorialOnce)((int)Data.Seen | BitOf(pendingCard));
                Data.SeenMore |= MoreBitOf(pendingCard);
                pendingCard = TutorialOnce.None;
                return true;
            }
            if (!IsDone && StagePrompt(Data.Stage).Kind == PromptKind.Card)
            {
                stageCardDismissed = true;
                Advance();
                return true;
            }
            return false;
        }

        /// <summary>
        /// 화면이 바뀌었다. 화면 이동으로 끝나는 단계(지도 열기, 서식지 고르기, 돌아가기)를 넘긴다.
        /// 앞 단계를 건너뛰고 먼저 해 버린 경우도 받아 준다 (예: 바로 서식지로 가면 지도 단계도 끝난 것).
        /// </summary>
        public bool OnScreen(TutorialScreen screen)
        {
            var s = Data.Stage;
            // 안내가 뜨기 전에 마을로 와 버렸으면(돌을 못 찾고 돌아옴 등) 하늘이 바뀐 마을에서라도 시간 도움말을 띄운다.
            if (screen == TutorialScreen.Village && s == TutorialStage.ReturnHome && HasSeen(TutorialOnce.CompanionIntro)) ShowOnce(TutorialOnce.TimeIntro);
            if (screen == TutorialScreen.Map && s == TutorialStage.GoToMap) return Advance();
            if (screen == TutorialScreen.Habitat && (s == TutorialStage.GoToMap || s == TutorialStage.PickHabitat)) return JumpTo(TutorialStage.Move);
            // 서식지 단계 도중 마을로 돌아오면 다음에 서식지에 갔을 때 이어서 가르친다. 다 배웠으면 동료 단계.
            // 돌의 노래를 못 배운 채 마을에 오면(동료는 이미 있음) 단계를 그대로 둬 다음 서식지에서 돌 찾기 안내를 다시 띄운다.
            if (screen == TutorialScreen.Village && s == TutorialStage.ReturnHome && StonePending && Data.CompanionJoined) return false;
            if (screen == TutorialScreen.Village && s == TutorialStage.ReturnHome) return Data.CompanionJoined ? JumpTo(TutorialStage.Done) : Advance();
            return false;
        }

        // 첫 나들이를 마쳤는지. 노래하는 돌을 못 찾고 돌아오면 순서 단계는 ReturnHome에 머물지만(다음 서식지에서 돌 안내를 이어 줌)
        // 마을에서는 목장 안내가 나와야 한다. 안 그러면 돌을 지나친 사람만 마을에서 안내가 끊긴다.
        private bool FirstTripDone { get { return IsDone || (Data.Stage == TutorialStage.ReturnHome && Data.CompanionJoined); } }

        /// <summary>마을로 돌아온 뒤 안내가 켜져 있는지(첫 나들이를 마친 뒤에만).</summary>
        public bool GuideRunning { get { return FirstTripDone && Data.VillageGuide == VillageGuideRules.Running; } }

        /// <summary>마을로 돌아온 뒤 안내를 시작하거나 끝낸다. 화면이 바뀔 때 부른다. 바뀌었으면 true.</summary>
        public bool UpdateGuide(TutorialScreen screen, SaveData save)
        {
            if (!FirstTripDone || save == null) return false;
            if (Data.VillageGuide == VillageGuideRules.NotStarted && screen == TutorialScreen.Village)
            {
                Data.VillageGuide = VillageGuideRules.StartState(save);
                return true;
            }
            // 할 일을 다 하고 마을을 나섰다.
            if (GuideRunning && (screen == TutorialScreen.Map || screen == TutorialScreen.Habitat) && GuideStep(save) == VillageGuideStep.GoOut)
            {
                Data.VillageGuide = VillageGuideRules.Finished;
                return true;
            }
            return false;
        }

        public VillageGuideStep GuideStep(SaveData save)
        {
            return GuideRunning && save != null ? VillageGuideRules.StepOf(save, HasSeen(TutorialOnce.RanchIntro)) : VillageGuideStep.None;
        }

        /// <summary>
        /// 놀이 중 시간이 흘렀다. moving = 이동 키를 누르고 있음, sneaking = 살금살금 키도 같이 누름.
        /// 걷기·살금살금 단계는 실제로 그만큼 해 보면 끝난다 (글을 읽기만 해서는 안 끝남).
        /// </summary>
        public bool Tick(float deltaSeconds, bool moving, bool sneaking)
        {
            if (pendingCard != TutorialOnce.None) return false;
            // "마을로 돌아가요" 안내가 처음 뜰 때 시간 도움말: 돌아가면 벌써 낮이라, 구역을 옮길 때 알리면 늦다(사용자 지적).
            // 동료 카드를 본 뒤에만: 테이밍 결과 창이 떠 있는 동안 끼어들거나 동료 카드 자리를 빼앗지 않게.
            if (Data.Stage == TutorialStage.ReturnHome && !StonePending && HasSeen(TutorialOnce.CompanionIntro) && ShowOnce(TutorialOnce.TimeIntro)) return true;
            if (Data.Stage == TutorialStage.Move && moving)
            {
                meter += deltaSeconds;
                if (meter >= MoveSeconds) return Advance();
            }
            else if (Data.Stage == TutorialStage.Sneak && moving && sneaking)
            {
                meter += deltaSeconds;
                if (meter >= SneakSeconds) return Advance();
            }
            return false;
        }

        /// <summary>목동 레벨 카드가 뜨기 전에 마을이 조용해야 하는 시간(초).</summary>
        public const float LevelCardQuietSeconds = 1.5f;
        private float levelQuiet;

        /// <summary>
        /// 목동 레벨 도움말: 경험치를 얻은 뒤 마을에서 다른 창·카드 없이 잠깐 조용할 때 한 번 띄운다.
        /// 왜 테이밍 직후가 아닌가: 첫 테이밍 뒤에는 동료·가락·시간 카드가 이어서 떠서 또 띄우면 읽지 않고 넘긴다.
        /// 왜 일(신호)이 아니라 경험치를 보나: 이 카드가 생기기 전부터 하던 저장에서도 한 번은 나와야 한다.
        /// calm = 마을이고 건물 창·아침 소식·다른 카드가 하나도 안 떠 있음. 바뀌었으면 true.
        /// </summary>
        public bool TickLevelCard(float deltaSeconds, bool calm, int shepherdExp)
        {
            if (HasSeen(TutorialOnce.LevelIntro)) return false;
            if (!calm || shepherdExp <= 0 || pendingCard != TutorialOnce.None)
            {
                levelQuiet = 0f;
                return false;
            }
            levelQuiet += deltaSeconds;
            return levelQuiet >= LevelCardQuietSeconds && ShowOnce(TutorialOnce.LevelIntro);
        }

        /// <summary>다른 화면이 알려 준 일. 단계를 넘기거나 한 번 카드를 띄운다. 바뀌었으면 true.</summary>
        public bool OnSignal(TutorialSignal signal)
        {
            switch (signal)
            {
                case TutorialSignal.FierceNoticed: return ShowOnce(TutorialOnce.FierceIntro);
                case TutorialSignal.CalmFailed: return ShowOnce(TutorialOnce.CalmFailed);
                case TutorialSignal.PanelOpened: return ShowOnce(TutorialOnce.VillageIntro);
                case TutorialSignal.HerdSeen: return ShowOnce(TutorialOnce.HerdIntro);
                case TutorialSignal.SongHeard: return ShowOnce(TutorialOnce.SongUse);
                case TutorialSignal.ScoreReady: return ShowOnce(TutorialOnce.TodaySong);
                case TutorialSignal.WelcomeReady: return ShowOnce(TutorialOnce.Welcome);
                case TutorialSignal.OutingReady: return ShowOnce(TutorialOnce.Outing);
                case TutorialSignal.HiddenBushSeen: return ShowOnce(TutorialOnce.HiddenListen);
                case TutorialSignal.CompanionCardReady: return ShowOnce(TutorialOnce.CompanionIntro);
                case TutorialSignal.WorkshopOpened: return ShowOnce(TutorialOnce.WorkshopIntro);
                case TutorialSignal.RanchOpened: return ShowOnce(TutorialOnce.RanchIntro);
                case TutorialSignal.RanchZonesOpened: return ShowOnce(TutorialOnce.RanchZones);
                case TutorialSignal.NurseryOpened: return ShowOnce(TutorialOnce.NurseryIntro);
                case TutorialSignal.StageOpened: return ShowOnce(TutorialOnce.StageIntro);
                case TutorialSignal.CabinOpened: return ShowOnce(TutorialOnce.CabinIntro);
                case TutorialSignal.CabinRestReady: return ShowOnce(TutorialOnce.CabinRest);
                case TutorialSignal.BoardOpened: return ShowOnce(TutorialOnce.BoardIntro);
                case TutorialSignal.PeddlerOpened: return ShowOnce(TutorialOnce.PeddlerIntro);
                case TutorialSignal.BandTimingShown: return ShowOnce(TutorialOnce.BandTimingIntro);
                case TutorialSignal.BossMet: return ShowOnce(TutorialOnce.BossGuide);
                case TutorialSignal.BossConcertReady: return ShowOnce(TutorialOnce.BossConcert);
                case TutorialSignal.TraceFound: return ShowOnce(TutorialOnce.TraceIntro);
                case TutorialSignal.WorkTabOpened: return ShowOnce(TutorialOnce.WorkIntro);
                case TutorialSignal.ZoneTraveled: return ShowOnce(TutorialOnce.TimeIntro);
            }
            var s = Data.Stage;
            switch (signal)
            {
                // 덤불을 살펴봤으면 걷기·살금살금을 덜 했어도 넘긴다 (이미 할 줄 안다는 뜻).
                case TutorialSignal.BushInspected:
                    if (s >= TutorialStage.Move && s <= TutorialStage.FindBush) return JumpTo(TutorialStage.Probe);
                    break;
                case TutorialSignal.InstrumentFound:
                    if (s >= TutorialStage.Move && s <= TutorialStage.Probe) return JumpTo(TutorialStage.Calm);
                    break;
                case TutorialSignal.CalmSucceeded:
                    if (s >= TutorialStage.Move && s <= TutorialStage.Calm) return JumpTo(TutorialStage.ReturnHome);
                    break;
                case TutorialSignal.ProbeEnded:
                    // 달래기가 성공 없이 끝나면(실패·그만둠·멀어짐) "몸짓으로 대답해요"·"악기를 들려줘요" 안내가
                    // 달래기 창 없이 서식지에 계속 남았다(사용자 지적). 다음 숨은 라비를 찾는 단계로 되돌린다.
                    if (s == TutorialStage.Probe || s == TutorialStage.Calm) return BackTo(TutorialStage.FindBush);
                    break;
                case TutorialSignal.CompanionPicked:
                    if (s == TutorialStage.Companion || s == TutorialStage.ReturnHome) return JumpTo(TutorialStage.Done);
                    break;
                case TutorialSignal.CompanionJoined:
                    // 첫 라비가 서식지에서 바로 동료가 됐으면 마을에서 고르는 단계는 필요 없다. 돌아가기 안내는 그대로 둔다.
                    Data.CompanionJoined = true;
                    if (s == TutorialStage.Companion) return JumpTo(TutorialStage.Done);
                    break;
            }
            return false;
        }

        /// <summary>그 한 번 카드를 이미 봤는지(목장 창이 소개 카드 뒤에 구역 카드를 고를 때).</summary>
        public bool HasSeen(TutorialOnce once)
        {
            return ((int)Data.Seen & BitOf(once)) != 0 || (Data.SeenMore & MoreBitOf(once)) != 0;
        }

        private bool ShowOnce(TutorialOnce once)
        {
            if (HasSeen(once) || pendingCard != TutorialOnce.None) return false;
            pendingCard = once;
            return true;
        }

        /// <summary>
        /// 한 번 카드가 "봤음" 기록(Data.Seen)에서 차지하는 비트. 1·2·4·8은 원래 비트 값이라 그대로 쓰고,
        /// 9 이후 값은 겹치지 않는 높은 비트(1 << (값 + 4))를 쓴다. 예전엔 9(=8|1)·10(=8|2)을 그대로 OR 해서
        /// 무리 카드를 본 뒤에는 새 가락·노래 자리 카드가 다시는 안 떴다(봤다고 잘못 판단한 버그).
        /// </summary>
        public static int BitOf(TutorialOnce once)
        {
            int v = (int)once;
            if (v <= 0 || v >= FirstMore) return 0;
            if (v <= 8 && (v & (v - 1)) == 0) return v;
            return 1 << (v + 4);
        }

        private const int FirstMore = 27;

        /// <summary>27번 카드부터의 "봤음" 비트(Data.SeenMore). 그 앞 카드는 0.</summary>
        public static int MoreBitOf(TutorialOnce once)
        {
            int v = (int)once;
            return v >= FirstMore ? 1 << (v - FirstMore) : 0;
        }

        /// <summary>튜토리얼 건너뛰기 (옵션에서 끄거나 "건너뛰기"를 눌렀을 때).</summary>
        public void Skip()
        {
            pendingCard = TutorialOnce.None;
            Data.VillageGuide = VillageGuideRules.Finished; // 건너뛴 사람에게는 마을 안내도 나오지 않는다
            JumpTo(TutorialStage.Done);
        }

        private bool Advance()
        {
            return JumpTo(Data.Stage + 1);
        }

        /// <summary>앞 단계로 되돌린다(달래기를 못 마치고 창이 닫혔을 때만 쓴다). 바뀌었으면 true.</summary>
        private bool BackTo(TutorialStage stage)
        {
            if (stage >= Data.Stage) return false;
            Data.Stage = stage;
            meter = 0f;
            stageCardDismissed = false;
            return true;
        }

        private bool JumpTo(TutorialStage stage)
        {
            if (stage <= Data.Stage) return false;
            Data.Stage = stage > TutorialStage.Done ? TutorialStage.Done : stage;
            meter = 0f;
            stageCardDismissed = false;
            return true;
        }
    }
}
