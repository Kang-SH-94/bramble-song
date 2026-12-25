// 역할: 숲속 빈터 메인 화면의 규칙(인물이 서는 자리, 여는 연출 시간표, 숨쉬기·날림 움직임, 메뉴 칸, 그림 자리 표 읽기). 엔진 없는 코드.
// 붙이는 곳: 없음. UI/TitleGlade.cs(그리기)와 UI/TitleScreen.cs(메뉴)가 쓴다. EditMode 테스트 TitleGladeTests.
// 좌표: 그림은 높이 1080인 화면 기준(x는 화면 가운데에서, y는 위에서), 메뉴 칸은 논리 픽셀(MenuLayout과 같음).
using System.Collections.Generic;
using System.Globalization;

namespace BrambleSong.Logic
{
    /// <summary>빈터에 서는 인물 하나. X는 화면 가운데에서 잰 발 자리, FootY는 발이 닿는 높이.</summary>
    public struct GladeActor
    {
        public string Name;
        public float X, FootY, Height, Delay;
        public bool Flip, Sings;
        public GladeActor(string name, float x, float footY, float height, float delay, bool flip, bool sings)
        {
            Name = name; X = x; FootY = footY; Height = height; Delay = delay; Flip = flip; Sings = sings;
        }
    }

    /// <summary>날아다니는 것 하나의 지금 자리(1080 기준).</summary>
    public struct GladeBit
    {
        public float X, Y, Size, Alpha, Turn;
    }

    /// <summary>아틀라스 칸과 놓을 자리(로고 글자·부제). 인물 묶음은 자리 없이 칸만 있다.</summary>
    public struct GladePiece
    {
        public string Name;
        public AtlasRect Rect;
        public float X, Y;
    }

    public static class TitleGladeRules
    {
        public const float SceneH = 1080f;

        // 그리는 차례 = 뒤에서 앞으로. 발이 아래에 있을수록 앞이다.
        public static readonly GladeActor[] Cast =
        {
            new GladeActor("owl_happy", 345, 800, 190, 0.7f, true, true),
            new GladeActor("deer_sing", -330, 836, 300, 0.4f, false, true),
            new GladeActor("girl", -40, 850, 440, 0f, false, false),
            new GladeActor("fox_sing", 158, 890, 262, 0.2f, true, true),
            new GladeActor("sheep_happy", -190, 900, 218, 0.3f, false, true),
            new GladeActor("squirrel_happy", -420, 930, 190, 0.6f, false, true),
            new GladeActor("mouse_happy", -20, 945, 150, 0.5f, false, true),
            new GladeActor("rabbit_sing", 400, 945, 200, 0.8f, true, true),
        };

        /// <summary>인물 묶음의 오른쪽 끝(가운데에서). 메뉴 판과 겹치지 않게 미는 데 쓴다.</summary>
        public const float CastRight = 490f;
        /// <summary>메뉴 판이 차지하는 오른쪽 폭(판 370 + 화면 끝 틈 70).</summary>
        public const float MenuSpace = 440f;

        // ---------- 여는 연출 ----------
        public const float CastStart = 0.4f, CastPop = 0.7f, LetterStart = 1f, LetterStep = 0.12f, LetterDrop = 0.8f, SubStart = 1.8f, SubFade = 0.8f, MenuStart = 2.2f, MenuRise = 0.6f;
        /// <summary>연출 전체 길이(초). 이 뒤로는 끝 장면 그대로.</summary>
        public const float Total = MenuStart + MenuRise;

        public static bool Done(float t) { return t >= Total; }
        public static float Actor(int index, float t) { return Ease((t - CastStart - Cast[index].Delay) / CastPop); }
        public static float Letter(int index, float t) { return Ease((t - LetterStart - index * LetterStep) / LetterDrop); }
        public static float Subtitle(float t) { return Clamp01((t - SubStart) / SubFade); }
        public static float Menu(float t) { return Ease((t - MenuStart) / MenuRise); }

        /// <summary>빠르게 나왔다가 부드럽게 멈춘다(튕기지 않는다).</summary>
        private static float Ease(float v)
        {
            v = 1f - Clamp01(v);
            return 1f - v * v * v;
        }

        private static float Clamp01(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }

        // ---------- 인물 ----------

        /// <summary>좁은 화면(16:10)에서 인물들을 왼쪽으로 옮기는 양. 넓은 화면은 0. sceneW는 1080 기준 너비.</summary>
        public static float CastShift(float sceneW)
        {
            float room = sceneW - MenuSpace - (sceneW / 2f + CastRight);
            return room < 0f ? room : 0f;
        }

        /// <summary>숨쉬기·노래하는 몸의 늘어남. 목동은 아주 조금, 라비는 노래에 맞춰 조금 더. 발은 땅에서 떨어지지 않는다.</summary>
        public static void Breath(int index, float t, out float sx, out float sy)
        {
            var a = Cast[index];
            float s = (float)System.Math.Sin(t * 6.2832f / (a.Sings ? 1.7f : 3.2f) + index * 1.3f);
            sx = 1f - s * (a.Sings ? 0.009f : 0.003f);
            sy = 1f + s * (a.Sings ? 0.016f : 0.006f);
        }

        // ---------- 빛 알갱이와 꽃잎 ----------
        public const int Motes = 20, Petals = 10;

        /// <summary>빛 알갱이는 천천히 떠오르고, 꽃잎은 흔들리며 내려온다. 같은 번호·시각이면 늘 같은 자리(기억할 값이 없다).</summary>
        public static GladeBit Bit(int index, float t, float sceneW)
        {
            bool petal = index >= Motes;
            float size = 0.45f + 0.55f * Hash(index, 1), speed = 8f + 18f * Hash(index, 2), phase = 6.28f * Hash(index, 3);
            float span = SceneH + 80f;
            var b = new GladeBit();
            b.Y = Wrap(Hash(index, 4) * span + (petal ? t * speed * 2f : -t * speed), span) - 40f;
            b.X = Wrap(Hash(index, 5) * sceneW + (float)System.Math.Sin(t * 0.5f + phase) * 36f + (petal ? t * 14f : 0f), sceneW);
            b.Size = (petal ? 30f : 48f) * size;
            b.Alpha = petal ? 0.85f : 0.3f + 0.25f * (float)System.Math.Sin(t * 0.7f + phase);
            b.Turn = (float)System.Math.Cos(t * 0.9f + phase); // 꽃잎이 뒤집히며 떨어지는 폭
            return b;
        }

        private static float Wrap(float v, float span)
        {
            v %= span;
            return v < 0f ? v + span : v;
        }

        private static float Hash(int i, int salt)
        {
            double v = System.Math.Sin(i * 12.9898 + salt * 78.233) * 43758.5453;
            return (float)(v - System.Math.Floor(v));
        }

        // ---------- 메뉴 칸 (논리 픽셀) ----------
        public const int PlateW = 185, PlateMargin = 35, PlatePad = 13, RowW = 159, RowH = 33, TicketH = 42;

        /// <summary>오른쪽 아래 메뉴 판의 줄 자리. 앞 rows개는 글 줄, 그 뒤 tickets개는 입장권 단추(시험용).</summary>
        public static UiRect[] MenuRows(int w, int h, int rows, int tickets, out UiRect plate)
        {
            int ph = PlatePad * 2 + rows * (RowH + 2) + tickets * (TicketH + 6);
            plate = new UiRect(w - PlateMargin - PlateW, h - PlateMargin - ph, PlateW, ph);
            var r = new UiRect[rows + tickets];
            int y = plate.Y + PlatePad;
            for (int i = 0; i < r.Length; i++)
            {
                bool ticket = i >= rows;
                if (ticket) y += 4;
                r[i] = new UiRect(plate.X + PlatePad, y, RowW, ticket ? TicketH : RowH);
                y += r[i].H + 2;
            }
            return r;
        }

        // ---------- 그림 자리 표 ----------

        /// <summary>glade_*_map.txt를 읽는다(그림과 이름이 같으면 Resources.Load가 어느 쪽을 줄지 몰라 _map을 붙인다). scale = 그림 픽셀 ÷ 1080 기준 크기(표에 없으면 1). 깨진 줄은 건너뛴다(게임이 멈추지 않게).</summary>
        public static List<GladePiece> Parse(string text, out float scale)
        {
            scale = 1f;
            var list = new List<GladePiece>();
            if (string.IsNullOrEmpty(text)) return list;
            foreach (var raw in text.Split('\n'))
            {
                var c = raw.TrimEnd('\r').Split('\t');
                if (c.Length < 2 || c[0].Length == 0 || c[0][0] == '#') continue;
                if (c[0] == "scale") { Number(c[1], ref scale); continue; }
                float x = 0, y = 0, w = 0, h = 0, cx = 0, cy = 0;
                if (c.Length < 5 || !Number(c[1], ref x) || !Number(c[2], ref y) || !Number(c[3], ref w) || !Number(c[4], ref h)) continue;
                if (c.Length >= 7) { Number(c[5], ref cx); Number(c[6], ref cy); }
                list.Add(new GladePiece { Name = c[0], Rect = new AtlasRect((int)x, (int)y, (int)w, (int)h), X = cx, Y = cy });
            }
            return list;
        }

        private static bool Number(string s, ref float v)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }
    }
}
