// 역할: 이펙트 조각 그림 넷을 만든다. 명암만 있는 회색 그림에 그 이펙트의 색을 입힌다.
// 붙이는 곳: 없음 (일반 C# 클래스). 공연창(BandSceneHud)과 무대 창 이펙트 칸(BurstSection)이 하나씩 들고 있다가 다 쓰면 Release를 부른다.
// 왜 색을 게임에서 입히나: 이펙트·노래마다 색 그림을 따로 두면 파일이 몇 배로 는다. 작은 그림(96칸)이라 넷을 만드는 데 1밀리초 안팎이고, 이펙트가 바뀔 때만 만든다.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class RhythmBurstPictures
    {
        public const int Count = 4;
        // 회색 그림의 밝기 뜻(그림 도구 make_bursts.py와 같게): 0 테, 0.12 그늘, 0.5 제 색, 0.82 밝은 면, 1 하이라이트
        private const float ShadeAt = 0.12f, MainAt = 0.5f, LightAt = 0.82f;

        private readonly Texture2D[] pictures = new Texture2D[Count];
        private int built = -1;

        public Texture2D this[int i] { get { return pictures[i]; } }

        public void Build(RhythmBurst burst, int song = 0, Color songA = default(Color), Color songB = default(Color))
        {
            int stamp = (int)burst * 100 + song;
            if (built == stamp) return;
            Release();
            built = stamp;
            var look = RhythmBurstLook.Of(burst);
            for (int i = 0; i < Count; i++)
            {
                var color = song == 0 || i < 2 ? look.Colors[i] : i == 2 ? songA : songB;
                pictures[i] = Paint(look.Shapes[i % look.Shapes.Length], color);
            }
        }

        public void Release()
        {
            built = -1;
            for (int i = 0; i < Count; i++)
            {
                if (pictures[i] != null) Object.Destroy(pictures[i]);
                pictures[i] = null;
            }
        }

        private static Texture2D Paint(string path, Color main)
        {
            var source = RhythmSkin.LoadReadable(path);
            if (source == null) return null;
            // 밝기마다 색을 미리 정해 두고(256칸) 픽셀은 표만 본다
            var shade = new Color(main.r * 0.5f, main.g * 0.46f, main.b * 0.54f);
            var edge = new Color(shade.r * 0.55f, shade.g * 0.55f, shade.b * 0.55f);
            var light = Color.Lerp(main, Color.white, 0.5f);
            var shine = Color.Lerp(main, Color.white, 0.93f);
            var ramp = new Color32[256];
            for (int v = 0; v < 256; v++)
            {
                float t = v / 255f;
                ramp[v] = t < ShadeAt ? Color.Lerp(edge, shade, t / ShadeAt)
                    : t < MainAt ? Color.Lerp(shade, main, (t - ShadeAt) / (MainAt - ShadeAt))
                    : t < LightAt ? Color.Lerp(main, light, (t - MainAt) / (LightAt - MainAt))
                    : Color.Lerp(light, shine, (t - LightAt) / (1 - LightAt));
            }
            var px = source.GetPixels32();
            for (int i = 0; i < px.Length; i++)
            {
                byte a = px[i].a;
                px[i] = ramp[px[i].r];
                px[i].a = a;
            }
            var tex = new Texture2D(source.width, source.height, TextureFormat.RGBA32, true) { name = path, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            tex.Apply(true, true); // 읽기용 사본은 메모리에서 내린다
            Object.Destroy(source);
            return tex;
        }
    }
}
