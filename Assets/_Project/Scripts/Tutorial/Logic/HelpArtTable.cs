// 역할: 도움말 카드 장면을 새 화풍으로 그릴 때 쓰는 표. 땅 → 배경 그림, 표시(음표·하트·악기) → 아이콘 묶음 칸, 표시가 떠다니는 움직임.
// 붙이는 곳: 없음 (엔진 없는 표). TutorialCardScreen이 HelpArt(그림 읽기)와 함께 읽는다. 검사: HelpArtTableTests.
// 왜: 장면 속 목동·라비·건물은 새 화풍인데 땅·풀·아이콘은 옛 픽셀 그림이라 섞여 보였다. 땅은 실제 서식지·마을 바닥에서 오려 와서
//   카드에서 본 곳을 게임에서 바로 알아본다. 그림은 art-authoring/help-art/build.py가 만든다.
using System;

namespace BrambleSong.Logic
{
    public static class HelpArtTable
    {
        /// <summary>기능 스위치: 끄면 옛 땅 무늬와 옛 표시 그림으로 돌아간다(작업 규칙 9번).</summary>
        public static readonly bool Enabled = true;

        public const string Folder = "HelpArt/", IconFile = Folder + "icons";
        /// <summary>아이콘 묶음 크기와, 설계 1픽셀이 묶음 몇 칸인지.</summary>
        public const int IconW = 512, IconH = 256, IconPerDesign = 7;

        /// <summary>묶음 속 자리(왼쪽 위부터).</summary>
        public struct Icon
        {
            public string Key;
            public int X, Y, W, H;
            public HelpMotion Motion;
            public Icon(string key, int x, int y, int w, int h, HelpMotion motion) { Key = key; X = x; Y = y; W = w; H = h; Motion = motion; }
        }

        // Key는 TutorialArt 겹의 키와 같다.
        private static readonly Icon[] icons =
        {
            new Icon("fx.motion.note.loop", 0, 0, 64, 80, HelpMotion.Rise),
            new Icon("fx.heart.loop", 64, 0, 80, 72, HelpMotion.Beat),
            new Icon("fx.motion.spark.loop", 144, 0, 88, 88, HelpMotion.Beat),
            new Icon("fx.motion.dust.loop", 232, 0, 96, 64, HelpMotion.Puff),
            new Icon("fx.sparkle.loop", 328, 0, 80, 80, HelpMotion.Twinkle),
            new Icon("fx.doze.loop", 408, 0, 96, 96, HelpMotion.Rise),
            new Icon("icon.flute", 0, 112, 112, 112, HelpMotion.Still),
            new Icon("icon.drum", 112, 112, 112, 112, HelpMotion.Still),
            new Icon("icon.harp", 224, 112, 112, 112, HelpMotion.Still),
            new Icon("icon.mood.anxious", 336, 112, 112, 112, HelpMotion.Still),
        };

        public static int IconCount { get { return icons.Length; } }
        public static Icon IconAt(int index) { return icons[index]; }

        /// <summary>이 겹을 새 아이콘으로 그릴 칸 번호, 아니면 -1.</summary>
        public static int IconOf(string layerKey)
        {
            if (!Enabled) return -1;
            for (int i = 0; i < icons.Length; i++) if (icons[i].Key == layerKey) return i;
            return -1;
        }

        /// <summary>이 장면의 배경 그림(Resources/). 없으면 null(옛 땅 무늬를 깐다).</summary>
        public static string BackdropOf(TutorialArtScene scene)
        {
            if (!Enabled || scene == null) return null;
            switch (scene.Ground)
            {
                case "habitat.glade.ground": return Folder + (NeedsWide(scene) ? "flower" : "glade");
                case "habitat.spring.ground": return Folder + "spring";
                case "habitat.swamp.ground": return Folder + "swamp"; // 섬과 놓인 다리까지 그려져 있다(art-authoring/outing-prep/helpcard.py)
                case "habitat.cave.ground": return Folder + "cave";
                case "village.ground": return Folder + "village";
                default: return null;
            }
        }

        /// <summary>빈터 배경은 둘이다. 오른쪽에 라비가 서는 장면은 트인 땅이 더 넓은 꽃밭 쪽(숲 속에 선 듯 보이지 않게).</summary>
        private static bool NeedsWide(TutorialArtScene scene)
        {
            foreach (var l in scene.Layers) if (!l.Overlay && !IsScenery(l.Key) && l.X > 0.74f) return true;
            return false;
        }

        /// <summary>배경 그림에 이미 그려져 있어 따로 놓지 않는 겹(서식지의 나무·풀·꽃·바위). 마을 나무·꽃은 그대로 놓는다.</summary>
        public static bool IsScenery(string key)
        {
            if (!key.StartsWith("habitat.", StringComparison.Ordinal)) return key == "village.grass"; // 마을 풀포기는 배경의 풀과 겹친다
            return key.EndsWith(".tree", StringComparison.Ordinal) || key.EndsWith(".grass", StringComparison.Ordinal)
                || key.EndsWith(".flowers", StringComparison.Ordinal) || key.EndsWith(".rock", StringComparison.Ordinal);
        }

        /// <summary>
        /// 발밑 높이. 그림이 장면 위로 잘리면 그만큼 내려 놓는다: 새 화풍 건물은 옛 그림보다 커서 목장·오두막 지붕이 잘렸다.
        /// </summary>
        public static float FootY(float y, float height)
        {
            float most = TutorialArt.DesignHeight - 1 - height;
            if (y <= most) return y;
            return most < 0f ? 0f : most;
        }

        /// <summary>발밑 그림자 너비(설계 픽셀). 이름은 TutorialArt의 s·m·l.</summary>
        public static float ShadowWidth(string size) { return size == "l" ? 22f : size == "m" ? 17f : 12f; }

        /// <summary>
        /// 표시의 움직임. t = 흐른 시간(초), seed = 겹 번호(같은 표시 둘이 똑같이 움직이지 않게).
        /// dy는 위로 간 거리(설계 픽셀). 눈이 피로하지 않게 느리고 작게 움직인다.
        /// </summary>
        public static void Move(HelpMotion motion, double t, int seed, out float dx, out float dy, out float scale, out float alpha)
        {
            dx = 0f; dy = 0f; scale = 1f; alpha = 1f;
            const double Period = 2.4;
            double at = t / Period + seed * 0.37;
            float p = (float)(at - Math.Floor(at)); // 0~1
            float wave = (float)Math.Sin(p * Math.PI * 2.0);
            switch (motion)
            {
                case HelpMotion.Rise:
                    dy = p * 6f - 2f;
                    dx = wave * 1.2f;
                    alpha = Edge(p);
                    break;
                case HelpMotion.Beat: scale = 1f + 0.07f * wave; break;
                case HelpMotion.Puff: scale = 0.75f + 0.35f * p; alpha = Edge(p) * 0.85f; break;
                case HelpMotion.Twinkle: scale = 0.85f + 0.15f * wave; alpha = 0.8f + 0.2f * wave; break;
            }
        }

        // 나타날 때와 사라질 때만 옅게
        private static float Edge(float p)
        {
            float a = p < 0.2f ? p / 0.2f : p > 0.75f ? (1f - p) / 0.25f : 1f;
            return a < 0f ? 0f : a;
        }
    }

    /// <summary>도움말 표시의 움직임. 저장하지 않는다.</summary>
    public enum HelpMotion { Still = 0, Rise = 1, Beat = 2, Puff = 3, Twinkle = 4 }
}
