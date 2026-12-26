// 역할: 마을 출구 위에 "서식지 지도" 표지(글 상자 + 아래를 가리키는 화살표)를 띄워, 어디로 나가는지 멀리서도 알아보게 한다.
// 붙이는 곳: 없음 (정적 도구). VillageScreen.OnGUI가 창·도감이 닫혀 있을 때 부른다.
// 왜: 출구가 길 끝일 뿐이라 테스트에서 "마을 출구가 어딘지 표시가 없다"는 지적이 나왔다 (작업 규칙 10번: 다음 입구는 멀리서도 알아보게).
// 움직임은 천천히 1픽셀 위아래로만 (깜빡임·번쩍임 없이, 눈이 편하게).
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Village
{
    public static class VillageExitMarker
    {
        /// <summary>표지를 출구 위 몇 타일에 띄울지. 출구(길 끝)가 화면 맨 아래라 그 위 길 위에 둔다.</summary>
        private const float TilesAboveExit = 1.6f;
        /// <summary>위아래로 흔들리는 빠르기(초당 라디안). 느리게 둔다.</summary>
        private const float BobSpeed = 2.2f;

        private static readonly Color ArrowColor = new Color(0.98f, 0.86f, 0.55f);
        private static readonly GUIContent measure = new GUIContent();
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static string measuredText;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static float measuredScale, measuredWidth;

        // 빠른 Play(도메인 다시 읽기 끔)라 정적 값이 지난 Play에서 남는다. Play마다 맨 먼저(씬보다 앞) 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            measuredText = null;
            measuredScale = 0;
            measuredWidth = 0;
        }

        private static Vector2 AnchorOf(LowResView view)
        {
            var exit = VillageLayout.Exit;
            return view.WorldToGui(new Vector3(exit.CenterX, exit.YMax + TilesAboveExit, 0));
        }

        /// <summary>표지가 아래 키 안내 줄에 걸리지 않고 온전히 보이는지. 아니면 표지를 쉬고 화면 아래 글로 알린다.</summary>
        public static bool Visible(LowResView view, float s)
        {
            return view != null && VillageExitSignRules.SignVisible(AnchorOf(view).y, view.ScreenRect.yMax, s);
        }

        public static void Draw(LowResView view, float s, string text)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text) || !Visible(view, s)) return;
            Vector2 anchor = AnchorOf(view);
            var st = Hud.Style(11, TextAnchor.MiddleCenter, true);
            // 글 너비는 글이나 배율이 바뀔 때만 잰다 (OnGUI는 매 프레임 돌아서 새 GUIContent를 만들지 않으려고).
            if (!ReferenceEquals(measuredText, text) || measuredScale != s)
            {
                measuredText = text;
                measuredScale = s;
                measure.text = text;
                measuredWidth = st.CalcSize(measure).x;
            }
            float bob = Mathf.Round(Mathf.Sin(Time.unscaledTime * BobSpeed)) * s; // -1, 0, 1 픽셀(배율)만
            float w = Mathf.Round(measuredWidth + 16 * s), h = 18 * s;
            var box = new Rect(Mathf.Round(anchor.x - w / 2), Mathf.Round(anchor.y - h - 4 * s + bob), w, h);
            Hud.Box(box, 0.88f);
            Hud.Label(box, text, st);
            // 아래를 가리키는 화살표 (픽셀 3줄 삼각형). 글꼴에 없는 기호(▼)를 쓰지 않으려고 칸으로 그린다.
            float ax = Mathf.Round(anchor.x);
            for (int i = 0; i < 3; i++)
            {
                float half = (3 - i) * s;
                Hud.Fill(new Rect(ax - half, box.yMax + i * s, half * 2, s), ArrowColor);
            }
        }
    }
}
