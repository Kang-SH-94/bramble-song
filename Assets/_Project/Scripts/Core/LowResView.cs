// 역할: 세계를 960×540 그림판(두 배 해상도)에 그린 뒤 창에 맞춰 키워 보여 준다. 정수배로 딱 맞으면 점 필터(가장 선명),
// 아니면 창을 채우도록 부드럽게 늘린다(ViewFit). HUD는 ScreenRect 기준으로 480×270 설계 배치를 쓴다.
// 붙이는 곳: GameRoot가 만드는 WorldCamera에 스스로 붙는다.
// 그리기 방식은 URP 2D(Assets/_Project/Rendering)다. 렌더 텍스처 + OnGUI 방식은 URP에서도 그대로 돌아서, 옮길 때 화면이 바뀌지 않게 이 방식을 지켰다.
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    [RequireComponent(typeof(Camera))]
    public sealed class LowResView : MonoBehaviour
    {
        private Camera cam;
        private RenderTexture target;

        /// <summary>마지막으로 그린 화면 영역(픽셀). HUD가 같은 배율로 그릴 때 쓴다.</summary>
        public Rect ScreenRect { get; private set; }
        public int Scale { get; private set; }

        /// <summary>주변광 색. 그림판을 화면에 옮길 때 곱한다(AmbientLightController가 시간대마다 바꾼다). 흰색이면 그대로.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static Color AmbientTint = Color.white;

        // 빠른 Play(도메인 다시 읽기 끔)라 정적 값이 지난 Play에서 남는다. Play마다 맨 먼저(씬보다 앞) 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            AmbientTint = Color.white; // 지난 Play의 밤 색이 타이틀에 남지 않게
        }

        private void Awake()
        {
            cam = GetComponent<Camera>();
            target = new RenderTexture(Units.RenderWidth, Units.RenderHeight, 16, RenderTextureFormat.ARGB32)
            {
                filterMode = FilterMode.Point,
                name = "LowResTarget",
            };
            target.Create();
            cam.targetTexture = target;
        }

        private void OnDestroy()
        {
            if (cam != null) cam.targetTexture = null;
            if (target != null) target.Release();
        }

        /// <summary>세계 좌표를 실제 화면 GUI 좌표(왼쪽 위 0,0)로 바꾼다. 머리 위 말풍선 등에 쓴다.</summary>
        public Vector2 WorldToGui(Vector3 world)
        {
            var vp = cam.WorldToViewportPoint(world);
            return new Vector2(ScreenRect.x + vp.x * ScreenRect.width, ScreenRect.y + (1 - vp.y) * ScreenRect.height);
        }

        private void OnGUI()
        {
            // 순서는 모든 이벤트(Layout 포함)에서 return보다 먼저 정한다 (GuiOrder 설명 참고).
            GUI.depth = GuiOrder.World; // 다른 OnGUI(HUD)보다 뒤에 그린다
            if (Event.current.type != EventType.Repaint) return;
            bool smooth;
            float s = BrambleSong.Logic.ViewFit.Scale(Screen.width, Screen.height, Units.RenderWidth, Units.RenderHeight, out smooth);
            // 딱 맞는 정수배가 아니면 부드럽게 늘려 창을 채운다(1440p 등). 바뀔 때만 필터를 바꾼다(매 프레임 쓰기 없음).
            var filter = smooth ? FilterMode.Bilinear : FilterMode.Point;
            if (target.filterMode != filter) target.filterMode = filter;
            // Scale: 480×270 설계 기준 배율(정수). HUD 글자 배율 계산에 쓰던 값이라 뜻을 지킨다.
            Scale = Mathf.Max(1, Mathf.FloorToInt(s * Units.RenderScale));
            float w = Units.RenderWidth * s, h = Units.RenderHeight * s;
            ScreenRect = new Rect(Mathf.Floor((Screen.width - w) / 2), Mathf.Floor((Screen.height - h) / 2), w, h);
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = AmbientTint;
            GUI.DrawTexture(ScreenRect, target, ScaleMode.StretchToFill, false);
            GUI.color = Color.white;
        }
    }
}
