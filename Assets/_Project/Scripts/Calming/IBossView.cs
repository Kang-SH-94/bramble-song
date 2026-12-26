// 역할: 우두머리전 화면(BossDuetHud·BossSceneCast·TamingSceneHud)이 그리는 데 필요한 값들. 서식지(HabitatController)와 노래 테스트 화면(시험용)이 같이 쓴다.
// 붙이는 곳: 없음 (인터페이스).
using BrambleSong.Art;
using BrambleSong.Logic;
using BrambleSong.Village;

namespace BrambleSong
{
    public interface IBossView : ICalmView
    {
        /// <summary>겨루는 중인 우두머리전. 보통 테이밍이면 null.</summary>
        BossDuelState Boss { get; }
        /// <summary>1단계가 끝나 2단계 공연 쪽으로 넘어갔는지(기다리는 중과 공연 중).</summary>
        bool BossConcertPart { get; }
        /// <summary>2단계 공연 판. 아직 시작한 적 없으면 null.</summary>
        BandConcert BossConcertRun { get; }
        /// <summary>합주하는 동료가 루미(색 다른 라비)인지. 큰 그림의 색을 고른다.</summary>
        bool BossCompanionIsLumi { get; }
        /// <summary>목동이 든 악기의 모습.</summary>
        HeldInstrument CalmHeldLook();
    }
}
