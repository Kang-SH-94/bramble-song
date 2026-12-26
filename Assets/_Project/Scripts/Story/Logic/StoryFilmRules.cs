// 역할: 새로 시작할 때 보이는 도입 장면(전체 화면 수채 그림 4장)의 시간표·그림 움직임·자막·음표 흐름을 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). StoryFilmScreen이 매 프레임 여기 함수로 그림 자리·글 밝기·음표 위치를 받는다.
// 왜: 글만 있는 도입은 읽지 않고 넘기는 사람이 많다(사용자 12-17). 큰 그림이 천천히 움직이고 자막은 장면마다 두 줄만 둔다.
//     따른 예: 할로우 나이트·오리(그림 몇 장을 천천히 확대·이동, 글은 한 줄씩), 스피릿페어러(자막 한 줄 + 음악).
//     시간 계산을 여기 두면 Unity 없이 자동 검사가 "그림 밖을 보여 주지 않는다", "자막이 제때 뜬다"를 지킨다.
using System;

namespace BrambleSong.Logic
{
    /// <summary>장면마다 다른 음표 흐름: 밤하늘 띠 → 내려앉음 → 흩어짐 → 피어오름.</summary>
    public enum StoryFilmFlow { Ribbon = 0, Fall = 1, Scatter = 2, Rise = 3 }

    /// <summary>떠다니는 음표 하나. 위치·속도는 화면 비율(0~1, 왼쪽 위 0,0).</summary>
    public struct StoryFilmMote
    {
        public float X, Y, VX, VY, Age, Life, Size, Phase;
        public bool Double; // true = 쌍 음표(♫), false = 홑 음표(♪)
    }

    public static class StoryFilmRules
    {
        /// <summary>기능 스위치(작업 규칙 9번): 끄면 예전 글 창(StoryScreen)으로 도입을 보인다.</summary>
        public static readonly bool Enabled = true;

        public const int SceneCount = 4;
        /// <summary>한 장면 길이(초). 자막 두 줄을 천천히 읽고도 남게. 시안에서 승인된 값.</summary>
        public const float SceneSeconds = 8.5f;
        /// <summary>앞 장면에서 다음 장면으로 겹쳐 바뀌는 시간(초).</summary>
        public const float CrossFadeSeconds = 1.4f;
        /// <summary>자막 첫 줄·둘째 줄이 나타나기 시작하는 때(초)와 나타나는 데 걸리는 시간.</summary>
        public const float Line1At = 0.7f, Line2At = 2.6f, LineFadeSeconds = 1.0f;
        /// <summary>그림을 화면보다 이만큼 크게 잡는다: 확대·이동해도 그림 가장자리가 보이지 않게(시안 112%).</summary>
        public const float Overscan = 1.12f;

        /// <summary>Resources 안 그림(JPG 바이트, .bytes) 경로. 장면 순서.</summary>
        public static readonly string[] ImagePaths = { "StoryFilm/scene1", "StoryFilm/scene2", "StoryFilm/scene3", "StoryFilm/scene4" };

        /// <summary>시험판 전용 도입 영상 폴더(저장소 맨 위 기준). Assets 밖이라 출시 빌드에 들어가지 않는다(StoryFilmVideo).</summary>
        public const string DevVideoFolder = "DevMedia/StoryFilm";
        /// <summary>영상 준비를 기다리는 가장 긴 시간(초). 넘으면 첫 장면은 그림으로 시작한다.</summary>
        public const float VideoWaitSeconds = 1.5f;

        /// <summary>장면 영상 파일 이름. 없는 장면은 그림으로 보인다(네 번째 장면은 일부러 그림).</summary>
        public static string DevVideoName(int scene) { return "scene" + (scene + 1) + ".mp4"; }

        /// <summary>장면마다 자막 두 줄(번역표 키).</summary>
        public static readonly string[] CaptionKeys =
        {
            "story.film.0.a", "story.film.0.b",
            "story.film.1.a", "story.film.1.b",
            "story.film.2.a", "story.film.2.b",
            "story.film.3.a", "story.film.3.b",
        };

        public static readonly StoryFilmFlow[] Flows = { StoryFilmFlow.Ribbon, StoryFilmFlow.Fall, StoryFilmFlow.Scatter, StoryFilmFlow.Rise };

        // 장면마다 그림 움직임: 시작(확대, 가로 %, 세로 %) → 끝(확대, 가로 %, 세로 %). %는 그림 크기에 대한 비율.
        // 1 밤하늘: 천천히 다가가며 왼쪽으로 / 2 숲: 가까이서 물러남 / 3 흩어짐: 오른쪽으로 밀리며 다가감 / 4 도착: 마을 길로 들어가듯 다가감.
        private static readonly float[] Moves =
        {
            1.00f, 0f, 0f,   1.08f, -3f, 1f,
            1.10f, 2f, -2f,  1.00f, 0f, 0f,
            1.00f, 0f, 0f,   1.07f, 3f, -1f,
            1.00f, 0f, 2f,   1.12f, 0f, -2f,
        };

        /// <summary>천천히 시작해 천천히 멈춘다(시안과 같은 2차 곡선). u는 0~1.</summary>
        public static float Ease(float u)
        {
            if (u <= 0f) return 0f;
            if (u >= 1f) return 1f;
            return u < 0.5f ? 2f * u * u : 1f - (-2f * u + 2f) * (-2f * u + 2f) / 2f;
        }

        /// <summary>
        /// 장면 scene의 t초 때 화면에 보일 그림 영역(그림 비율 0~1, 왼쪽 위 기준 x, y, w, h).
        /// 화면 비율이 그림과 달라도(16:10, 21:9) 화면을 꽉 채우고 남는 쪽을 자른다. 영역은 늘 그림 안에 있다.
        /// </summary>
        public static void Crop(int scene, float t, float screenAspect, float imageAspect,
            out float x, out float y, out float w, out float h)
        {
            int i = Math.Max(0, Math.Min(SceneCount - 1, scene)) * 6;
            float e = Ease(t / SceneSeconds);
            float zoom = Moves[i] + (Moves[i + 3] - Moves[i]) * e;
            float panX = (Moves[i + 1] + (Moves[i + 4] - Moves[i + 1]) * e) / 100f;
            float panY = (Moves[i + 2] + (Moves[i + 5] - Moves[i + 2]) * e) / 100f;
            // 화면을 꽉 채우는(cover) 기본 크기: 화면이 더 넓으면 그림 위아래를, 더 좁으면 좌우를 자른다.
            if (screenAspect >= imageAspect) { w = 1f; h = imageAspect / screenAspect; }
            else { h = 1f; w = screenAspect / imageAspect; }
            float shrink = 1f / (Overscan * Math.Max(1f, zoom));
            w *= shrink;
            h *= shrink;
            // 그림이 오른쪽으로 움직이면(+) 보이는 영역은 왼쪽으로 간다. 그림 밖으로는 못 나가게 막는다.
            x = Clamp((1f - w) / 2f - panX, 0f, 1f - w);
            y = Clamp((1f - h) / 2f - panY, 0f, 1f - h);
        }

        /// <summary>영상용 영역: 확대·이동 없이 화면을 꽉 채우고 남는 쪽만 고르게 자른다(영상은 스스로 움직인다).</summary>
        public static void Cover(float screenAspect, float imageAspect, out float x, out float y, out float w, out float h)
        {
            if (screenAspect >= imageAspect) { w = 1f; h = imageAspect / screenAspect; }
            else { h = 1f; w = screenAspect / imageAspect; }
            x = (1f - w) / 2f;
            y = (1f - h) / 2f;
        }

        /// <summary>장면이 시작된 뒤 t초 때 그 장면 그림의 진하기(0~1). 앞 장면 위에 겹쳐 그린다.</summary>
        public static float SceneAlpha(float t)
        {
            return Clamp(t / CrossFadeSeconds, 0f, 1f);
        }

        /// <summary>자막 줄(0, 1)의 진하기(0~1).</summary>
        public static float CaptionAlpha(int line, float t)
        {
            float at = line == 0 ? Line1At : Line2At;
            return Clamp((t - at) / LineFadeSeconds, 0f, 1f);
        }

        /// <summary>다음 장면으로 넘어갈 때인지.</summary>
        public static bool SceneDone(float t)
        {
            return t >= SceneSeconds;
        }

        /// <summary>음표가 하나 생기는 사이(초). 띠와 흩어짐은 더 자주(흐름이 이어져 보이게).</summary>
        public static float SpawnInterval(StoryFilmFlow flow)
        {
            switch (flow)
            {
                case StoryFilmFlow.Ribbon: return 0.12f;
                case StoryFilmFlow.Scatter: return 0.10f;
                default: return 0.22f;
            }
        }

        /// <summary>한꺼번에 떠 있을 수 있는 음표 수(그리는 쪽이 이 크기 배열을 한 번만 만든다).</summary>
        public const int MaxMotes = 96;

        /// <summary>작은 난수(xorshift). 매 프레임 할당 없이 쓰려고 상태를 ref로 받는다. 0~1을 돌려준다.</summary>
        public static float Next(ref uint state)
        {
            if (state == 0) state = 0x9E3779B9u;
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state & 0xFFFFFF) / (float)0x1000000;
        }

        /// <summary>흐름에 맞는 자리에 새 음표를 만든다. 속도는 화면 비율/초.</summary>
        public static StoryFilmMote Spawn(StoryFilmFlow flow, ref uint rng)
        {
            var m = new StoryFilmMote
            {
                Size = 6f + Next(ref rng) * 8f,
                Phase = Next(ref rng) * 6.28f,
                Life = 5f + Next(ref rng) * 3f,
                Double = Next(ref rng) < 0.5f,
            };
            switch (flow)
            {
                case StoryFilmFlow.Ribbon: // 왼쪽에서 하늘 위 띠를 따라 오른쪽으로
                    m.X = -0.02f; m.Y = 0.25f + Next(ref rng) * 0.12f; m.VX = 0.06f; m.VY = 0f;
                    break;
                case StoryFilmFlow.Fall: // 하늘에서 숲으로 내려앉음
                    m.X = Next(ref rng); m.Y = -0.03f; m.VX = (Next(ref rng) - 0.5f) * 0.01f; m.VY = 0.045f;
                    break;
                case StoryFilmFlow.Scatter: // 가운데에서 바람에 날려 오른쪽으로 흩어짐
                    m.X = 0.3f + Next(ref rng) * 0.4f; m.Y = 0.2f + Next(ref rng) * 0.3f;
                    m.VX = 0.03f + Next(ref rng) * 0.06f; m.VY = -0.01f + Next(ref rng) * 0.03f;
                    break;
                default: // 땅에서 피어오름
                    m.X = Next(ref rng); m.Y = 1.02f; m.VX = (Next(ref rng) - 0.5f) * 0.01f; m.VY = -0.03f;
                    break;
            }
            return m;
        }

        /// <summary>음표 하나를 dt초 움직인다. 띠는 물결, 내려앉음·피어오름은 좌우로 흔들림.</summary>
        public static void Step(StoryFilmFlow flow, ref StoryFilmMote m, float dt)
        {
            m.Age += dt;
            m.X += m.VX * dt;
            m.Y += m.VY * dt;
            float frames = dt * FrameDamp.BaseFps; // 60프레임에서 본 흔들림 크기를 어느 프레임에서나 지킨다
            if (flow == StoryFilmFlow.Ribbon) m.Y += (float)Math.Sin(m.Age * 1.6f + m.Phase) * 0.0011f * frames;
            else if (flow == StoryFilmFlow.Fall || flow == StoryFilmFlow.Rise) m.X += (float)Math.Sin(m.Age * 2f + m.Phase) * 0.0005f * frames;
        }

        /// <summary>음표 진하기: 천천히 나타났다 수명 끝에 사라진다. 흩어지는 음표는 더 흐리다(노래를 잃는 장면).</summary>
        public static float MoteAlpha(StoryFilmFlow flow, StoryFilmMote m)
        {
            float a = Math.Min(1f, m.Age / 0.8f) * Math.Max(0f, 1f - m.Age / m.Life);
            return a * (flow == StoryFilmFlow.Scatter ? 0.6f : 0.85f);
        }

        /// <summary>아직 보이는지(수명 안, 화면 둘레 조금 밖까지).</summary>
        public static bool Alive(StoryFilmMote m)
        {
            return m.Age < m.Life && m.X < 1.05f && m.X > -0.05f && m.Y > -0.05f && m.Y < 1.05f;
        }

        private static float Clamp(float v, float lo, float hi)
        {
            return v < lo ? lo : v > hi ? hi : v;
        }
    }
}
