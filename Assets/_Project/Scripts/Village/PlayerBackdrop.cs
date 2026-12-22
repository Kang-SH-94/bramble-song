// 역할: 음악 플레이어 바탕 그림. 지금 듣는 노래의 그림을 아주 흐리게 만들어 밤하늘 색 위에 비친다(곡마다 창 색이 조금씩 달라진다).
// 붙이는 곳: 없음 (정적 도구). MusicPlayerHud(위쪽 칸)와 MusicPlayerScreen(목록 창)이 같이 쓴다.
// 성능: 48×32 작은 그림을 곡이 바뀔 때 한 번만 만들고, 그릴 때는 크게 늘리기만 한다(흐린 그림이라 늘려도 티가 안 난다).
using BrambleSong.Logic;
using BrambleSong.UI;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Village
{
    public static class PlayerBackdrop
    {
        private const int W = 48, H = 32, Blur = 5, Passes = 3;
        /// <summary>노래 그림이 비치는 세기(위 끝, 아래 끝). 글이 잘 읽히게 아래로 갈수록 어둡다.</summary>
        private const float GlowTop = 0.30f, GlowBottom = 0.10f;

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Texture2D texture;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static BandSongId? made;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            texture = null; // 지난 Play의 텍스처는 Play가 끝나며 이미 지워졌다
            made = null;
        }

        /// <summary>바탕. song이 null이면 그림 없는 밤하늘 색.</summary>
        public static Texture2D Get(BandSongId? song)
        {
            if (texture != null && made == song) return texture;
            if (texture == null)
                texture = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            made = song;
            var glow = song.HasValue ? SmallPicture(SongPickerScreen.PictureOf(song.Value)) : null;
            if (glow != null)
                for (int i = 0; i < Passes; i++) { glow = Smooth(glow, true); glow = Smooth(glow, false); }
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
            {
                float up = y / (H - 1f); // 텍스처는 아래 줄부터라 0 = 아래
                var night = Color.Lerp(UiSkin.PlayerBottom, UiSkin.PlayerTop, up);
                float k = glow != null ? Mathf.Lerp(GlowBottom, GlowTop, up) : 0f;
                for (int x = 0; x < W; x++)
                {
                    var c = glow != null ? Color.Lerp(night, glow[y * W + x], k) : night;
                    c.a = 1f;
                    px[y * W + x] = c;
                }
            }
            texture.SetPixels(px);
            texture.Apply(false);
            return texture;
        }

        // PictureCache의 그림은 메모리를 아끼려고 읽을 수 없게 올려 둬서, 원본을 잠깐 읽어 띄엄띄엄 뽑고 바로 지운다.
        private static Color[] SmallPicture(string path)
        {
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null) return null;
            var full = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            bool ok = full.LoadImage(asset.bytes, false);
            Resources.UnloadAsset(asset);
            Color[] small = null;
            if (ok)
            {
                small = new Color[W * H];
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                        small[y * W + x] = full.GetPixel((int)((x + 0.5f) * full.width / W), (int)((y + 0.5f) * full.height / H));
            }
            Object.Destroy(full);
            return small;
        }

        // 가로 또는 세로로 이웃 평균. 세 번 되풀이하면 부드러운 번짐이 된다.
        private static Color[] Smooth(Color[] from, bool across)
        {
            var to = new Color[from.Length];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var sum = Color.clear;
                    for (int d = -Blur; d <= Blur; d++)
                    {
                        int sx = across ? Mathf.Clamp(x + d, 0, W - 1) : x, sy = across ? y : Mathf.Clamp(y + d, 0, H - 1);
                        sum += from[sy * W + sx];
                    }
                    to[y * W + x] = sum / (Blur * 2 + 1);
                }
            return to;
        }
    }
}
