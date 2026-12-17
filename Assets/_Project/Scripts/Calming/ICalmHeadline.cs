// 역할: 달래기(테이밍) 시작 대기 화면 가운데에 크게 띄울 한 줄 소식("하프 소리에 라비가 귀를 쫑긋!")을 주는 쪽.
// 붙이는 곳: 없음 (인터페이스). 서식지(HabitatController)만 쓴다. 노래 테스트 화면은 소식이 없어 붙이지 않는다.
namespace BrambleSong
{
    public interface ICalmHeadline
    {
        /// <summary>대기 화면에 띄울 소식. 없으면 null.</summary>
        string CalmHeadline { get; }
    }
}
