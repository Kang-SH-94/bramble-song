// 역할: 첫 서식지(숲속 빈터·샘가)에 사나운 라비가 언제부터 나올지 정하는 규칙. 엔진 없는 Logic 코드라
// 방문 계획(EncounterRules.Plan)·길목지기·지도 위험 줄이 모두 이 한 곳을 본다.
// 왜: 빈터·샘가의 사나운 라비(성난 멧돼지·폭풍매)는 ★5라 높은 등급 악기가 있어야 테이밍할 수 있는데,
// 초반에 나오면 힘들게 싸우고도 테이밍하지 못했다(12-17 사용자 지적). 늪이 열리는 목동 Lv5부터 나오게 한다.
namespace BrambleSong.Logic
{
    public static class FierceGateRules
    {
        /// <summary>기능 스위치. false면 예전처럼 처음부터 사나운 라비가 나온다.</summary>
        public const bool Enabled = true;

        /// <summary>첫 서식지에 사나운 라비가 나오기 시작하는 목동 레벨(늪이 열리는 레벨과 같다).</summary>
        public const int EarlyHabitatMinLevel = 5;

        /// <summary>처음 배우는 서식지인지(사나운 라비를 늦게 내보내는 곳).</summary>
        public static bool IsEarlyHabitat(HabitatId h)
        {
            return h == HabitatId.Glade || h == HabitatId.Spring;
        }

        /// <summary>이 목동 레벨에서 이 서식지에 사나운 라비(돌아다니는 것·길목지기)가 나와도 되는지.</summary>
        public static bool Allows(HabitatId h, int shepherdLevel)
        {
            if (!Enabled || !IsEarlyHabitat(h)) return true;
            return shepherdLevel >= EarlyHabitatMinLevel;
        }
    }
}
