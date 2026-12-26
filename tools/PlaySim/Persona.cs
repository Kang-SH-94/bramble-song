// 역할: 가상 플레이어 성향(얼마나 잘 찾고, 잘 치고, 어디로 가고, 마을 일을 얼마나 하는지).
// 붙이는 곳: 없음(콘솔 도구 tools/PlaySim). Sim이 읽는다.
// 왜: 한 가지 플레이어만 돌리면 "잘하는 사람" 기준으로만 맞춰진다. 대충 하는 사람·친구 테스트 같은 사람도 같이 본다.
using BrambleSong.Logic;

enum Route
{
    /// <summary>지금 시간·날씨에 못 잡은 라비가 나올 서식지·구역을 골라 간다(도감·힌트를 잘 읽는 사람).</summary>
    Smart = 0,
    /// <summary>열린 서식지를 아무렇게나, 구역도 대개 1구역(지도를 잘 안 보는 사람).</summary>
    Casual = 1,
    /// <summary>한 번 정한 서식지(가장 최근에 열린 곳)를 하루 내내 1→2→3구역으로 걸어 들어간다.</summary>
    Deep = 2,
    /// <summary>친구 테스트처럼 첫 서식지 1·2구역만 오간다(새 곳을 잘 안 감).</summary>
    Homebody = 3,
}

sealed class Persona
{
    public string Name;
    public string Ko;
    public Route Route;
    /// <summary>구역에 숨은 라비를 찾아낼 확률(덤불을 얼마나 살피는지).</summary>
    public double FindChance;
    /// <summary>박에서 벗어나는 정도(초, 표준편차)와 음마다 못 누름·다른 키 누름 확률. 테이밍과 공연을 이 손으로 진짜 쳐 본다(Skill). 사용자 공연 기록이 ±0.026초였다.</summary>
    public double HitSigma, NoteMiss, WrongKey;
    public BandDifficulty ConcertDifficulty = BandDifficulty.Easy;
    /// <summary>구역 덤불 12곳 중 살피는 비율(재료).</summary>
    public double BushFrac;
    /// <summary>하루에 쓰는 시간대 수(4 = 아침~밤 모두).</summary>
    public int SlotsPerDay = 4;
    public double ConcertChance;
    public bool DoesRequests;
    /// <summary>목장이 차면 겹치는 라비를 팔아 자리를 낸다.</summary>
    public bool ManagesRanch;
    /// <summary>먹이를 주는 마리 수(멜이 남을 때).</summary>
    public int FeedCount;
    /// <summary>사나운 라비를 이기고 달랠 확률.</summary>
    public double FierceWin;
    /// <summary>사건(돌 노래·무리·길 잃은 라비)을 끝까지 하는 확률.</summary>
    public double EventDone;

    /// <summary>부르기에서 느낌표를 보고 손을 떼기까지 걸리는 평균 시간(초)과 딴 데 보다 놓칠 확률(멈춤 한 번마다). 기다리던 신호를 보고 손을 떼는 시간이라 0.3~0.4초대로 둔다.</summary>
    public double CallReact = 0.33, CallMiss = 0.03;
    /// <summary>편지·나래 이야기를 그날 이어 갈 확률(이웃에게 말을 거는지).</summary>
    public double QuestDone = 0.95;
    /// <summary>그날 잊지 않고 하는 확률: 오늘의 노래, 저녁 연주, 게시판(의뢰·수집 기록) 받기, 짝짓기, 먹이. 사람은 언제나 잊을 수 있다(12-26 사용자).</summary>
    public double SongDone = 0.7, SerenadeDone = 0.5, ClaimDone = 0.5, BreedDone = 0.1, RequestDone = 1;
    /// <summary>못 끝낸 의뢰를 다른 의뢰로 바꿀 확률(하루 한 번 단추).</summary>
    public double SwapChance = 0.2;
    /// <summary>마중 자리를 잊지 않을 확률(아침에 초대하기, 와 있는 시간에 찾아가기).</summary>
    public double InviteDone = 0.6;
    /// <summary>다음에 지을 것에 멜만 모자라면 다른 것을 사지 않고 모을 확률.</summary>
    public double Saves = 0.5;

    public static Persona[] All()
    {
        return new[]
        {
            new Persona { Name = "smart", InviteDone = 0.95, Ko = "꼼꼼한 수집가", SwapChance = 0.8, Route = Route.Smart, FindChance = 0.9, HitSigma = 0.03, NoteMiss = 0.02, WrongKey = 0.02, ConcertDifficulty = BandDifficulty.Normal, SongDone = 0.95, SerenadeDone = 0.9, ClaimDone = 0.95, BreedDone = 0.5, BushFrac = 0.6, ConcertChance = 0.8, DoesRequests = true, ManagesRanch = true, FeedCount = 3, FierceWin = 0.7, EventDone = 0.9 },
            new Persona { Name = "deep", InviteDone = 0.5, Ko = "깊이 파는 탐험가", Route = Route.Deep, FindChance = 0.8, HitSigma = 0.04, NoteMiss = 0.04, WrongKey = 0.05, ConcertDifficulty = BandDifficulty.Normal, SongDone = 0.7, SerenadeDone = 0.4, ClaimDone = 0.6, BushFrac = 0.8, ConcertChance = 0.3, DoesRequests = true, ManagesRanch = true, FeedCount = 1, FierceWin = 0.6, EventDone = 0.8, CallReact = 0.35, CallMiss = 0.05, QuestDone = 0.8 },
            new Persona { Name = "casual", InviteDone = 0.3, Ko = "대충 하는 사람", Route = Route.Casual, FindChance = 0.6, HitSigma = 0.065, NoteMiss = 0.1, WrongKey = 0.1, SongDone = 0.5, SerenadeDone = 0.2, ClaimDone = 0.2, BushFrac = 0.35, SlotsPerDay = 3, ConcertChance = 0.4, DoesRequests = false, ManagesRanch = false, FeedCount = 0, FierceWin = 0.35, EventDone = 0.5, CallReact = 0.42, CallMiss = 0.15, QuestDone = 0.5 },
            new Persona { Name = "friend", Ko = "친구 테스트 재현", Route = Route.Homebody, FindChance = 0.75, HitSigma = 0.05, NoteMiss = 0.06, WrongKey = 0.07, SongDone = 0.7, SerenadeDone = 0.5, ClaimDone = 0.5, BushFrac = 0.7, ConcertChance = 0.2, DoesRequests = true, ManagesRanch = false, FeedCount = 2, FierceWin = 0.5, EventDone = 0.6, CallReact = 0.38, CallMiss = 0.1, QuestDone = 0.7 },
            // 할 일을 자주 잊는 사람: 손은 친구 테스트와 같고, 약속·의뢰·노래·먹이를 절반 넘게 잊는다.
            new Persona { Name = "forget", InviteDone = 0.3, Ko = "자주 잊는 사람", SwapChance = 0, Route = Route.Homebody, FindChance = 0.65, HitSigma = 0.05, NoteMiss = 0.06, WrongKey = 0.07, SongDone = 0.3, SerenadeDone = 0.15, ClaimDone = 0.15, BreedDone = 0, RequestDone = 0.35, BushFrac = 0.5, ConcertChance = 0.15, DoesRequests = true, ManagesRanch = false, FeedCount = 0, FierceWin = 0.5, EventDone = 0.5, CallReact = 0.38, CallMiss = 0.1, QuestDone = 0.35 },
        };
    }
}
