// 역할: 테이밍창 뒤에 깔 풍경을 고르려고 지금 어디서 만났는지(서식지·별빛 숲)를 알려 주는 쪽.
// 붙이는 곳: 없음 (인터페이스). 서식지(HabitatController)만 쓴다. 테이밍 테스트는 만난 곳이 없어 붙이지 않고, 그 라비가 사는 곳 풍경이 나온다.
using BrambleSong.Logic;

namespace BrambleSong
{
    public interface ICalmPlace
    {
        /// <summary>지금 테이밍하는 라비 뒤에 깔 풍경.</summary>
        TamingScene CalmScene { get; }
    }
}
