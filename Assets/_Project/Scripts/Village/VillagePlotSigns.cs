// 역할: 아직 짓지 않은 건물 터 위에 "악기 공방 터" 같은 짧은 이름표를 띄워, 무엇을 어디에 지을 수 있는지 멀리서도 보이게 한다.
// 붙이는 곳: 없음 (정적 도구). VillageScreen.OnGUI가 창·도감이 닫혀 있을 때 부른다.
// 왜: 빈 터가 흙바닥일 뿐이라 테스트에서 "악기 사는 곳은 없어?"라는 질문이 나왔다. 악기는 악기 공방에서 만드는데, 공방 터가 그 자리인지 문 앞에 가야만 알 수 있었다.
// 움직이지 않는 이름표다 (출구 표지만 살짝 움직여서 눈이 갈 곳을 하나로 둔다).
// 자리: 이름표 아래 끝을 그 자리 그림의 위 끝 + 간격에 두고(SignStackRules), 서로 겹치면 위로 비키고 화면 끝에서는 안으로 당긴다.
// HUD 칸(왼쪽 위 목동·목표 등)에 걸리는 이름표는 그 동안 그리지 않는다.
// 예전에는 밑동 + 1.9타일에 띄워 공사 터 팻말 판과 겹쳐 보였다(사용자 지적, 12-18).
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Village
{
    public static class VillagePlotSigns
    {
        /// <summary>그림 위 끝과 이름표 사이 간격(타일).</summary>
        private const float GapAboveArt = 0.3f;
        /// <summary>옆으로 비켜도 그림 가운데에서 이만큼은 이름표가 덮고 있어야 한다(화면 배율 1 픽셀). 안 그러면 누구 이름표인지 모른다.</summary>
        private const float KeepOverArt = 16f;
        /// <summary>그림 위 끝을 모를 때(그림이 아직 없을 때) 밑동 위로 띄울 높이(타일).</summary>
        private const float FallbackTilesAbove = 1.9f;

        private static readonly GUIContent measure = new GUIContent();
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): ResetStatics가 Play마다 직접 되돌린다
        private static readonly string[] measuredText = new string[VillageLayout.SpotCount];
        [NoAutoStaticsCleanup]
        private static readonly float[] measuredWidth = new float[VillageLayout.SpotCount];
        [NoAutoStaticsCleanup]
        private static float measuredScale;
        // 자리 고르기용 칸(매 프레임 새로 만들지 않게 한 번만 만든다).
        [NoAutoStaticsCleanup]
        private static readonly float[] centerX = new float[VillageLayout.SpotCount];
        [NoAutoStaticsCleanup]
        private static readonly float[] bottom = new float[VillageLayout.SpotCount];
        [NoAutoStaticsCleanup]
        private static readonly float[] widths = new float[VillageLayout.SpotCount];
        [NoAutoStaticsCleanup]
        private static readonly float[] lefts = new float[VillageLayout.SpotCount];
        [NoAutoStaticsCleanup]
        private static readonly bool[] active = new bool[VillageLayout.SpotCount];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            for (int i = 0; i < measuredText.Length; i++) { measuredText[i] = null; measuredWidth[i] = 0; active[i] = false; }
            measuredScale = 0;
        }

        /// <param name="texts">VillageSpot 숫자별 이름표 글. null이면 그 자리는 그리지 않는다(지은 건물).</param>
        /// <param name="people">이웃 머리와 느낌표 칸. 이름표가 얼굴이나 느낌표를 덮지 않게 그 위로 올린다.</param>
        /// <param name="artTops">VillageSpot 숫자별 그 자리 그림의 위 끝(세계 y). NaN이면 밑동 + 1.9타일.</param>
        public static void Draw(LowResView view, float s, string[] texts, float[] artTops, VillagePeopleBoxes people)
        {
            if (Event.current.type != EventType.Repaint || view == null || texts == null) return;
            var st = Hud.Style(10, TextAnchor.MiddleCenter, false);
            if (measuredScale != s)
            {
                measuredScale = s;
                for (int i = 0; i < measuredText.Length; i++) measuredText[i] = null;
            }
            float h = 18 * s; // 글꼴 한 줄 + 종이 칸 테
            for (int i = 0; i < measuredText.Length; i++)
            {
                string text = i < texts.Length ? texts[i] : null;
                active[i] = !string.IsNullOrEmpty(text);
                if (!active[i]) continue;
                // 글 너비는 글이 바뀔 때만 잰다 (OnGUI는 매 프레임 돌아서 새 메모리를 만들지 않으려고).
                if (!ReferenceEquals(measuredText[i], text))
                {
                    measuredText[i] = text;
                    measure.text = text;
                    measuredWidth[i] = st.CalcSize(measure).x;
                }
                var foot = VillageLayout.Footprint((VillageSpot)i);
                float top = artTops != null && i < artTops.Length && !float.IsNaN(artTops[i]) ? artTops[i] + GapAboveArt : foot.Y + FallbackTilesAbove;
                Vector2 anchor = view.WorldToGui(new Vector3(foot.CenterX, top, 0));
                centerX[i] = anchor.x;
                bottom[i] = anchor.y;
                widths[i] = Mathf.Round(measuredWidth[i] + 12 * s);
            }
            var screen = view.ScreenRect;
            SignStackRules.Resolve(centerX, bottom, widths, h, active, screen.x, screen.xMax, 2 * s, lefts);
            // 살짝 걸리면 옆으로 비킨다. 위로 올리면 뒤에 있는 큰 나무에 걸린 것처럼 보인다(사용자 지적). 많이 걸릴 때만 위로.
            SignStackRules.SlideBesidePeople(centerX, lefts, bottom, widths, h, active, 2 * s, KeepOverArt * s, screen.x, screen.xMax, people.Left, people.Top, people.Width, people.Height);
            SignStackRules.LiftOverPeople(lefts, bottom, widths, h, active, 2 * s, people.Left, people.Top, people.Width, people.Height);
            SignStackRules.HideUnderHud(HudZones.Current, lefts, bottom, widths, h, active);
            for (int i = 0; i < measuredText.Length; i++)
            {
                if (!active[i]) continue;
                var box = new Rect(Mathf.Round(lefts[i]), Mathf.Round(bottom[i] - h), widths[i], h);
                Hud.Box(box, 0.75f);
                Hud.Label(box, texts[i], st);
            }
        }
    }
}
