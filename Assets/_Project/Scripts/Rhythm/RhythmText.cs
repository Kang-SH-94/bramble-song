// 역할: 리듬 화면(공연창·테이밍창)의 큰 글. 둥근 글꼴로 그리고, 톡 튀는 크기 변화는 그리는 틀을 늘려서 한다.
// 붙이는 곳: 없음 (정적 도구). BandSceneHud와 TamingPanelHud가 OnGUI 안에서 부른다.
// 글꼴 크기를 바꾸지 않는 까닭: 크기마다 글꼴 그림을 새로 만들면 느려진다(작업 규칙 1번).
using System.Collections.Generic;
using BrambleSong.Localization;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public static class RhythmText
    {
        // 둥근 글꼴에 글자가 다 있는지는 글이 바뀔 때만 확인한다(글자마다 찾는 일이라 매 프레임 하지 않는다)
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Dictionary<string, bool> roundOk = new Dictionary<string, bool>();

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int roundFor = -1; // 확인한 언어: 언어를 바꾸면 글꼴이 달라져 다시 확인한다

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { roundOk.Clear(); roundFor = -1; }

        /// <summary>칸 가운데의 큰 글. scale은 칸 가운데를 기준으로 한 배율, outline이면 어두운 테.</summary>
        public static void Big(Rect r, string text, int size, Color color, float scale, bool outline, float s)
        {
            if (Event.current.type != EventType.Repaint || color.a <= 0.01f || string.IsNullOrEmpty(text)) return;
            var style = Rounded(text, size);
            var old = GUI.matrix;
            if (scale != 1) GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), r.center);
            if (outline && color.a > 0.9f) UiSkin.OutlinedLabel(r, text, style, color, s * 0.75f);
            else UiSkin.Label(r, text, style, color);
            GUI.matrix = old;
        }

        private static GUIStyle Rounded(string text, int size)
        {
            if (roundFor != (int)Loc.Current || roundOk.Count > 400) { roundOk.Clear(); roundFor = (int)Loc.Current; }
            bool ok;
            if (text[0] >= '0' && text[0] <= '9' && text.Length < 6 && text.IndexOf(' ') < 0) ok = true; // 숫자는 늘 있다(콤보마다 표에 쌓이지 않게)
            else if (!roundOk.TryGetValue(text, out ok)) roundOk[text] = ok = ResultFx.CanRound(text);
            return ok ? ResultFx.RoundStyle(size, TextAnchor.MiddleCenter, true) : Hud.Style(size, TextAnchor.MiddleCenter, true);
        }

        /// <summary>처음에 살짝 크게 튀어나왔다가 제 크기(1)로 돌아온다. k는 0~1.</summary>
        public static float Pop(float k)
        {
            if (k >= 1) return 1;
            float q = k - 1;
            return Mathf.Max(0.01f, 1 + 2.7f * q * q * q + 1.7f * q * q);
        }
    }
}
