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
            new ScreenSize(960, 540), new ScreenSize(1024, 576), new ScreenSize(1120, 630), new ScreenSize(1280, 720), new ScreenSize(1280, 800), new ScreenSize(1366, 768),
            new ScreenSize(1440, 900), new ScreenSize(1600, 900), new ScreenSize(1680, 1050), new ScreenSize(1920, 1080),
            new ScreenSize(1920, 1200), new ScreenSize(2560, 1080), new ScreenSize(2560, 1440), new ScreenSize(2560, 1600),
            new ScreenSize(3440, 1440), new ScreenSize(3840, 2160),
        };

        /// <summary>창의 제목 줄과 작업 표시줄 자리. 창 높이는 모니터에서 이만큼 뺀 값까지만 쓴다(화면 배율이 크면 이 줄들도 커져서 비율로도 잡는다).</summary>
        public const int WindowFrameMinHeight = 80;
        public const float WindowFrameShare = 0.1f;

        /// <summary>
        /// 옵션에 보여 줄 크기: 모니터가 알려 준 것 + 흔한 크기 가운데 그 화면 모드에서 모니터 안에 들어가는 것.
        /// 모니터보다 큰 것은 드라이버가 알려 줘도 뺀다(고르면 화면 밖으로 나간다).
        /// </summary>
        public static List<ScreenSize> ChoicesFor(WindowMode mode, IList<ScreenSize> reported, ScreenSize monitor)
        {
            // 테두리 없는 창에서 작은 크기를 고르면 창 모드가 되므로(ModeFor) 창에 들어가는 크기 + 모니터 크기를 보여 준다
            if (mode == WindowMode.Borderless)
            {
                var sizes = ChoicesFor(WindowMode.Windowed, reported, monitor);
                sizes.Add(monitor);
                return Choices(sizes, monitor);
            }
            var all = new List<ScreenSize>();
            for (int i = 0; i < reported.Count; i++) if (Fits(mode, reported[i], monitor)) all.Add(reported[i]);
            for (int i = 0; i < Common.Length; i++) if (Fits(mode, Common[i], monitor)) all.Add(Common[i]);
            // 창 모드의 처음 크기, 전체 화면의 모니터 크기는 늘 목록에 있어야 ◀▶로 옮길 수 있다.
            var first = Effective(mode, 0, 0, monitor);
            all.Add(first);
            return Choices(all, first);
        }

        /// <summary>
        /// 크기를 골랐을 때 쓸 화면 모드. 테두리 없는 창은 늘 모니터 크기라, 더 작은 크기를 고르면 창 모드로 바꾼다.
        /// 왜: 처음 값이 테두리 없는 창인데 해상도 칸이 모니터 크기(가장 큰 값)에서 잠겨 있어, 최대에서 다시 내릴 수 없었다(12-26 테스터).
        /// </summary>
        public static WindowMode ModeFor(WindowMode mode, ScreenSize picked, ScreenSize monitor)
        {
            if (mode != WindowMode.Borderless) return mode;
            return picked.Width == monitor.Width && picked.Height == monitor.Height ? WindowMode.Borderless : WindowMode.Windowed;
        }

        /// <summary>
        /// 화면 모드를 바꾼다. 전체 화면으로 갈 때는 고른 크기를 지워 모니터 크기로 시작한다(그 뒤 더 작게 고르는 것은 그대로 된다).
        /// 왜: 창 모드에서 쓰던 작은 크기가 그대로 남으면 화면 전체로 늘어나 흐려진다.
        /// </summary>
        public static void SwitchMode(SettingsData d, WindowMode next)
        {
            if (next == WindowMode.Fullscreen && d.WindowMode != WindowMode.Fullscreen) { d.ResolutionWidth = 0; d.ResolutionHeight = 0; }
            d.WindowMode = next;
        }

        /// <summary>그 화면 모드에서 이 크기가 모니터 밖으로 나가지 않는지. 창 모드는 제목 줄·작업 표시줄 자리까지 본다.</summary>
        public static bool Fits(WindowMode mode, ScreenSize size, ScreenSize monitor)
        {
            int room = monitor.Height;
            if (mode == WindowMode.Windowed) room -= System.Math.Max(WindowFrameMinHeight, (int)(monitor.Height * WindowFrameShare));
            return size.Width <= monitor.Width && size.Height <= room;
        }

        /// <summary>
        /// 화면 모드와 저장된 크기로 실제 쓸 크기를 정한다(옵션 글자와 적용이 같은 값을 쓰게 한곳에서).
        /// 테두리 없는 창은 늘 모니터 크기. 아직 안 골랐거나 고른 크기가 모니터 밖으로 나가면
        /// 전체 화면은 모니터 크기, 창 모드는 모니터에 들어가는 창으로 연다.
        /// </summary>
        public static ScreenSize Effective(WindowMode mode, int width, int height, ScreenSize monitor)
        {
            if (mode == WindowMode.Borderless) return monitor;
            var chosen = new ScreenSize(width, height);
            if (width > 0 && height > 0 && Fits(mode, chosen, monitor)) return chosen;
            return mode == WindowMode.Windowed ? DefaultWindow(monitor) : monitor;
        }

        /// <summary>모니터보다 작고 들어가는 16:9 크기 가운데 가장 큰 것. 없으면(아주 작은 모니터) 글자가 안 잘리는 가장 작은 창.</summary>
        private static ScreenSize DefaultWindow(ScreenSize monitor)
        {
            var best = new ScreenSize(SettingsRules.MinWidth, SettingsRules.MinHeight);
            for (int i = 0; i < Common.Length; i++)
            {
                var s = Common[i];
                if (s.Width > best.Width && s.Width < monitor.Width && Fits(WindowMode.Windowed, s, monitor) && AspectName(s.Width, s.Height) == "16:9") best = s;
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
