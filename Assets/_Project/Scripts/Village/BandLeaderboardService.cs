// 역할: 공연 순위표를 고르는 곳(스팀 연결 자리). 지금은 저장 파일에 남기는 내 순위표(LocalBandLeaderboard)만 돌려준다.
// 붙이는 곳: 없음 (일반 C# 클래스). BandConcert가 한 번 만들어 들고 있고, 무대 창 기록 탭이 BandConcert.Board로 읽는다.
// 스팀 연결(출시 준비 때 할 일):
//   1) Steamworks.NET을 넣고 IBandLeaderboard를 구현한 SteamBandLeaderboard를 만든다.
//      Submit: SteamUserStats.FindOrCreateLeaderboard(BandLeaderboardNames.For(곡, 난이도), 내림차순, 숫자) →
//              UploadLeaderboardScore(KeepBest, 점수, 상세값[랭크, 풀콤보, 도전 비트]). 주간 의뢰를 깬 판은 BandLeaderboardNames.Weekly(주)에도.
//      Top: DownloadLeaderboardEntries(친구 / 내 주변) 결과를 BandBoardEntry(Name = 친구 이름)로 바꾼다. 비동기라 받을 때까지는 내 순위표를 보여 준다.
//   2) 아래 Create에서 스팀이 켜져 있으면(SteamManager.Initialized) 그것을 돌려주고, 아니면 내 순위표로 돌아온다.
//   스팀이 꺼져 있거나 오프라인이어도 내 순위표에는 늘 같이 남긴다(기록이 사라지지 않게).
using BrambleSong.Logic;

namespace BrambleSong.Village
{
    public static class BandLeaderboardService
    {
        public static IBandLeaderboard Create()
        {
            return new LocalBandLeaderboard();
        }
    }
}
