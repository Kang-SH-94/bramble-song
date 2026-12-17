// 역할: 큰 라비 그림(초상)이 지금 어떤 "자세 그림"을 보일지 고른다(정면·경계·편안함·기쁨·노래, 아니면 부위가 움직이는 옆모습).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). CalmHud(달래기)와 DexPanel(도감)이 고르고, RabiPortrait가 그 자세 그림을 그린다.
// 왜 상황마다 자세를 바꾸나: 한 장(옆모습)만 숨 쉬면 라비가 무슨 기분인지 안 보인다. 달래기 전엔 경계하고, 잘 대답하면 기뻐하고,
//   좋아하는 가락을 찾으면 따라 노래하는 모습이 "음악으로 마음을 연다"는 핵심 재미를 눈으로 보여 준다.
// 달래기 진행 중 기본은 옆모습: 몸짓(꼬리·앞발·귀·고개)을 부위 움직임으로 보여 줘야 대답할 몸짓을 읽을 수 있다.
namespace BrambleSong.Logic
{
    /// <summary>자세 그림 종류. 파일 이름(RabiPoses/&lt;id&gt;/&lt;이름&gt;.bytes)과 같은 순서. 숫자를 직접 적는다(작업 규칙 9번).</summary>
    public enum PortraitPoseKind
    {
        /// <summary>옆모습: 부위 층(RabiPortraits)으로 숨·깜빡임·몸짓을 움직인다.</summary>
        Side = 0,
        Front = 1,
        Alert = 2,
        Relax = 3,
        Happy = 4,
        Sing = 5,
    }

    public static class PortraitPoseRules
    {
        /// <summary>기능 스위치(작업 규칙 9번): 끄면 늘 옆모습만 그린다(예전과 같다).</summary>
        public static readonly bool Enabled = true;

        /// <summary>마디를 깨끗이 대답한 뒤 기쁨 자세를 보이는 시간(초). 반응 뛰기(0.55초)보다 길게: 그림이 바뀐 게 눈에 들어올 만큼.</summary>
        public const double HappySeconds = 1.2;
        /// <summary>좋아하는 가락을 찾은 뒤 따라 노래하는 시간(초).</summary>
        public const double SingSeconds = 1.8;
        /// <summary>도감에서 그림을 누른 뒤 정면을 보는 시간(초).</summary>
        public const double FrontSeconds = 1.8;
        /// <summary>자세가 바뀔 때 앞 그림이 사라지고 새 그림이 나타나는 시간(초). 바로 바꾸면 깜빡여 보인다(작업 규칙 10번).</summary>
        public const double FadeSeconds = 0.18;

        /// <summary>파일 이름(확장자 없이). Side는 자세 그림이 아니라 null.</summary>
        public static string FileName(PortraitPoseKind k)
        {
            switch (k)
            {
                case PortraitPoseKind.Front: return "front";
                case PortraitPoseKind.Alert: return "alert";
                case PortraitPoseKind.Relax: return "relax";
                case PortraitPoseKind.Happy: return "happy";
                case PortraitPoseKind.Sing: return "sing";
                default: return null;
            }
        }

        /// <summary>
        /// 달래기 화면의 자세. waiting: 시작 전(대기). motifAge: 좋아하는 가락을 찾은 뒤 지난 초, cleanAge: 마디를 깨끗이 대답한 뒤 지난 초
        /// (일어나지 않았으면 음수나 큰 수). 노래가 기쁨보다 앞선다(더 드문 일이라 더 또렷이).
        /// </summary>
        public static PortraitPoseKind ForCalm(bool waiting, double motifAge, double cleanAge)
        {
            if (!Enabled) return PortraitPoseKind.Side;
            if (waiting) return PortraitPoseKind.Alert;
            if (motifAge >= 0 && motifAge < SingSeconds) return PortraitPoseKind.Sing;
            if (cleanAge >= 0 && cleanAge < HappySeconds) return PortraitPoseKind.Happy;
            return PortraitPoseKind.Side;
        }

        /// <summary>
        /// 달래기 화면의 자세를 세션에서 바로 고른다. 세션이 없으면(시작 전 준비 화면) 경계 자세.
        /// 왜: 준비 화면에서 빈 세션의 시각을 읽다가 NullReferenceException이 나서 큰 그림과 그 뒤 화면(게이지·안내)이 통째로 안 그려졌다(시험 소감).
        /// </summary>
        public static PortraitPoseKind ForCalm(CalmSession ses, double now)
        {
            if (ses == null) return ForCalm(true, -1, -1);
            return ForCalm(false, now - ses.LastMotifAt, now - ses.LastPhraseCleanAt);
        }

        /// <summary>도감의 자세: 평소엔 편안히 쉬고, 그림을 누르면(clickAge초 전) 잠깐 정면을 본다.</summary>
        public static PortraitPoseKind ForDex(double clickAge)
        {
            if (!Enabled) return PortraitPoseKind.Side;
            if (clickAge >= 0 && clickAge < FrontSeconds) return PortraitPoseKind.Front;
            return PortraitPoseKind.Relax;
        }

        /// <summary>자세가 바뀐 뒤 age초에 새 그림의 불투명도(0→1). 그 사이 앞 그림은 1-이 값.</summary>
        public static float FadeIn(double age)
        {
            if (age <= 0) return 0f;
            if (age >= FadeSeconds) return 1f;
            return (float)(age / FadeSeconds);
        }
    }
}
