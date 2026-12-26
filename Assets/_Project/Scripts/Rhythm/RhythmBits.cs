// 역할: 리듬 화면에서 날리는 조각(꽃·잎·별·빛 알갱이). 정한 수만 돌려 쓰는 풀이라 매 프레임 새로 만들지 않는다(작업 규칙 1번).
// 붙이는 곳: 없음 (보통 C# 클래스). BandSceneHud가 하나 들고 맞힐 때 Spray, 그릴 때 Draw를 부른다.
// 자리와 속도는 설계 픽셀(화면 높이 1080)이라 해상도가 달라도 똑같이 날린다.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class RhythmBits
    {
        /// <summary>한 번에 떠 있는 수의 상한. OnGUI는 조각마다 그리기 호출이 하나라 이보다 늘리면 느려진다.</summary>
        private const int Max = 130;
        /// <summary>그림 번호 -1 = 둥근 빛 알갱이.</summary>
        public const int Dot = -1;

        private struct Bit
        {
            public float X, Y, Vx, Vy, Gravity, Turn, Spin, Size, Age, Life, Drag, Sway;
            public int Picture;
            public bool OffRoad; // 분위기 조각: 노트 길 위에서는 그리지 않는다
            public Color Tint;
        }

        private readonly Bit[] bits = new Bit[Max];
        private int count;
        private RhythmBurstLook look = RhythmBurstLook.Of(RhythmBurst.Flower); // 조각이 떨어지고 도는 버릇(이펙트마다 다르다)
        private uint seed = 2463534242;

        public void Clear() { count = 0; }

        /// <summary>고른 이펙트의 버릇으로 바꾼다. 다음에 뿜는 조각부터 따른다.</summary>
        public void SetLook(RhythmBurstLook next) { look = next; }

        // UnityEngine.Random을 쓰지 않는 까닭: 같은 씨앗으로 맵·라비를 뽑는 다른 코드의 난수 차례를 흔들지 않으려고.
        private float Rand(float a, float b)
        {
            seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5;
            return a + (b - a) * (seed & 0xFFFFFF) / 16777216f;
        }

        /// <summary>
        /// (x, y)에서 위쪽 부채꼴로 n개를 뿜는다. pictureA·pictureB를 번갈아 쓴다. lean은 기울기(라디안, 0 = 똑바로 위), spread는 벌어지는 정도.
        /// offRoad면 노트 길 위에 온 동안 보이지 않는다(노트를 치는 손맛과 상관없는 축하 조각에 쓴다).
        /// </summary>
        public void Spray(float x, float y, int n, int pictureA, int pictureB, Color tint, float speed, float spread, float size, float life, float gravity, float lean = 0f, bool offRoad = false)
        {
            for (int i = 0; i < n && count < Max; i++)
            {
                int picture = (i & 1) == 0 ? pictureA : pictureB;
                bool dot = picture == Dot; // 빛 점은 어느 이펙트든 같다
                float angle = -Mathf.PI / 2 + lean + Rand(-1, 1) * spread, v = Rand(0.45f, 1f) * speed;
                bits[count++] = new Bit
                {
                    X = x, Y = y, Vx = Mathf.Cos(angle) * v, Vy = Mathf.Sin(angle) * v, Gravity = dot ? gravity : gravity * look.Gravity, Drag = 1.6f, Sway = dot ? 0 : look.Sway,
                    Turn = Rand(-1, 1) * look.Tilt, Spin = Rand(-380, 380) * look.Spin,
                    Size = Rand(0.7f, 1.25f) * size * (dot ? 1 : look.Size), Life = Rand(0.6f, 1f) * life * (dot ? 1 : look.Life),
                    Picture = picture, Tint = tint, OffRoad = offRoad,
                };
            }
        }

        /// <summary>위에서 천천히 내리는 조각 하나(하모니 타임).</summary>
        public void Fall(float x, int picture)
        {
            if (count >= Max) return;
            bits[count++] = new Bit
            {
                X = x, Y = -30, Vx = Rand(-30, 30), Vy = Rand(120, 220), Gravity = 25, Drag = 0.05f, Sway = 60,
                Turn = Rand(-1, 1) * look.Tilt, Spin = Rand(-130, 130) * look.Spin, Size = Rand(20, 38) * look.Size, Life = Rand(3.5f, 5f), Picture = picture, Tint = Color.white, OffRoad = true,
            };
        }

        public float Next01() { return Rand(0, 1); }

        public void Step(float dt)
        {
            for (int i = count - 1; i >= 0; i--)
            {
                var b = bits[i];
                b.Age += dt;
                if (b.Age > b.Life || b.Y > 1130) { bits[i] = bits[--count]; continue; } // 끝난 자리를 마지막 것으로 메운다
                float slow = Mathf.Exp(-b.Drag * dt);
                b.Vx *= slow;
                b.Vy = b.Vy * slow + b.Gravity * dt;
                b.X += (b.Vx + Mathf.Sin(b.Age * 3 + b.Size) * b.Sway) * dt;
                b.Y += b.Vy * dt;
                b.Turn += b.Spin * dt;
                bits[i] = b;
            }
        }

        /// <summary>노트 길이 없는 화면(테이밍창, 이펙트 미리보기)용.</summary>
        public void Draw(Vector2 origin, float u, Texture2D[] pictures) { Draw(origin, u, pictures, 0, 0); }

        /// <summary>u = 설계 1픽셀의 화면 크기. pictures는 아직 못 읽은 칸이 null일 수 있다. roadX = 길 가운데(설계 픽셀).</summary>
        public void Draw(Vector2 origin, float u, Texture2D[] pictures, int keys, float roadX)
        {
            var old = GUI.matrix;
            for (int i = 0; i < count; i++)
            {
                var b = bits[i];
                float k = b.Age / b.Life, alpha = k < 0.1f ? k * 10 : 1 - Mathf.Max(0, k - 0.55f) / 0.45f;
                if (b.OffRoad)
                {
                    alpha *= RhythmRoad.SideBitAlpha(keys, b.X - roadX, b.Y, b.Size * 0.5f);
                    if (alpha <= 0.01f) continue; // 안 보이는 조각은 그리기 호출도 아낀다
                }
                float x = origin.x + b.X * u, y = origin.y + b.Y * u;
                if (b.Picture == Dot) { RhythmPaint.Glow(x, y, b.Size * u, b.Tint, alpha); continue; }
                var tex = pictures[b.Picture];
                if (tex == null) continue;
                float w = b.Size * u, h = w * tex.height / tex.width;
                GUIUtility.RotateAroundPivot(b.Turn, new Vector2(x, y));
                RhythmPaint.Tex(new Rect(x - w / 2, y - h / 2, w, h), tex, new Color(1, 1, 1, alpha));
                GUI.matrix = old;
            }
        }
    }
}
