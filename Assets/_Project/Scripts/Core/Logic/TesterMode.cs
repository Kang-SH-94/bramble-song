// 역할: "테스터 버전" 스위치 한 곳. 시험용 키, 타이틀의 공연·노래 테스트, 플레이 일지, 판정 기록 파일, 새 노래 하트, 시험판 도입 영상이 모두 이것을 본다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 켜고 끄기는 Unity 메뉴 "Bramble Song → 테스터 버전"(TesterSwitch)이 한다.
// 방식: 테스터용 코드는 #if UNITY_EDITOR || LABI_TESTER 안에 두고, 실행할 때 TesterMode.On을 본다.
//   LABI_TESTER는 "공유용 빌드 만들기"(ShareBuild)만 켠다. 그 밖의 빌드에는 코드가 아예 들어가지 않아 켤 방법이 없다.
//   왜 DEBUG(개발 빌드)로 나누지 않나: 출시판의 오류를 찾으려고 개발 빌드를 만들 때 시험용 키까지 따라 들어간다.
// 새 테스터용 기능을 넣을 때 이 스위치에 안 묶으면 자동 검사 tools/check_tester_switch.py가 잡는다.
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    public static class TesterMode
    {
#if UNITY_EDITOR || LABI_TESTER
        [NoAutoStaticsCleanup] // 에디터 설정을 옮겨 둔 값이라 Play 사이에 남아야 한다
        private static bool on = true;

        /// <summary>테스터용 기능을 쓸 수 있는지.</summary>
        public static bool On { get { return on; } }

        /// <summary>에디터 메뉴와 테스트만 부른다.</summary>
        public static void Set(bool value) { on = value; }
#else
        /// <summary>출시 빌드: 늘 꺼짐. 켜는 함수도 없다.</summary>
        public static bool On { get { return false; } }
#endif
    }
}
