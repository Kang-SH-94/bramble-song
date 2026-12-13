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
