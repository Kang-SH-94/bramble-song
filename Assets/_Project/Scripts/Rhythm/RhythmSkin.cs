// 역할: 리듬 화면(공연창·테이밍창) 테두리 옷의 겉모습 표와 그림 읽기. 난간·위 보석 장식·아래 모서리 장식·키 판 색이 한 벌이다.
// 붙이는 곳: 없음 (정적 도구). BandSceneHud(공연창)와 무대 창 "테두리" 칸이 부른다.
// 색을 여기 한곳에만 둔다: 화면 코드가 테두리마다 색을 따로 적으면 옷을 더할 때마다 여러 곳을 고쳐야 한다.
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public sealed class RhythmSkin
    {
        public string RailPath, CrownPath, CornerPath;
        /// <summary>난간 그림이 길 끝까지 되풀이되는 수.</summary>
        public float Repeat;
        /// <summary>이어 붙일 때 번갈아 뒤집는지(무늬 끝이 서로 맞지 않는 그림은 뒤집어야 이음매가 안 보인다).</summary>
        public bool Flip;
        /// <summary>위 장식에서 보석 가운데의 높이(그림 위에서부터의 비율).</summary>
        public float GemY;
        /// <summary>위 장식에서 받침 아래로 늘어진 뾰족한 끝의 길이(그림 높이의 비율). 그림 아래 끝이 아니라 받침을 길에 맞춰야 길과 장식 사이가 뜨지 않는다.</summary>
        public float CrownTail;
        /// <summary>보석 빛, 가는 금속 선, 길 바닥.</summary>
        public Color Gem, Line, Floor;
        /// <summary>키 판 바탕·글씨·안쪽 선.</summary>
        public Color KeyFill, KeyInk, KeyEdge;

        private static RhythmSkin Make(string file, float repeat, bool flip, float gemY, float crownTail, Color32 gem, Color32 line, Color32 floor, Color32 keyFill, Color32 keyInk, Color32 keyEdge)
        {
            return new RhythmSkin
            {
                RailPath = "RhythmFrame/rail_" + file, CrownPath = "RhythmFrame/crown_" + file, CornerPath = "RhythmFrame/corner_" + file,
                Repeat = repeat, Flip = flip, GemY = gemY, CrownTail = crownTail, Gem = gem, Line = line, Floor = floor, KeyFill = keyFill, KeyInk = keyInk, KeyEdge = keyEdge,
            };
        }

        /// <summary>위 장식을 그릴 칸. 받침이 길 위 끝을 덮게 놓는다. cx = 길 가운데, top = 화면 위 끝, u = 설계 픽셀 하나의 크기, grow = 박자 따라 커지는 배율.</summary>
        public Rect CrownRect(Texture tex, float cx, float top, float u, float grow)
        {
            float w = RhythmRoad.CrownHalf * 2 * grow * u, h = w * tex.height / tex.width;
            return new Rect(cx - w / 2, top + RhythmRoad.CrownBottom * u - h * (1 - CrownTail), w, h);
        }

        private static Color32 C(byte r, byte g, byte b) { return new Color32(r, g, b, 255); }

        /// <summary>RhythmFrame 숫자 순서.</summary>
        [NoAutoStaticsCleanup] // 바뀌지 않는 표라 빠른 Play에서 남아도 된다(그림은 여기 담지 않는다)
        private static readonly RhythmSkin[] all =
        {
            Make("opera", 4.4f, true, 0.47f, 0, C(255, 120, 80), C(232, 190, 112), C(22, 12, 22), C(42, 17, 24), C(255, 227, 168), C(141, 100, 40)),
            Make("moon", 4.2f, true, 0.50f, 0.125f, C(190, 215, 255), C(208, 220, 248), C(14, 18, 50), C(29, 42, 120), C(244, 247, 255), C(143, 155, 192)),
            Make("astro", 5.0f, true, 0.58f, 0, C(255, 190, 90), C(230, 190, 120), C(12, 14, 46), C(23, 28, 82), C(255, 233, 184), C(138, 100, 48)),
            Make("deco", 4.2f, true, 0.60f, 0, C(90, 255, 150), C(236, 200, 110), C(8, 20, 20), C(12, 58, 40), C(255, 233, 172), C(164, 124, 46)),
            Make("pearl", 4.0f, false, 0.52f, 0, C(190, 255, 240), C(168, 226, 214), C(12, 12, 20), C(18, 18, 24), C(201, 246, 234), C(95, 143, 146)),
            Make("crystal", 4.8f, true, 0.50f, 0.083f, C(220, 200, 255), C(176, 236, 240), C(18, 16, 46), C(43, 35, 96), C(234, 252, 255), C(111, 183, 196)),
        };

        public static RhythmSkin Of(RhythmFrame f) { return all[(int)f]; }

        /// <summary>노트 길 색 넷(하늘·풀·금·분홍). 예전 길 색(CalmCabinet.LaneColors 앞 넷)과 같은 순서에, 그림 배경 위에서 묻히지 않게 조금 또렷하게.</summary>
        [NoAutoStaticsCleanup] // 바뀌지 않는 표라 빠른 Play에서 남아도 된다
        public static readonly Color[] LaneColors = { C(104, 196, 255), C(128, 230, 132), C(255, 206, 84), C(255, 132, 164) };
        public static readonly Color Gold = C(255, 222, 140);

        /// <summary>
        /// 픽셀을 읽을 수 있는 사본을 만든다(길 그림 굽기용). 부른 쪽이 다 쓴 뒤 지운다. 파일이 없으면 null.
        /// </summary>
        public static Texture2D LoadReadable(string path)
        {
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            bool ok = tex.LoadImage(asset.bytes, false);
            Resources.UnloadAsset(asset);
            if (ok) return tex;
            Object.Destroy(tex);
            return null;
        }
    }
}
