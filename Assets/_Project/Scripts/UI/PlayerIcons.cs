// 역할: 음악 플레이어 단추 그림(재생·멈춤·다음·이전·순서대로·섞기·한 곡 반복·목록·접기·숨기기·더하기·지우기·끌기 손잡이). 도형 계산으로 한 번 그려 두고 색을 입혀 쓴다.
// 붙이는 곳: 없음 (정적 도구). MusicPlayerHud·MusicPlayerScreen이 부른다.
// 왜 UiIcon(8×8 픽셀)을 안 쓰나: 단추가 작고 뜻이 비슷한 화살표가 많아 8칸으로는 섞기와 반복이 구분되지 않는다. 새 부드러운 글꼴과도 어울린다.
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.UI
{
    public enum PlayerIcon { Play = 0, Pause = 1, Next = 2, Previous = 3, InOrder = 4, Shuffle = 5, RepeatOne = 6, List = 7, Fold = 8, Close = 9, Plus = 10, Check = 11, Up = 12, Down = 13, Note = 14, Dot = 15, Grip = 16 }

    public static class PlayerIcons
    {
        private const int Size = 64, Samples = 4;

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Texture2D[] textures = new Texture2D[17];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { System.Array.Clear(textures, 0, textures.Length); }

        public static void Draw(Rect r, PlayerIcon icon, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(UiSkin.Snapped(r), Texture(icon));
            GUI.color = old;
        }

        private static Texture2D Texture(PlayerIcon icon)
        {
            var tex = textures[(int)icon];
            if (tex != null) return tex;
            tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int hit = 0;
                    for (int k = 0; k < Samples * Samples; k++)
                    {
                        // 0~24 칸 좌표(위가 0). 한 점을 열여섯 번 나눠 재어 가장자리를 부드럽게 한다.
                        float u = (x + (k % Samples + 0.5f) / Samples) * 24f / Size, v = (y + (k / Samples + 0.5f) / Samples) * 24f / Size;
                        if (Inside(icon, u, v)) hit++;
                    }
                    px[(Size - 1 - y) * Size + x] = new Color32(255, 255, 255, (byte)(hit * 255 / (Samples * Samples)));
                }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            textures[(int)icon] = tex;
            return tex;
        }

        // ---------- 도형 (24×24 칸) ----------

        private static bool Inside(PlayerIcon icon, float x, float y)
        {
            switch (icon)
            {
                case PlayerIcon.Play: return RoundTri(x, y, 8, 6, 8, 18, 18, 12, 1.8f);
                case PlayerIcon.Pause: return Line(x, y, 8, 6, 8, 18, 2.2f) || Line(x, y, 16, 6, 16, 18, 2.2f);
                case PlayerIcon.Next: return RoundTri(x, y, 6, 7, 6, 17, 13.5f, 12, 1.6f) || Line(x, y, 18, 6.5f, 18, 17.5f, 1.4f);
                case PlayerIcon.Previous: return Inside(PlayerIcon.Next, 24 - x, y);
                case PlayerIcon.InOrder: // 고리 화살표: 끝나면 처음부터
                    return Loop(x, y);
                case PlayerIcon.RepeatOne:
                    return Loop(x, y) || Line(x, y, 12.3f, 9.2f, 12.3f, 14.8f, 0.9f) || Line(x, y, 12.3f, 9.2f, 10.8f, 10.3f, 0.8f);
                case PlayerIcon.Shuffle: // 엇갈린 두 화살표
                    return Line(x, y, 3, 7, 7, 7, 1.1f) || Line(x, y, 7, 7, 14, 17, 1.1f) || Line(x, y, 14, 17, 17, 17, 1.1f) || Tri(x, y, 17, 13.4f, 17, 20.6f, 22, 17)
                        || Line(x, y, 3, 17, 7, 17, 1.1f) || Line(x, y, 7, 17, 9.4f, 13.6f, 1.1f) || Line(x, y, 11.6f, 10.4f, 14, 7, 1.1f) || Line(x, y, 14, 7, 17, 7, 1.1f) || Tri(x, y, 17, 3.4f, 17, 10.6f, 22, 7);
                case PlayerIcon.List:
                    return Line(x, y, 9, 6, 20, 6, 1.2f) || Line(x, y, 9, 12, 20, 12, 1.2f) || Line(x, y, 9, 18, 20, 18, 1.2f) || Disc(x, y, 4.5f, 6, 1.5f) || Disc(x, y, 4.5f, 12, 1.5f) || Disc(x, y, 4.5f, 18, 1.5f);
                case PlayerIcon.Fold: return Line(x, y, 5, 15, 12, 8.5f, 1.3f) || Line(x, y, 12, 8.5f, 19, 15, 1.3f);
                case PlayerIcon.Close: return Line(x, y, 6, 6, 18, 18, 1.3f) || Line(x, y, 18, 6, 6, 18, 1.3f);
                case PlayerIcon.Plus: return Line(x, y, 12, 5, 12, 19, 1.4f) || Line(x, y, 5, 12, 19, 12, 1.4f);
                case PlayerIcon.Check: return Line(x, y, 5, 12.5f, 10, 17.5f, 1.4f) || Line(x, y, 10, 17.5f, 19.5f, 7, 1.4f);
                case PlayerIcon.Up: return Tri(x, y, 5, 16.5f, 19, 16.5f, 12, 7.5f);
                case PlayerIcon.Down: return Tri(x, y, 5, 7.5f, 19, 7.5f, 12, 16.5f);
                case PlayerIcon.Note: return Disc(x, y, 8, 18, 3.3f) || Disc(x, y, 17.5f, 16, 3.3f) || Box(x, y, 9.6f, 5.5f, 11.3f, 18) || Box(x, y, 19.1f, 3.5f, 20.8f, 16) || Quad(x, y);
                case PlayerIcon.Grip: return Disc(x, y, 8, 5, 1.9f) || Disc(x, y, 8, 12, 1.9f) || Disc(x, y, 8, 19, 1.9f) || Disc(x, y, 16, 5, 1.9f) || Disc(x, y, 16, 12, 1.9f) || Disc(x, y, 16, 19, 1.9f);
                default: return Disc(x, y, 12, 12, 11.5f);
            }
        }

        private static bool Loop(float x, float y)
        {
            // 둥근 네모 고리에서 위 오른쪽과 아래 왼쪽을 끊고 그 자리에 화살촉을 단다.
            float dx = Mathf.Max(Mathf.Abs(x - 12) - 4f, 0), dy = Mathf.Abs(y - 12);
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            bool ring = d > 4.9f && d < 7.1f;
            if (ring && (Box(x, y, 12.5f, 3, 17.5f, 8) || Box(x, y, 6.5f, 16, 11.5f, 21))) ring = false;
            return ring || Tri(x, y, 12.5f, 2, 12.5f, 10, 17.5f, 6) || Tri(x, y, 11.5f, 14, 11.5f, 22, 6.5f, 18);
        }

        // 음표 두 개를 잇는 굵은 빗금
        private static bool Quad(float x, float y) { float t = 5.5f - (x - 9.6f) * 2f / 11.2f; return x >= 9.6f && x <= 20.8f && y >= t && y <= t + 3.4f; }

        private static bool Box(float x, float y, float x0, float y0, float x1, float y1) { return x >= x0 && x <= x1 && y >= y0 && y <= y1; }
        private static bool Disc(float x, float y, float cx, float cy, float r) { return (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r; }

        private static bool Line(float x, float y, float x0, float y0, float x1, float y1, float half)
        {
            float dx = x1 - x0, dy = y1 - y0;
            float t = Mathf.Clamp01(((x - x0) * dx + (y - y0) * dy) / (dx * dx + dy * dy));
            return Disc(x, y, x0 + dx * t, y0 + dy * t, half);
        }

        // 모서리가 둥근 세모: 작은 세모의 세 변을 굵은 선으로 두른다
        private static bool RoundTri(float x, float y, float ax, float ay, float bx, float by, float cx, float cy, float r)
        {
            return Tri(x, y, ax, ay, bx, by, cx, cy) || Line(x, y, ax, ay, bx, by, r) || Line(x, y, bx, by, cx, cy, r) || Line(x, y, cx, cy, ax, ay, r);
        }

        private static bool Tri(float x, float y, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float a = (bx - ax) * (y - ay) - (by - ay) * (x - ax), b = (cx - bx) * (y - by) - (cy - by) * (x - bx), c = (ax - cx) * (y - cy) - (ay - cy) * (x - cx);
            return (a >= 0 && b >= 0 && c >= 0) || (a <= 0 && b <= 0 && c <= 0);
        }
    }
}
