// 역할: 테이밍 화면 큰 라비 그림 위에 반응 표시를 그린다(OnGUI): 라비가 부를 때 부름 방울, 내가 맞힐 때마다 음표, 마디를 다 맞히면 하트 셋, 틀리면 땀방울.
// 붙이는 곳: 없음 (정적 도구). CalmHud.DrawPortrait가 RabiPortrait.Draw 바로 뒤에 부른다. 머리 자리는 RabiPortrait.LastHeadTop을 쓴다.
// 왜: 테이밍 중 눈은 노트 길에 있어 그림의 작은 움직임은 안 보였다. 움직임을 키우면 수채 부위가 몸에서 떨어져 보이니
//     몸은 자연스럽게 두고, 진한 테를 두른 표시로 곁눈에도 보이게 알린다(12-17 소감·시안 승인, PortraitMarkRules).
// 모양은 코드로 한 번 만든다(그림 파일 없음, 진한 테 + 밝은 몸 = 밤 빛에도 보인다, 작업 규칙 2번).
// 성능: 그림은 처음 한 번만 만들고, 그릴 때는 계산과 DrawTexture뿐이다. 맞힌 시각은 고정 크기 배열에 넣는다(작업 규칙 1번).
using BrambleSong.Logic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BrambleSong
{
    public static class PortraitMarks
    {
        /// <summary>표시 크기(설계 픽셀, 배율 1).</summary>
        private const float CallSize = 30f, NoteSize = 18f, HeartSize = 18f, SweatSize = 16f;
        /// <summary>하트 셋 사이(설계 픽셀).</summary>
        private const float HeartGap = 22f;
        /// <summary>맞힘 음표 색(UiSkin.Good과 같은 초록), 하트 분홍, 땀방울 하늘색. 눈이 편하게 채도를 낮췄다(작업 규칙 10번).</summary>
        private static readonly Color HeartColor = new Color32(236, 120, 132, 255);
        private static readonly Color SweatColor = new Color32(150, 200, 236, 255);
        /// <summary>테 색: 어두운 밤 갈색(UiSkin.Outline과 같은 계열).</summary>
        private static readonly Color32 OutlineColor = new Color32(40, 30, 24, 255);

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Texture2D discTex, noteTex, heartTex, dropTex;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly double[] hits = new double[PortraitMarkRules.NoteSlots];
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int nextHit;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static float seenJudgeAt = -999f;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static double lastHit = double.MinValue / 4;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            discTex = noteTex = heartTex = dropTex = null; // DontSave 그림은 Unity null 검사로 다시 만든다
            Clear();
            seenJudgeAt = -999f;
        }

        /// <summary>새 판(준비 화면·새 세션)에서 지난 판의 음표를 지운다(작업 규칙: 모드를 켤 때 기록을 비운다).</summary>
        public static void Clear()
        {
            PortraitMarkRules.Clear(hits, ref nextHit);
            lastHit = double.MinValue / 4;
        }

        /// <summary>
        /// 판정이 새로 났는지 보고, 맞힘이면 음표 자리에 시각을 넣는다. elapsed는 화면 시계(ICalmView.Elapsed).
        /// 시계가 뒤로 갔으면(새 판) 지난 음표를 지운다(FxTiming과 같은 이유: 지난 시각이 미래가 되면 표시가 안 사라진다).
        /// </summary>
        public static void Observe(Judgement j, float judgeAt, float elapsed)
        {
            if (elapsed < lastHit) Clear();
            if (judgeAt == seenJudgeAt) return;
            seenJudgeAt = judgeAt;
            if (!PortraitMarkRules.IsHit(j) || judgeAt > elapsed) return;
            PortraitMarkRules.Push(hits, ref nextHit, judgeAt);
            lastHit = judgeAt;
        }

        /// <summary>가장 최근 맞힘 뒤 지난 초(몸 눌림에 쓴다). 맞힘이 없으면 큰 수.</summary>
        public static double HitAge(double elapsed)
        {
            return elapsed - lastHit;
        }

        /// <summary>
        /// 표시를 그린다. box: 그림 칸(표시는 이 칸 밖으로 나가지 않는다). elapsed: 화면 시계.
        /// cueKind·cueAge: 라비가 마지막으로 한 몸짓(없으면 -1), happyAge: 마디를 다 맞힌(좋아하는 가락 포함) 뒤 지난 초,
        /// mistake·judgeAge: 마지막 판정이 틀림인지와 그 뒤 지난 초.
        /// </summary>
        public static void Draw(Rect box, float s, double elapsed, int cueKind, double cueAge, double happyAge, bool mistake, double judgeAge)
        {
            if (!PortraitMarkRules.Enabled || Event.current.type != EventType.Repaint) return;
            EnsureTextures();
            var head = RabiPortrait.LastHeadTop;
            float headW = RabiPortrait.LastHeadWidth;
            float back = RabiPortrait.LastFacesRight ? -1f : 1f; // 머리 뒤쪽(보는 쪽 반대)
            var old = GUI.color;

            // 1) 맞힘 음표: 머리에서 떠올라 사라진다. 슬롯마다 옆으로 엇갈려 겹쳐 쌓이지 않는다.
            for (int i = 0; i < hits.Length; i++)
            {
                double age = elapsed - hits[i];
                if (!PortraitMarkRules.Alive(PortraitMarkKind.Note, age)) continue;
                float a = PortraitMarkRules.Alpha(age, PortraitMarkRules.NoteLife, PortraitMarkRules.NoteFadeAt);
                float x = head.x + PortraitMarkRules.NoteSway(i, age) * s * back * -1f;
                float y = head.y - PortraitMarkRules.Rise(age, PortraitMarkRules.NoteLife) * PortraitMarkRules.NoteRise * s;
                Stamp(box, noteTex, x, y, NoteSize * s, UiSkin.Good, a);
            }

            // 2) 하트 셋: 마디를 다 맞혔을 때 차례로 떠오른다.
            if (PortraitMarkRules.Alive(PortraitMarkKind.Heart, happyAge))
            {
                for (int k = 0; k < 3; k++)
                {
                    double age = happyAge - k * PortraitMarkRules.HeartStagger;
                    float a = PortraitMarkRules.Alpha(age, PortraitMarkRules.HeartLife, PortraitMarkRules.HeartFadeAt);
                    if (a <= 0f) continue;
                    float x = head.x + (k - 1) * HeartGap * s;
                    float y = head.y - PortraitMarkRules.Rise(age, PortraitMarkRules.HeartLife) * PortraitMarkRules.HeartRise * s;
                    Stamp(box, heartTex, x, y, HeartSize * s, HeartColor, a);
                }
            }

            // 3) 땀방울: 틀리면 머리 뒤쪽 옆에서 흘러내린다.
            if (mistake && PortraitMarkRules.Alive(PortraitMarkKind.Sweat, judgeAge))
            {
                float a = PortraitMarkRules.Alpha(judgeAge, PortraitMarkRules.SweatLife, PortraitMarkRules.SweatFadeAt);
                float grow = Mathf.Clamp01((float)(judgeAge / 0.1)); // 처음 0.1초에 톡 맺힌다
                float x = head.x + back * headW * 0.45f;
                float y = head.y + 12f * s + (float)(judgeAge / PortraitMarkRules.SweatLife) * PortraitMarkRules.SweatFall * s;
                Stamp(box, dropTex, x, y, SweatSize * s * grow, SweatColor, a);
            }

            // 4) 부름 방울: 라비가 몸짓으로 부르면 머리 뒤 위에 그 몸짓 길 색 음표가 든 방울. 맨 앞에 그린다(가장 먼저 읽어야 하므로).
            if (cueKind >= 0 && PortraitMarkRules.Alive(PortraitMarkKind.Call, cueAge))
            {
                float a = PortraitMarkRules.Alpha(cueAge, PortraitMarkRules.CallLife, PortraitMarkRules.CallFadeAt);
                float size = CallSize * s * PortraitMarkRules.CallScale(cueAge);
                float x = head.x + back * headW * 0.3f;
                float y = head.y - 16f * s;
                var c = CalmCabinet.LaneColors[cueKind % CalmCabinet.LaneColors.Length];
                Vector2 at = Stamp(box, discTex, x, y, size, Color.white, a, CallSize * s);
                if (size > CallSize * s * 0.5f) Stamp(box, noteTex, at.x, at.y, size * 0.62f, c, a, 0f);
            }
            GUI.color = old;
        }

        /// <summary>
        /// 가운데 (x, y)에 size 크기로 그림을 색 col, 불투명도 a로 찍는다. 칸 안으로 당긴다(keep: 당길 때 쓸 크기, 커지는 연출도 칸 안에 들어오게).
        /// 실제로 찍은 가운데를 돌려준다(방울 안 음표를 같은 자리에 찍으려고).
        /// </summary>
        private static Vector2 Stamp(Rect box, Texture2D tex, float x, float y, float size, Color col, float a, float keep = -1f)
        {
            if (keep < 0f) keep = size;
            float half = keep * 0.5f + 2f;
            if (keep > 0f)
            {
                x = Mathf.Clamp(x, box.xMin + half, box.xMax - half);
                y = Mathf.Clamp(y, box.yMin + half, box.yMax - half);
            }
            if (size > 0f && a > 0f && tex != null)
            {
                GUI.color = new Color(col.r, col.g, col.b, col.a * a);
                GUI.DrawTexture(new Rect(Mathf.Round(x - size / 2), Mathf.Round(y - size / 2), size, size), tex);
            }
            return new Vector2(x, y);
        }

        // ---------- 모양 만들기 (처음 한 번) ----------

        private const int N = 64;
        /// <summary>테 두께(텍스처 픽셀). 64 그림을 18~30으로 줄이면 약 1.5~2픽셀 테가 된다.</summary>
        private const int OutlineRadius = 5;

        private delegate bool Shape(float x, float y);

        private static void EnsureTextures()
        {
            if (discTex == null) discTex = Make(InDisc);
            if (noteTex == null) noteTex = Make(InNote);
            if (heartTex == null) heartTex = Make(InHeart);
            if (dropTex == null) dropTex = Make(InDrop);
        }

        // 좌표: -1~1, 위로 +. 테가 들어갈 자리(약 0.18)를 가장자리에 남긴다.
        private static bool InDisc(float x, float y) { return x * x + y * y <= 0.78f * 0.78f; }

        private static bool InNote(float x, float y)
        {
            // 음표 머리(기운 타원) + 기둥 + 깃발
            float hx = x + 0.2f, hy = y + 0.45f;
            float rx = hx * 0.94f + hy * 0.34f, ry = -hx * 0.34f + hy * 0.94f;
            if (rx * rx / (0.3f * 0.3f) + ry * ry / (0.21f * 0.21f) <= 1f) return true;
            if (x >= 0.0f && x <= 0.13f && y >= -0.45f && y <= 0.7f) return true;
            if (x >= 0.06f && x <= 0.56f)
            {
                float top = 0.7f - (x - 0.06f) * 0.62f;
                if (y <= top && y >= top - 0.24f) return true;
            }
            return false;
        }

        private static bool InHeart(float x, float y)
        {
            float X = x / 0.58f, Y = (y - 0.05f) / 0.58f;
            float a = X * X + Y * Y - 1f;
            return a * a * a - X * X * Y * Y * Y <= 0f;
        }

        private static bool InDrop(float x, float y)
        {
            float cy = -0.25f, r = 0.45f;
            if (x * x + (y - cy) * (y - cy) <= r * r) return true;
            if (y >= cy && y <= 0.74f) return Mathf.Abs(x) <= r * (0.74f - y) / (0.74f - cy);
            return false;
        }

        /// <summary>모양 안쪽은 흰 몸(GUI.color로 물든다), 바깥 테는 어두운 색. 3×3 나눠 재서 가장자리를 부드럽게.</summary>
        private static Texture2D Make(Shape inside)
        {
            var fill = new float[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int c = 0;
                    for (int sy = 0; sy < 3; sy++)
                        for (int sx = 0; sx < 3; sx++)
                        {
                            float fx = (x + (sx + 0.5f) / 3f) / N * 2f - 1f;
                            float fy = (y + (sy + 0.5f) / 3f) / N * 2f - 1f; // 텍스처 줄 0은 아래: 위로 + 그대로
                            if (inside(fx, fy)) c++;
                        }
                    fill[y * N + x] = c / 9f;
                }
            var px = new Color32[N * N];
            int r2 = OutlineRadius * OutlineRadius;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float o = 0f;
                    for (int dy = -OutlineRadius; dy <= OutlineRadius; dy++)
                    {
                        int yy = y + dy;
                        if (yy < 0 || yy >= N) continue;
                        for (int dx = -OutlineRadius; dx <= OutlineRadius; dx++)
                        {
                            int xx = x + dx;
                            if (xx < 0 || xx >= N || dx * dx + dy * dy > r2) continue;
                            float v = fill[yy * N + xx];
                            if (v > o) o = v;
                        }
                    }
                    float f = fill[y * N + x];
                    float al = Mathf.Max(f, o);
                    float t = al > 0f ? f / al : 0f;
                    var c = Color32.Lerp(OutlineColor, new Color32(255, 255, 255, 255), t);
                    c.a = (byte)(255 * al);
                    px[y * N + x] = c;
                }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }
    }
}
