// 역할: 아직 짓지 않은 건물 터 위에 "악기 공방 지을 곳" 같은 이름표를 띄워, 무엇을 어디에 지을 수 있는지 멀리서도 보이게 한다.
// 붙이는 곳: 없음 (정적 도구). VillageScreen.OnGUI가 창·도감이 닫혀 있을 때 부른다.
// 왜: 빈 터가 흙바닥일 뿐이라 테스트에서 "악기 사는 곳은 없어?"라는 질문이 나왔다. 악기는 악기 공방에서 만드는데, 공방 터가 그 자리인지 문 앞에 가야만 알 수 있었다.
// 움직이지 않는 이름표다 (출구 표지만 살짝 움직여서 눈이 갈 곳을 하나로 둔다).
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Village
{
    public static class VillagePlotSigns
    {
        /// <summary>빈 터 그림(24px = 1.5타일) 위로 띄울 높이(타일).</summary>
        private const float TilesAbovePlot = 1.9f;

        private static readonly GUIContent measure = new GUIContent();
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): ResetStatics가 Play마다 직접 되돌린다
        private static readonly string[] measuredText = new string[(int)VillageSpot.Cabin + 1];
        [NoAutoStaticsCleanup]
        private static readonly float[] measuredWidth = new float[(int)VillageSpot.Cabin + 1];
        [NoAutoStaticsCleanup]
        private static float measuredScale;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            for (int i = 0; i < measuredText.Length; i++) { measuredText[i] = null; measuredWidth[i] = 0; }
            measuredScale = 0;
        }

        /// <param name="texts">VillageSpot 숫자별 이름표 글. null이면 그 자리는 그리지 않는다(지은 건물).</param>
        public static void Draw(LowResView view, float s, string[] texts)
        {
            if (Event.current.type != EventType.Repaint || view == null || texts == null) return;
            var st = Hud.Style(10, TextAnchor.MiddleCenter, false);
            if (measuredScale != s)
            {
                measuredScale = s;
                for (int i = 0; i < measuredText.Length; i++) measuredText[i] = null;
            }
            for (int i = 0; i < texts.Length && i < measuredText.Length; i++)
            {
                string text = texts[i];
                if (string.IsNullOrEmpty(text)) continue;
                // 글 너비는 글이 바뀔 때만 잰다 (OnGUI는 매 프레임 돌아서 새 메모리를 만들지 않으려고).
                if (!ReferenceEquals(measuredText[i], text))
                {
                    measuredText[i] = text;
                    measure.text = text;
                    measuredWidth[i] = st.CalcSize(measure).x;
                }
                var foot = VillageLayout.Footprint((VillageSpot)i);
                Vector2 anchor = view.WorldToGui(new Vector3(foot.CenterX, foot.Y + TilesAbovePlot, 0));
                float w = Mathf.Round(measuredWidth[i] + 12 * s), h = 15 * s;
                var box = new Rect(Mathf.Round(anchor.x - w / 2), Mathf.Round(anchor.y - h), w, h);
                Hud.Box(box, 0.75f);
                GUI.Label(box, text, st);
            }
        }
    }
}
