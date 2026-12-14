// 역할: 세계를 480×270 그림판에 그린 뒤, 화면에 정수배로 키워 보여 준다(픽셀이 번지거나 떨리지 않게, 작업 규칙 10번).
// 붙이는 곳: GameRoot가 만드는 WorldCamera에 스스로 붙는다.
// URP 설정 없이도 동작하게 렌더 텍스처 + OnGUI로 그린다. 그림 스레드가 URP 2D와 Pixel Perfect Camera로 바꾸면 이 컴포넌트는 끈다.
using UnityEngine;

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
        public static Color AmbientTint = Color.white;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            target = new RenderTexture(Units.ScreenWidth, Units.ScreenHeight, 16, RenderTextureFormat.ARGB32)
            {
                filterMode = FilterMode.Point,
                name = "LowResTarget",
            };
            target.Create();
            cam.targetTexture = target;
            CreateScreenCamera();
        }

        /// <summary>
        /// 화면에 바로 그리는 카메라가 하나도 없으면 Game 창에 "Display 1 No cameras rendering" 안내가 뜬다.
        /// 세계는 그림판에 그리고 OnGUI로 옮기므로, 아무것도 안 그리고 검게 지우기만 하는 작은 카메라를 하나 둔다.
        /// </summary>
        private void CreateScreenCamera()
        {
            var go = new GameObject("ScreenClearCamera");
            go.transform.SetParent(transform, false);
            var clear = go.AddComponent<Camera>();
            clear.cullingMask = 0;
            clear.clearFlags = CameraClearFlags.SolidColor;
            clear.backgroundColor = Color.black;
            clear.depth = cam.depth - 1;
            clear.orthographic = true;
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
            int scale = Mathf.Max(1, Mathf.Min(Screen.width / Units.ScreenWidth, Screen.height / Units.ScreenHeight));
            // 창이 480×270보다 작으면 1배 아래로 줄이되 비율은 지킨다.
            float s = scale;
            if (Screen.width < Units.ScreenWidth || Screen.height < Units.ScreenHeight)
                s = Mathf.Min((float)Screen.width / Units.ScreenWidth, (float)Screen.height / Units.ScreenHeight);
            Scale = scale;
            float w = Units.ScreenWidth * s, h = Units.ScreenHeight * s;
            ScreenRect = new Rect(Mathf.Floor((Screen.width - w) / 2), Mathf.Floor((Screen.height - h) / 2), w, h);
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = AmbientTint;
            GUI.DrawTexture(ScreenRect, target, ScaleMode.StretchToFill, false);
            GUI.color = Color.white;
        }
    }
}
