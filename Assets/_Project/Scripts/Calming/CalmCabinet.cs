// 역할: 달래기 화면의 "나무 라디오 장" 겉모습을 그리는 도구 모음(OnGUI). 장 틀(꼭대기·기둥·받침 무대), 밤→숲 유리 길,
//       둥근 소리 방울 노트, 판정 고리, 맞춤 고리, 홀드 리본, 세로 유리관 게이지, 키 칸, 흐린 큰 콤보를 그린다.
//       색과 모양은 여기 한곳에서만 정한다(CalmHud·GestureCalmHud는 이 함수만 부른다).
// 붙이는 곳: 없음 (CalmHud.DrawCalm, GestureCalmHud.Draw가 부른다).
// 성능: 원·유리 그라데이션은 작은 텍스처로 한 번만 만들어 두고 GUI.color로 색만 입힌다(매 프레임 새 메모리 없음).
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public static class CalmCabinet
    {
        // ---- 크기 표(배율 1 기준 논리 픽셀). 바꾸면 CalmHud 배치와 check_text_widths.py 표도 같이 본다 ----
        /// <summary>유리 길 양옆 나무 기둥 너비.</summary>
        public const float Pillar = 14;
        /// <summary>유리 길 위 꼭대기 나무 판 높이(놋쇠 띠 4 포함).</summary>
        public const float CrestHeight = 22;
        /// <summary>유리 길 아래 받침 무대 높이(놋쇠 띠 4 포함). 라비가 여기 선다.</summary>
        public const float StageHeight = 60;
        /// <summary>기둥 바깥 세로 유리관 게이지 너비와 기둥과의 틈.</summary>
        public const float TubeWidth = 14;
        public const float TubeGap = 6;
        /// <summary>게이지 아래 이름 칸 너비(편안함·경계). check_text_widths.py의 calm.calm/alert 줄과 맞춘다.</summary>
        public const float GaugeLabelWidth = 48;
        /// <summary>어울림이 켜지는 콤보 수(꼭대기 LED 개수와 같다). 실제 규칙은 CalmSession이 정한다; 여기는 보여 주기만.</summary>
        public const int HarmonyLeds = 8;

        // ---- 색표 (UiSkin 나무색 + 놋쇠 + 밤 유리) ----
        public static readonly Color Brass = new Color32(214, 176, 104, 255);
        public static readonly Color BrassHi = new Color32(246, 222, 160, 255);
        public static readonly Color BrassLo = new Color32(150, 112, 60, 255);
        public static readonly Color GlassTop = new Color32(18, 30, 38, 255);
        public static readonly Color GlassBottom = new Color32(30, 52, 50, 255);
        public static readonly Color GlassHarmony = new Color32(92, 66, 34, 255);
        public static readonly Color Led = new Color32(120, 214, 196, 255);
        public static readonly Color LedOff = new Color32(40, 60, 56, 255);
        public static readonly Color Cream = new Color32(250, 246, 230, 255);
        public static readonly Color KeyStrip = new Color32(20, 28, 26, 255);
        public static readonly Color Rug = new Color32(96, 62, 70, 255);
        public static readonly Color RugLine = new Color32(196, 150, 120, 255);
        public static readonly Color SpeakerBody = new Color32(44, 40, 36, 255);
        public static readonly Color Lcd = new Color32(20, 36, 30, 255);
        public static readonly Color LcdText = new Color32(120, 214, 160, 255);
        public static readonly Color Lamp = new Color32(232, 128, 92, 255);

        /// <summary>길 색 8개(키 번호 순서, 몸짓 색과 같은 순서). 4키는 앞 넷만 쓴다. 눈이 편하게 채도를 낮춘 파스텔.</summary>
        public static readonly Color[] LaneColors =
        {
            new Color32(140, 204, 242, 255),
            new Color32(152, 226, 140, 255),
            new Color32(250, 210, 102, 255),
            new Color32(242, 140, 152, 255),
            new Color32(186, 160, 232, 255),
            new Color32(120, 214, 196, 255),
            new Color32(246, 170, 120, 255),
            new Color32(226, 222, 204, 255),
        };

        private const int MaxDisc = 48;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): ResetStatics가 Play마다 비운다
        private static Texture2D[] discs;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): ResetStatics가 Play마다 비운다
        private static Texture2D[] rings;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): ResetStatics가 Play마다 비운다
        private static Texture2D glass, glassHarmony;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            discs = null; // 다음에 그릴 때 새로 만든다 (지난 Play의 텍스처를 붙잡지 않게)
            rings = null;
            glass = glassHarmony = null;
        }

        // ---------- 기본 도형 ----------

        private static void Tex(Rect r, Texture tex, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, tex);
            GUI.color = old;
        }

        /// <summary>지름 d(논리 픽셀)의 꽉 찬 원 텍스처(흰색). 픽셀 그림처럼 계단 모양 원이 되게 논리 크기로 만들고 배율만큼 키운다.</summary>
        private static Texture2D Disc(int d)
        {
            d = Mathf.Clamp(d, 1, MaxDisc);
            if (discs == null) discs = new Texture2D[MaxDisc + 1];
            if (discs[d] == null) discs[d] = MakeCircle(d, false);
            return discs[d];
        }

        /// <summary>지름 d의 1픽셀 고리 텍스처(흰색).</summary>
        private static Texture2D RingTex(int d)
        {
            d = Mathf.Clamp(d, 3, MaxDisc);
            if (rings == null) rings = new Texture2D[MaxDisc + 1];
            if (rings[d] == null) rings[d] = MakeCircle(d, true);
            return rings[d];
        }

        private static Texture2D MakeCircle(int d, bool ring)
        {
            var tex = new Texture2D(d, d, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color32[d * d];
            float c = d / 2f, r2 = c * c, inner = (c - 1) * (c - 1);
            for (int y = 0; y < d; y++)
                for (int x = 0; x < d; x++)
                {
                    float dx = x + 0.5f - c, dy = y + 0.5f - c, q = dx * dx + dy * dy;
                    bool on = q <= r2 && (!ring || q > inner);
                    px[y * d + x] = on ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
                }
            tex.SetPixels32(px);
            tex.Apply(false, true); // 다시 읽을 일이 없어 CPU 쪽 복사본은 버린다(메모리)
            return tex;
        }

        /// <summary>유리 길 세로 그라데이션(위 밤 남색 → 아래 숲 초록). 어울림이면 아래쪽부터 노을빛.</summary>
        private static Texture2D Glass(bool harmony)
        {
            if (harmony && glassHarmony != null) return glassHarmony;
            if (!harmony && glass != null) return glass;
            const int h = 32; // 32단 계단: 픽셀 그림에 맞게 띠가 보이는 그라데이션
            var tex = new Texture2D(1, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color32[h];
            for (int i = 0; i < h; i++)
            {
                float t = 1f - (i + 0.5f) / h; // 텍스처 0번 줄이 아래라서 뒤집는다: t=0 위, 1 아래
                var col = Color.Lerp(GlassTop, GlassBottom, t);
                if (harmony) col = Color.Lerp(col, GlassHarmony, 0.45f * t);
                px[i] = col;
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            if (harmony) glassHarmony = tex; else glass = tex;
            return tex;
        }

        public static void Circle(Vector2 c, float diameter, Color col, float s)
        {
            int d = Mathf.Max(1, Mathf.RoundToInt(diameter));
            float w = d * s;
            Tex(new Rect(Mathf.Round(c.x - w / 2), Mathf.Round(c.y - w / 2), w, w), Disc(d), col);
        }

        public static void RingAt(Vector2 c, float diameter, Color col, float s)
        {
            int d = Mathf.Max(3, Mathf.RoundToInt(diameter));
            float w = d * s;
            Tex(new Rect(Mathf.Round(c.x - w / 2), Mathf.Round(c.y - w / 2), w, w), RingTex(d), col);
        }

        /// <summary>나무 판: 어두운 테 + 나무 + 왼쪽 위 밝은 선, 오른쪽 아래 어두운 선(빛은 왼쪽 위에서 한 방향).</summary>
        public static void Wood(Rect r, float s)
        {
            UiSkin.Fill(r, UiSkin.Outline);
            UiSkin.Fill(new Rect(r.x + s, r.y + s, r.width - 2 * s, r.height - 2 * s), UiSkin.Wood);
            UiSkin.Fill(new Rect(r.x + s, r.y + s, r.width - 2 * s, s), UiSkin.WoodLight);
            UiSkin.Fill(new Rect(r.x + s, r.y + s, s, r.height - 2 * s), UiSkin.WoodLight);
            UiSkin.Fill(new Rect(r.x + s, r.yMax - 2 * s, r.width - 2 * s, s), UiSkin.WoodDark);
            UiSkin.Fill(new Rect(r.xMax - 2 * s, r.y + s, s, r.height - 2 * s), UiSkin.WoodDark);
        }

        /// <summary>놋쇠 띠(위 밝은 선, 아래 어두운 선).</summary>
        public static void BrassBar(Rect r, float s)
        {
            UiSkin.Fill(r, UiSkin.Outline);
            UiSkin.Fill(new Rect(r.x + s, r.y + s, r.width - 2 * s, r.height - 2 * s), Brass);
            UiSkin.Fill(new Rect(r.x + s, r.y + s, r.width - 2 * s, s), BrassHi);
            if (r.height > 4 * s) UiSkin.Fill(new Rect(r.x + s, r.yMax - 2 * s, r.width - 2 * s, s), BrassLo);
        }

        private static void Screw(float x, float y, float s)
        {
            UiSkin.Fill(new Rect(x, y, 3 * s, 3 * s), BrassLo);
            UiSkin.Fill(new Rect(x + s, y, s, 3 * s), BrassHi);
        }

        // ---------- 장 틀 ----------

        /// <summary>
        /// 유리 길(lanes) 둘레에 장을 그린다: 꼭대기 판(안테나·LED), 양옆 기둥, 유리 바탕. lit은 켜진 LED 수(콤보, 최대 8).
        /// 받침 무대는 DrawStage가 따로 그린다(라비·스피커가 있어서).
        /// </summary>
        public static void DrawFrame(Rect lanes, float s, bool harmony, int lit, float pulse)
        {
            float pil = Pillar * s;
            float x0 = lanes.x - pil, x1 = lanes.xMax + pil;
            float crestY = lanes.y - CrestHeight * s;
            // 안테나: 꼭대기 판 왼쪽 위에 짧은 막대 + 작은 램프(어울림이면 금빛).
            float ax = x0 + 14 * s;
            UiSkin.Fill(new Rect(ax, crestY - 10 * s, 2 * s, 10 * s), UiSkin.Outline);
            UiSkin.Fill(new Rect(ax - 2 * s, crestY - 14 * s, 6 * s, 5 * s), UiSkin.Outline);
            UiSkin.Fill(new Rect(ax - s, crestY - 13 * s, 4 * s, 3 * s), harmony ? UiSkin.AccentOnDark : Lamp);
            Wood(new Rect(x0 + 4 * s, crestY, x1 - x0 - 8 * s, (CrestHeight - 4) * s), s);
            BrassBar(new Rect(x0 + 2 * s, lanes.y - 6 * s, x1 - x0 - 4 * s, 6 * s), s);
            // LED 8개: 콤보만큼 켜진다(어울림이 켜지는 콤보 = 8). 다 켜지면 어울림.
            float ledW = 4 * s, step = 7 * s;
            float lx = Mathf.Round(lanes.center.x - (HarmonyLeds * step - 3 * s) / 2);
            float ly = crestY + 7 * s;
            for (int i = 0; i < HarmonyLeds; i++)
            {
                var cell = new Rect(lx + i * step, ly, ledW, ledW);
                UiSkin.Fill(new Rect(cell.x - s, cell.y - s, cell.width + 2 * s, cell.height + 2 * s), UiSkin.Outline);
                UiSkin.Fill(cell, i < lit ? (harmony ? UiSkin.AccentOnDark : Led) : LedOff);
            }
            // 기둥(유리 길 높이 + 받침까지). 나사 두 개, 스피커 망 세 줄.
            Wood(new Rect(x0, lanes.y - 2 * s, pil, lanes.height + 2 * s), s);
            Wood(new Rect(lanes.xMax, lanes.y - 2 * s, pil, lanes.height + 2 * s), s);
            for (int side = 0; side < 2; side++)
            {
                float px = side == 0 ? x0 : lanes.xMax;
                Screw(px + 5 * s, lanes.y + 6 * s, s);
                Screw(px + 5 * s, lanes.yMax - 9 * s, s);
                for (int k = 0; k < 6; k++) UiSkin.Fill(new Rect(px + 4 * s, lanes.y + (24 + k * 5) * s, pil - 8 * s, s), UiSkin.WoodDark);
            }
            // 유리: 그라데이션 + 박마다 숨 쉬듯 살짝 밝아짐(pulse) + 희미한 별 점(위쪽만).
            Tex(lanes, Glass(harmony), Color.white);
            if (pulse > 0) UiSkin.Fill(lanes, new Color(1f, 1f, 0.9f, pulse));
            for (int k = 0; k < 10; k++)
            {
                float sx = lanes.x + Mathf.Round(((k * 37) % 97) / 97f * (lanes.width - 2 * s));
                float sy = lanes.y + Mathf.Round((6 + (k * 53) % 110) * s);
                UiSkin.Fill(new Rect(sx, sy, s, s), new Color(0.86f, 0.9f, 0.94f, 0.25f));
            }
            // 유리 위쪽 반사 띠(한 줄): 유리처럼 보이게.
            UiSkin.Fill(new Rect(lanes.x, lanes.y, lanes.width, s), new Color(1, 1, 1, 0.08f));
        }

        /// <summary>장 바깥 x 범위(기둥 포함).</summary>
        public static float OuterLeft(Rect lanes, float s) { return lanes.x - Pillar * s; }
        public static float OuterRight(Rect lanes, float s) { return lanes.xMax + Pillar * s; }

        /// <summary>
        /// 받침 무대: 놋쇠 띠 + 나무 판, 가운데 둥근 깔개 위에 라비, 양쪽 스피커(위에 숫자 창). hop은 라비가 톡 튀는 높이(화면 픽셀).
        /// glow는 몸짓 색(없으면 a=0): 깔개가 그 색으로 빛난다.
        /// </summary>
        public static void DrawStage(Rect lanes, float s, Sprite monster, float hop, Color glow,
            string leftLcd, string leftLabel, string rightLcd, string rightLabel, GUIStyle small)
        {
            float x0 = OuterLeft(lanes, s) - 4 * s, x1 = OuterRight(lanes, s) + 4 * s;
            float y = lanes.yMax;
            BrassBar(new Rect(x0, y, x1 - x0, 6 * s), s);
            var floor = new Rect(x0, y + 5 * s, x1 - x0, (StageHeight - 5) * s);
            Wood(floor, s);
            float cx = Mathf.Round(lanes.center.x);
            float rugY = floor.yMax - 14 * s;
            if (glow.a > 0) Circle(new Vector2(cx, rugY + 4 * s), 60, new Color(glow.r, glow.g, glow.b, glow.a * 0.5f), s);
            // 깔개: 납작한 타원 대신 원 두 개를 겹쳐 눌린 모양(텍스처 하나로 그리려고 세로만 줄인다).
            Tex(new Rect(cx - 44 * s, rugY, 88 * s, 12 * s), Disc(32), UiSkin.Outline);
            Tex(new Rect(cx - 43 * s, rugY + s, 86 * s, 10 * s), Disc(32), Rug);
            Tex(new Rect(cx - 36 * s, rugY + 3 * s, 72 * s, 6 * s), RingTex(32), RugLine);
            // 라비: 깔개 가운데에 발을 붙여 세운다(정수배로 키워 픽셀이 고르게).
            if (monster != null && monster.texture != null)
            {
                var tr = monster.textureRect;
                float k = Units.FitScale(monster, 64 * s, (StageHeight - 14) * s); // 1배·2배 그림이 같은 크기로
                float w = tr.width * k, h = tr.height * k;
                var dst = new Rect(Mathf.Round(cx - w / 2), Mathf.Round(rugY + 7 * s - h - hop), w, h);
                var tex = monster.texture;
                if (Event.current.type == EventType.Repaint)
                    GUI.DrawTextureWithTexCoords(dst, tex, new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height));
            }
            Speaker(new Rect(x0 + 6 * s, floor.y + 6 * s, 42 * s, floor.height - 12 * s), s, leftLcd, leftLabel, small);
            Speaker(new Rect(x1 - 48 * s, floor.y + 6 * s, 42 * s, floor.height - 12 * s), s, rightLcd, rightLabel, small);
        }

        private static void Speaker(Rect r, float s, string lcd, string label, GUIStyle small)
        {
            UiSkin.Fill(r, UiSkin.Outline);
            UiSkin.Fill(new Rect(r.x + s, r.y + s, r.width - 2 * s, r.height - 2 * s), SpeakerBody);
            var screen = new Rect(r.x + 3 * s, r.y + 3 * s, r.width - 6 * s, 14 * s);
            UiSkin.Fill(screen, Lcd);
            UiSkin.Label(screen, lcd, small, LcdText);
            UiSkin.Label(new Rect(r.x, screen.yMax + s, r.width, 14 * s), label, small, UiSkin.DimOnDark);
            var cone = new Vector2(r.center.x, r.yMax - 8 * s);
            if (r.height > 40 * s)
            {
                Circle(cone, 12, UiSkin.Outline, s);
                Circle(cone, 10, new Color32(70, 64, 58, 255), s);
                Circle(cone, 4, new Color32(30, 26, 22, 255), s);
            }
        }

        // ---------- 노트 ----------

        /// <summary>둥근 소리 방울: 그림자 → 어두운 테 → 길 색 → 크림 속 → 옅은 길 색 속 → 왼쪽 위 반짝 점.</summary>
        public static void Note(Vector2 c, float diameter, Color col, float alpha, float s)
        {
            c = new Vector2(Mathf.Round(c.x), Mathf.Round(c.y));
            float d = Mathf.Max(8, diameter);
            Circle(c + new Vector2(0, s), d + 2, new Color(0, 0, 0, 0.35f * alpha), s);
            Circle(c, d + 2, WithA(UiSkin.Outline, alpha), s);
            Circle(c, d, WithA(col, alpha), s);
            Circle(c, d - 6, WithA(Cream, alpha), s);
            Circle(c, d - 10, WithA(Color.Lerp(Cream, col, 0.45f), alpha), s);
            float hx = c.x - (d / 2 - 4) * s, hy = c.y - (d / 2 - 4) * s;
            UiSkin.Fill(new Rect(hx - s, hy - s, 2 * s, 2 * s), new Color(1, 1, 1, alpha));
        }

        /// <summary>판정 고리(판정선 위 길마다). 누르면 안이 그 색으로 찬다.</summary>
        public static void Receptor(Vector2 c, float diameter, Color col, bool pressed, float s)
        {
            RingAt(c, diameter + 2, UiSkin.Outline, s);
            RingAt(c, diameter, WithA(col, pressed ? 1f : 0.5f), s);
            RingAt(c, diameter - 2, WithA(col, pressed ? 1f : 0.5f), s);
            if (pressed) Circle(c, diameter - 6, WithA(col, 0.35f), s);
        }

        /// <summary>맞춤 효과: 퍼지는 고리 + 떠오르는 빛 점 4개. age는 0~1(끝).</summary>
        public static void HitFx(Vector2 c, Color col, float age, float s)
        {
            if (age < 0 || age >= 1) return;
            float a = 1f - age;
            RingAt(c, 20 + age * 18, WithA(col, 0.8f * a), s);
            RingAt(c, 18 + age * 18, WithA(col, 0.5f * a), s);
            for (int i = 0; i < 4; i++)
            {
                float dx = (i == 0 ? -14 : i == 1 ? 12 : i == 2 ? -6 : 8) * age * s;
                float dy = (i == 0 ? -10 : i == 1 ? -14 : i == 2 ? -22 : -26) * age * s;
                UiSkin.Fill(new Rect(Mathf.Round(c.x + dx), Mathf.Round(c.y + dy), 2 * s, 2 * s), WithA(col, a));
            }
        }

        /// <summary>
        /// 홀드 리본: from에서 to까지(세로 또는 가로) 길 색 반투명 띠 + 어두운 테 + 가운데 크림 점선. fill(0~1)만큼 진하게 찬다(from 쪽부터).
        /// broken이면 빨갛게(일찍 뗌).
        /// </summary>
        public static void HoldRibbon(Vector2 from, Vector2 to, float width, Color col, float baseAlpha, float fill, float alpha, float s)
        {
            bool vertical = Mathf.Abs(to.y - from.y) > Mathf.Abs(to.x - from.x);
            float w = width * s;
            Rect r = vertical
                ? new Rect(Mathf.Round(from.x - w / 2), Mathf.Min(from.y, to.y), w, Mathf.Abs(to.y - from.y))
                : new Rect(Mathf.Min(from.x, to.x), Mathf.Round(from.y - w / 2), Mathf.Abs(to.x - from.x), w);
            UiSkin.Fill(vertical ? new Rect(r.x - s, r.y, r.width + 2 * s, r.height) : new Rect(r.x, r.y - s, r.width, r.height + 2 * s), WithA(UiSkin.Outline, Mathf.Max(baseAlpha, 0.5f * alpha)));
            UiSkin.Fill(r, WithA(col, baseAlpha));
            if (fill > 0)
            {
                Rect f = vertical
                    ? (to.y < from.y ? new Rect(r.x, r.yMax - r.height * fill, r.width, r.height * fill) : new Rect(r.x, r.y, r.width, r.height * fill))
                    : (to.x > from.x ? new Rect(r.x, r.y, r.width * fill, r.height) : new Rect(r.xMax - r.width * fill, r.y, r.width * fill, r.height));
                UiSkin.Fill(f, WithA(col, 0.9f * alpha));
            }
            // 가운데 점선: 6픽셀마다 3픽셀(몇 개 안 되게 긴 리본도 최대 40개로 자른다).
            float len = vertical ? r.height : r.width;
            int dots = Mathf.Min(40, Mathf.FloorToInt(len / (6 * s)));
            for (int i = 0; i < dots; i++)
            {
                float o = (3 + i * 6) * s;
                UiSkin.Fill(vertical ? new Rect(r.center.x - s, r.y + o, 2 * s, 3 * s) : new Rect(r.x + o, r.center.y - s, 3 * s, 2 * s), WithA(Cream, 0.7f * alpha));
            }
            // 끝 작은 방울: 어디서 떼는지.
            Circle(to, Mathf.Min(10, width + 2), WithA(UiSkin.Outline, alpha), s);
            Circle(to, Mathf.Min(8, width), WithA(col, alpha), s);
        }

        // ---------- 판정선 · 키 칸 ----------

        /// <summary>판정선: 위쪽으로 은은한 빛 + 놋쇠 막대(길보다 양옆 4 넓게).</summary>
        public static void JudgeLine(Rect lanes, float hitY, bool harmony, float s)
        {
            for (int i = 0; i < 6; i++)
                UiSkin.Fill(new Rect(lanes.x, hitY - (18 - i * 3) * s, lanes.width, 3 * s), new Color(1f, 0.93f, 0.7f, (harmony ? 0.03f : 0.02f) * (i + 1)));
            BrassBar(new Rect(lanes.x - 4 * s, hitY - 2 * s, lanes.width + 8 * s, 5 * s), s);
        }

        /// <summary>아래 키 줄 바탕(유리 아래 어두운 띠).</summary>
        public static void KeyRow(Rect row, float s)
        {
            UiSkin.Fill(row, KeyStrip);
            UiSkin.Fill(new Rect(row.x, row.y, row.width, s), new Color(1, 1, 1, 0.12f));
        }

        /// <summary>키 칸 하나: 키 판(눌리면 길 색) + 그 아래 이름 + 길 색 눈금.</summary>
        /// <summary>12px 글꼴 한 줄 높이(배율 1). 글 칸 높이는 이보다 작으면 글 아래가 잘린다.</summary>
        public const float LineHeight = 16;

        public static void KeyCell(Rect cell, string key, string name, Color col, bool pressed, float s, GUIStyle keyStyle, GUIStyle nameStyle)
        {
            float kw = Mathf.Max(16 * s, Mathf.Min(cell.width - 4 * s, Hud.TextWidth(key, keyStyle) + 8 * s));
            var face = new Rect(Mathf.Round(cell.center.x - kw / 2), cell.y + 3 * s, kw, 14 * s);
            if (pressed)
            {
                UiSkin.Fill(new Rect(face.x - s, face.y - s, face.width + 2 * s, face.height + 2 * s), UiSkin.Outline);
                UiSkin.Fill(face, col);
            }
            else UiSkin.KeyFaceRect(face, s, false);
            UiSkin.Label(new Rect(face.x, face.y - s, face.width, face.height), key, keyStyle, UiSkin.KeyText);
            // 이름 칸은 12px 글꼴 한 줄(16) 높이. 14로 두면 한글 아래가 잘리고 밑의 색 줄과 겹쳤다(시험 소감).
            UiSkin.Label(new Rect(cell.x, face.yMax + s, cell.width, LineHeight * s), name, nameStyle, UiSkin.TextOnDark);
            UiSkin.Fill(new Rect(cell.center.x - 4 * s, cell.yMax - 2 * s, 8 * s, 2 * s), col);
        }

        // ---------- 게이지 · 콤보 ----------

        /// <summary>
        /// 세로 유리관 게이지: 아래에서 위로 찬다. 아래 이름과 값(예: "62%")을 적는다. 놋쇠 관 + 눈금 + 유리 반사.
        /// </summary>
        public static void Tube(Rect r, float value, Color bottom, Color top, float s, string label, string valueText, Color valueColor, GUIStyle style)
        {
            UiSkin.Fill(r, UiSkin.Outline);
            UiSkin.Fill(new Rect(r.x + s, r.y + s, r.width - 2 * s, r.height - 2 * s), BrassLo);
            var inner = new Rect(r.x + 3 * s, r.y + 3 * s, r.width - 6 * s, r.height - 6 * s);
            UiSkin.Fill(inner, new Color32(14, 22, 24, 255));
            float fh = Mathf.Round(inner.height * Mathf.Clamp01(value));
            // 두 색 사이를 4단으로 나눠 칠한다(관이 밋밋하지 않게, 그리기 수는 적게).
            for (int i = 0; i < 4; i++)
            {
                float y0 = inner.yMax - fh * (i + 1) / 4f, h = fh / 4f;
                UiSkin.Fill(new Rect(inner.x, Mathf.Round(y0), inner.width, Mathf.Ceil(h)), Color.Lerp(bottom, top, i / 3f * Mathf.Clamp01(value)));
            }
            UiSkin.Fill(new Rect(inner.x + s, inner.y + s, 2 * s, inner.height - 2 * s), new Color(1, 1, 1, 0.15f));
            for (int k = 1; k < 5; k++) UiSkin.Fill(new Rect(inner.xMax - s, inner.y + Mathf.Round(inner.height * k / 5f), 2 * s, s), BrassHi);
            float lw = GaugeLabelWidth * s;
            UiSkin.OutlinedLabel(new Rect(r.center.x - lw / 2, r.yMax + 2 * s, lw, 14 * s), label, style, UiSkin.TextOnDark, s);
            UiSkin.OutlinedLabel(new Rect(r.center.x - lw / 2, r.yMax + 16 * s, lw, 14 * s), valueText, style, valueColor, s);
        }

        private static Color WithA(Color c, float a)
        {
            c.a *= a;
            return c;
        }
    }
}
