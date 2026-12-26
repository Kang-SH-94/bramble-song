// 역할: 연주할 때 소리가 닿는 범위까지 퍼지는 금빛 물결을 그린다.
// 붙이는 곳: 없음. HabitatScreen이 하나 만들고 OnGUI에서 Draw, 없어질 때 Dispose를 부른다.
// HUD 층에 그리는 까닭: 세계 그림은 밤 빛에 같이 어두워져 범위가 안 보인다(작업 규칙 2번).
// 성능: 그림 한 장을 처음에 만들어 크기만 바꿔 쓰므로 물결 셋이 그리기 세 번이다(점선 원은 수백 번이었다).
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class PlayWave
    {
        private const float BlendPerSecond = 4f; // 연주를 시작하거나 멈출 때 물결이 뚝 바뀌지 않게 하는 빠르기
        private Texture2D ring;
        private float playing, lastTime;

        /// <summary>center·radius: 화면 좌표의 발 자리와 범위. area 밖(검은 띠)과 아래 키 띠로는 나가지 않는다.</summary>
        public void Draw(Rect area, float bottom, Vector2 center, float radius, bool sounding, float time)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (ring == null)
            {
                ring = new Texture2D(PlayWaveRules.Size, PlayWaveRules.Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                ring.LoadRawTextureData(PlayWaveRules.Pixels());
                ring.Apply(false, true);
            }
            playing = Mathf.MoveTowards(playing, sounding ? 1f : 0f, Mathf.Clamp(time - lastTime, 0f, 0.1f) * BlendPerSecond);
            lastTime = time;
            var old = GUI.color;
            GUI.BeginGroup(new Rect(area.x, area.y, area.width, bottom - area.y));
            for (int i = 0; i < PlayWaveRules.Count; i++)
            {
                float reach = PlayWaveRules.Reach(time, i);
                float a = PlayWaveRules.Alpha(reach, i, playing);
                if (a <= 0.01f) continue;
                float r = radius * reach;
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.DrawTexture(new Rect(center.x - area.x - r, center.y - area.y - r, r * 2f, r * 2f), ring);
            }
            GUI.EndGroup();
            GUI.color = old;
        }

        public void Dispose()
        {
            if (ring != null) Object.Destroy(ring);
            ring = null;
        }
    }
}
