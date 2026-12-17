// 역할: 마을 의뢰 게시판 위 알림 이름표에 무엇을 몇 개 띄울지 정하는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). VillageScreen이 이름표 글을 고를 때 부른다.
// 왜: 끝낼 수 있는 의뢰와 받을 수 있는 수집 기록 보상을 한 숫자로 합쳐 "끝낸 의뢰 1개"로 띄워,
//     의뢰를 다 했는데도 의뢰가 남은 것처럼 보였다(수집 기록 보상이 1개였던 버그). 둘을 따로 센다.
namespace BrambleSong.Logic
{
    /// <summary>게시판 이름표 종류.</summary>
    public enum BoardSignKind
    {
        None = 0,
        /// <summary>건넬 수 있는 의뢰만 있다.</summary>
        Requests = 1,
        /// <summary>받을 수집 기록 보상만 있다.</summary>
        Rewards = 2,
        /// <summary>둘 다 있다.</summary>
        Both = 3,
    }

    public static class BoardSignRules
    {
        /// <summary>건넬 수 있는 의뢰 수와 받을 수 있는 보상 수로 이름표 종류를 고른다.</summary>
        public static BoardSignKind Pick(int readyRequests, int claimableRewards)
        {
            bool req = readyRequests > 0, rew = claimableRewards > 0;
            if (req && rew) return BoardSignKind.Both;
            if (req) return BoardSignKind.Requests;
            if (rew) return BoardSignKind.Rewards;
            return BoardSignKind.None;
        }

        /// <summary>저장에서 건넬 수 있는 의뢰 수를 센다(수집 기록 보상은 넣지 않는다).</summary>
        public static int ReadyRequests(SaveData save)
        {
            int n = 0;
            foreach (var r in save.Requests) if (RequestRules.CanComplete(save, r)) n++;
            return n;
        }
    }
}
