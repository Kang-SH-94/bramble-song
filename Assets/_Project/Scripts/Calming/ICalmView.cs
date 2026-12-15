// 역할: 달래기 화면(CalmHud.DrawCalmView)이 그리는 데 필요한 값들. 서식지(HabitatController)와 노래 테스트 화면(시험용)이 같이 쓴다.
// 붙이는 곳: 없음 (인터페이스).
using BrambleSong.Logic;

namespace BrambleSong
{
    public interface ICalmView
    {
        CalmSession Session { get; }
        MonsterSpec CalmSpec { get; }
        Instrument CalmInstrument { get; }
        /// <summary>그 악기의 키 수(악기 등급: 4·6·8). 시작을 기다리는 동안에도 가운데 칸 너비를 맞추려고 쓴다.</summary>
        int CalmKeyCount { get; }
        /// <summary>판정 시계(소리 시계 - 입력 보정).</summary>
        double CalmNow { get; }
        /// <summary>연출용 시계(초).</summary>
        float Elapsed { get; }
        int LastLane { get; }
        float LastLaneAt { get; }
        Judgement LastJudgement { get; }
        double LastOffset { get; }
        float LastJudgeAt { get; }
    }
}
