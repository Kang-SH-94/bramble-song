// 역할: 모니터가 알려 준 해상도 목록에서 옵션에 보여 줄 칸을 고른다 (겹친 것, 너무 작은 것 빼기, 화면비 이름 붙이기).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). Unity 쪽에서 Screen.resolutions를 넘겨준다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public struct ScreenSize
    {
        public int Width;
        public int Height;

        public ScreenSize(int width, int height)
        {
            Width = width;
            Height = height;
        }

        public override string ToString()
        {
            return Width + " × " + Height;
        }
    }

    public static class ResolutionRules
    {
        /// <summary>
        /// 같은 크기(주사율만 다른 것)를 하나로 합치고 최소 크기보다 작은 것을 빼서 작은 것부터 늘어놓는다.
        /// 목록이 비면 지금 화면 크기 하나를 남긴다.
        /// </summary>
        public static List<ScreenSize> Choices(IList<ScreenSize> reported, ScreenSize current)
        {
            var result = new List<ScreenSize>();
            for (int i = 0; i < reported.Count; i++)
            {
                var s = reported[i];
                if (s.Width < SettingsRules.MinWidth || s.Height < SettingsRules.MinHeight) continue;
                if (IndexOf(result, s.Width, s.Height) >= 0) continue;
                result.Add(s);
            }
            result.Sort((a, b) => a.Width != b.Width ? a.Width.CompareTo(b.Width) : a.Height.CompareTo(b.Height));
            if (result.Count == 0) result.Add(current);
            return result;
        }

        /// <summary>
        /// 모니터가 안 알려 줘도 늘 고를 수 있는 크기. 왜: 모니터·그래픽 드라이버에 따라 Screen.resolutions가 1920×1080 하나만
        /// 줄 때가 있어, 창 모드로 바꿔도 더 작은 창을 고를 수 없었다(12-26 테스터).
        /// </summary>
        private static readonly ScreenSize[] Common =
        {
            new ScreenSize(960, 540), new ScreenSize(1280, 720), new ScreenSize(1280, 800), new ScreenSize(1366, 768),
            new ScreenSize(1440, 900), new ScreenSize(1600, 900), new ScreenSize(1680, 1050), new ScreenSize(1920, 1080),
            new ScreenSize(1920, 1200), new ScreenSize(2560, 1080), new ScreenSize(2560, 1440), new ScreenSize(2560, 1600),
            new ScreenSize(3440, 1440), new ScreenSize(3840, 2160),
        };

        /// <summary>옵션에 보여 줄 크기: 모니터가 알려 준 것 + 흔한 크기 가운데 모니터 안에 들어가는 것 + 모니터 크기.</summary>
        public static List<ScreenSize> ChoicesFor(IList<ScreenSize> reported, ScreenSize monitor)
        {
            var all = new List<ScreenSize>(reported);
            for (int i = 0; i < Common.Length; i++)
                if (Common[i].Width <= monitor.Width && Common[i].Height <= monitor.Height) all.Add(Common[i]);
            all.Add(monitor);
            return Choices(all, monitor);
        }

        /// <summary>
        /// 화면 모드와 저장된 크기로 실제 쓸 크기를 정한다(옵션 글자와 적용이 같은 값을 쓰게 한곳에서).
        /// 테두리 없는 창은 늘 모니터 크기. 창 모드에서 아직 안 골랐거나 모니터보다 크면 한 단계 작은 창으로 연다:
        /// 모니터와 같은 크기의 창은 제목 줄만큼 화면 밖으로 밀려난다.
        /// </summary>
        public static ScreenSize Effective(WindowMode mode, int width, int height, ScreenSize monitor)
        {
            if (mode == WindowMode.Borderless) return monitor;
            bool unset = width <= 0 || height <= 0;
            if (mode == WindowMode.Windowed && (unset || width > monitor.Width || height > monitor.Height)) return DefaultWindow(monitor);
            return unset ? monitor : new ScreenSize(width, height);
        }

        /// <summary>모니터보다 가로·세로 모두 작은 흔한 크기 가운데 가장 넓은 것. 없으면(아주 작은 모니터) 모니터 크기.</summary>
        private static ScreenSize DefaultWindow(ScreenSize monitor)
        {
            var best = monitor;
            long bestArea = 0;
            for (int i = 0; i < Common.Length; i++)
            {
                var s = Common[i];
                long area = (long)s.Width * s.Height;
                if (s.Width >= monitor.Width || s.Height >= monitor.Height || area <= bestArea) continue;
                best = s;
                bestArea = area;
            }
            return best;
        }

        public static int IndexOf(List<ScreenSize> list, int width, int height)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i].Width == width && list[i].Height == height) return i;
            return -1;
        }

        /// <summary>"16:9", "16:10", "21:9" 같은 화면비 이름. 흔한 비율이 아니면 약분한 값.</summary>
        public static string AspectName(int width, int height)
        {
            if (width <= 0 || height <= 0) return string.Empty;
            float r = (float)width / height;
            if (Near(r, 16f / 9f)) return "16:9";
            if (Near(r, 16f / 10f)) return "16:10";
            if (Near(r, 21f / 9f) || Near(r, 64f / 27f) || Near(r, 43f / 18f)) return "21:9";
            if (Near(r, 32f / 9f)) return "32:9";
            if (Near(r, 4f / 3f)) return "4:3";
            int g = Gcd(width, height);
            return (width / g) + ":" + (height / g);
        }

        private static bool Near(float a, float b)
        {
            return a > b - 0.02f && a < b + 0.02f;
        }

        private static int Gcd(int a, int b)
        {
            while (b != 0) { int t = a % b; a = b; b = t; }
            return a;
        }
    }
}
