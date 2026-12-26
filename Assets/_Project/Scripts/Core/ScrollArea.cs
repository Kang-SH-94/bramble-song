// 역할: 줄 수가 늘어나는 글 목록을 정해진 칸 안에만 그리게 하는 공용 굴림 칸. 다 들어가면 그냥 그리고, 넘칠 때만 잘라서 휠로 굴린다.
// 붙이는 곳: 없음 (결과 창들이 하나씩 들고 Begin/End로 줄 그리기를 감싼다).
// 왜: 결과 창에 소식이 많으면 글이 창 아래로 넘치고 버튼이 글을 덮었다(공연 결과 창 지적). 창마다 따로 굴림을 만들지 않게 한곳에 둔다.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class ScrollArea
    {
        private const float LineStep = 20f, BarW = 3f;

        private Rect view;
        private float offset, max, total;

        /// <summary>창을 새로 열 때 맨 위로 되돌린다.</summary>
        public void Reset() { offset = 0; }

        /// <summary>칸을 열고 첫 줄을 그릴 자리를 돌려준다. 넘칠 때는 좌표 기준이 칸 왼쪽 위로 바뀐다. 끝나면 꼭 End를 부른다.</summary>
        public Vector2 Begin(Rect area, float contentHeight, float s)
        {
            view = area;
            total = contentHeight;
            max = DexScrollRules.MaxOffset(contentHeight, area.height);
            if (max <= 0) { offset = 0; return new Vector2(area.x, area.y); }
            var e = Event.current;
            if (e.type == EventType.ScrollWheel && area.Contains(e.mousePosition))
            {
                offset = DexScrollRules.Step(offset, e.delta.y, LineStep * s, max);
                e.Use();
            }
            offset = Mathf.Min(offset, max); // 창 크기가 바뀌면 범위도 바뀐다
            GUI.BeginGroup(area);
            HudZones.BeginAllowEdge(); // 칸 안 좌표 + 밖은 잘려 안 보인다
            return new Vector2(0, -offset);
        }

        public void End(float s)
        {
            if (max <= 0) return;
            HudZones.EndAllowEdge();
            GUI.EndGroup();
            // 더 있다는 것을 알리는 막대: 칸 오른쪽 바깥 여백에 둬서 글을 가리지 않는다
            var track = new Rect(view.xMax + 4 * s, view.y, BarW * s, view.height);
            UiSkin.Fill(track, UiSkin.BarEmpty);
            float th = Mathf.Max(12 * s, track.height * view.height / total);
            UiSkin.Fill(new Rect(track.x, track.y + (track.height - th) * offset / max, track.width, th), UiSkin.WoodLight);
        }
    }
}
