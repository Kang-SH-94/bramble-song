// 역할: 공연 화면 양옆 두 창을 그린다.
//       오른쪽 "무대" 창: 무대에 세운 라비 악단 전부가 막 앞 나무 바닥에 서고, 소리 낸 라비는 폴짝 뛰며 발밑이 파트 색으로 빛나고 음표가 떠오른다.
//       왼쪽 "차례" 창: 지금 가장 많이 울리는 라비(BandSpotlight)를 수채 큰 그림(노래 자세, 없으면 옆모습)으로 크게 보여 준다.
// 붙이는 곳: 없음 (보통 C# 클래스). BandConcertHud가 하나 들고 공연 중에 Draw를 부른다. 보스전(BossMode)은 자기 무대 창이 있어 부르지 않는다.
// 왜: 무대 라비가 왼쪽 위 작은 칸에만 있어 안 보였다(12-17 사용자). 승인된 시안: 1번(오른쪽 무대 창) 기본 + 4번(차례 큰 그림)을 줄여 반대편.
//     막·바닥 모양은 보스전 무대 창(BossDuetHud.DrawStage)과 같은 색(UiSkin.Stage*)을 쓴다.
// 성능: 라비 그림·이름·파트 글은 악단이 바뀔 때만 찾고 만든다. 차례 글은 차례가 바뀔 때만 만든다. 매 프레임은 계산과 그리기뿐(작업 규칙 1번).
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class BandStageWindows
    {
        // 크기(논리 픽셀). 장(노트 길) 양옆 남는 자리에 맞춰 줄이되, 최소보다 좁으면 그 창은 그리지 않는다(노트 길이 먼저).
        private const float StageWidth = 330, StageMinWidth = 250;
        private const float SpotWidth = 230, SpotMinWidth = 170;
        internal const float WindowHeight = 220, StripHeight = 20, FloorHeight = 40, SpotFloorHeight = 28;
        internal const float TopY = 38, EdgeGap = 10, CabinetGap = 14;
        /// <summary>소리 낸 라비가 폴짝 뛰는 시간(초). 예전 자리 칸 반짝임과 같은 길이.</summary>
        internal const double HopSeconds = 0.18;
        /// <summary>음표가 떠올라 사라지는 시간(초).</summary>
        internal const double NoteSeconds = 0.6;
        /// <summary>차례 그림이 바뀔 때 새 그림이 나타나는 시간(초). 번쩍이지 않게 부드럽게.</summary>
        private const float SpotFadeSeconds = 0.3f;

        private readonly BandSpotlight spotlight = new BandSpotlight();
        private readonly Sprite[] idle0 = new Sprite[BandRules.MaxSeats];
        private readonly Sprite[] idle1 = new Sprite[BandRules.MaxSeats];
        private readonly string[] species = new string[BandRules.MaxSeats];
        private readonly string[] names = new string[BandRules.MaxSeats];
        private readonly string[] partNames = new string[BandRules.MaxSeats];
        private readonly BandPart[] parts = new BandPart[BandRules.MaxSeats];
        private int count, stamp = -1;
        private double lastSongTime = double.MaxValue;
        private int shownSpot = -2;
        private float spotShownAt;
        private string spotText, stageTitle;

        /// <summary>공연 중 매 OnGUI. cabinetLeft/Right = 나무 장 바깥 끝(화면 x). 창은 그 바깥에 놓는다.</summary>
        public void Draw(BandConcert c, Rect view, float cabinetLeft, float cabinetRight, float s)
        {
            Refresh(c);
            if (count == 0) return;
            double t = c.SongTime;
            if (t < lastSongTime - 0.5) spotlight.Reset(BandSpotlight.FirstSeat(parts, count)); // 새 판(다시 하기): 처음부터
            lastSongTime = t;
            int spot = spotlight.Update(t, c.SeatLastSound, parts, count);

            float y = view.y + (TopY + BandConcertHud.LyricExtra(c)) * s;
            float rightAvail = view.xMax - EdgeGap * s - (cabinetRight + CabinetGap * s);
            float rw = Mathf.Min(StageWidth * s, rightAvail);
            if (rw >= StageMinWidth * s)
            {
                var box = new Rect(Mathf.Round(cabinetRight + CabinetGap * s + (rightAvail - rw) / 2), y, Mathf.Round(rw), WindowHeight * s);
                DrawStage(c, box, t, s);
            }
            float leftAvail = cabinetLeft - CabinetGap * s - (view.x + EdgeGap * s);
            float lw = Mathf.Min(SpotWidth * s, leftAvail);
            if (lw >= SpotMinWidth * s && spot >= 0)
            {
                var box = new Rect(Mathf.Round(view.x + EdgeGap * s + (leftAvail - lw) / 2), y, Mathf.Round(lw), WindowHeight * s);
                DrawSpot(c, box, spot, t, s);
            }
        }

        private void Refresh(BandConcert c)
        {
            int n = Mathf.Min(c.Members.Count, BandRules.MaxSeats);
            int st = n;
            for (int i = 0; i < n; i++) st = st * 31 + c.Members[i].Id;
            if (st == stamp) return;
            stamp = st;
            count = n;
            for (int i = 0; i < n; i++)
            {
                var m = c.Members[i];
                string baseKey = "monster." + m.SpeciesId + (m.IsVariant ? ".variant" : "");
                idle0[i] = SpriteRegistry.Frame(baseKey, "idle", 0);
                idle1[i] = SpriteRegistry.Frame(baseKey, "idle", 1);
                if (idle1[i] == null) idle1[i] = idle0[i];
                species[i] = m.SpeciesId;
                parts[i] = BandRules.VoiceOf(MonsterCatalog.Get(m.SpeciesId)).Part;
                names[i] = VillageText.MonsterName(m.SpeciesId);
                partNames[i] = StagePanel.PartName(parts[i]);
            }
            stageTitle = Hud.Text("band.window.stage", "무대");
            spotlight.Reset(BandSpotlight.FirstSeat(parts, count));
            shownSpot = -2;
        }

        // ---------- 오른쪽: 무대 창 ----------

        private void DrawStage(BandConcert c, Rect box, double t, float s)
        {
            var inner = Curtain(box, FloorHeight, s);
            float fy = inner.yMax - FloorHeight * s;
            float step = inner.width / count;
            double beat = c.BeatSeconds;
            long beatIndex = t > 0 && beat > 0 ? (long)c.BeatAt(t) : 0;
            float maxH = Mathf.Min(70 * s, fy - inner.y - 30 * s);
            // 뒷줄(짝수 자리)을 먼저, 앞줄(홀수 자리)을 나중에 그려 겹쳐도 앞줄이 가리지 않게 지그재그로 세운다.
            for (int pass = 0; pass < 2; pass++)
                for (int i = pass; i < count; i += 2)
                {
                    float cx = inner.x + step * (i + 0.5f);
                    float feet = fy + (pass == 0 ? 16 : 24) * s;
                    var col = UiSkin.BandPartColors[(int)parts[i]];
                    double age = t - c.SeatLastSound[i];
                    bool sounding = age >= 0 && age < HopSeconds;
                    float hop = sounding ? Mathf.Round(4 * s * (float)(1 - age / HopSeconds)) : 0f;
                    if (sounding) Glow(cx, feet, step * 0.42f, col, (float)(1 - age / HopSeconds), s);
                    UiSkin.Fill(new Rect(Mathf.Round(cx - step * 0.3f), Mathf.Round(feet - 3 * s), Mathf.Round(step * 0.6f), 3 * s), new Color(0, 0, 0, 0.3f));
                    // 박마다 대기 그림을 번갈아(자리마다 엇갈리게) 숨 쉬듯 보인다.
                    var sp = ((beatIndex + i) & 1) == 0 ? idle0[i] : idle1[i];
                    float h = SpriteFeet(new Vector2(cx, feet - hop), step * 1.3f, maxH, sp);
                    if (age >= 0 && age < NoteSeconds) NoteMark(new Vector2(cx + step * 0.22f, feet - hop - h - 4 * s), (float)(age / NoteSeconds), col, s);
                }
            StageTitle(box, stageTitle, s);
            // 파트 이름 띠(창 아래). 지금 소리 내는 파트는 그 색으로.
            var strip = new Rect(box.x + 6 * s, box.yMax + 2 * s, box.width - 12 * s, StripHeight * s);
            UiSkin.Fill(strip, UiSkin.StripFill);
            HudZones.Mark(strip);
            var style = Hud.Style(11, TextAnchor.MiddleCenter);
            for (int i = 0; i < count; i++)
            {
                double age = t - c.SeatLastSound[i];
                bool on = age >= 0 && age < NoteSeconds;
                float cx = inner.x + step * (i + 0.5f);
                UiSkin.Label(new Rect(cx - step / 2, strip.y, step, strip.height), partNames[i], style, on ? UiSkin.Deep(UiSkin.BandPartColors[(int)parts[i]]) : UiSkin.Dim);
            }
        }

        // ---------- 왼쪽: 차례 큰 그림 ----------

        private void DrawSpot(BandConcert c, Rect box, int spot, double t, float s)
        {
            if (spot != shownSpot)
            {
                shownSpot = spot;
                spotShownAt = Time.unscaledTime;
                spotText = names[spot] + " · " + partNames[spot]; // 차례가 바뀔 때만 만든다
            }
            var inner = Curtain(box, SpotFloorHeight, s);
            var col = UiSkin.BandPartColors[(int)parts[spot]];
            float fade = Mathf.Clamp01((Time.unscaledTime - spotShownAt) / SpotFadeSeconds);
            var old = GUI.color;
            GUI.color = new Color(old.r, old.g, old.b, old.a * fade);
            var art = new Rect(inner.x + 6 * s, inner.y + 16 * s, inner.width - 12 * s, inner.height - 16 * s - 8 * s);
            RabiPortrait.Draw(art, species[spot], Time.unscaledTime, PortraitReaction.None, 0f, false, PortraitMotion.SeedOf(species[spot]), PortraitPoseKind.Sing);
            GUI.color = old;
            double age = t - c.SeatLastSound[spot];
            if (age >= 0 && age < NoteSeconds)
            {
                // 노래하는 입 근처(머리 위)에 음표가 떠오른다. 그림을 크게 움직이지 않고 표시로 알린다(작업 규칙: 머리 위 표시).
                var head = RabiPortrait.LastHeadTop;
                float side = RabiPortrait.LastFacesRight ? 1f : -1f;
                var at = new Vector2(Mathf.Clamp(head.x + side * 28 * s, inner.x + 10 * s, inner.xMax - 10 * s), Mathf.Max(inner.y + 22 * s, head.y + 6 * s));
                NoteMark(at, (float)(age / NoteSeconds), col, s);
            }
            var strip = new Rect(box.x + 6 * s, box.yMax + 2 * s, box.width - 12 * s, StripHeight * s);
            UiSkin.Fill(strip, UiSkin.StripFill);
            HudZones.Mark(strip);
            UiSkin.Label(strip, spotText, Hud.Style(11, TextAnchor.MiddleCenter, true), UiSkin.Deep(col));
        }

        // ---------- 공용 그리기 ----------

        /// <summary>판 + 막(세로 주름) + 나무 바닥. 보스전 무대 창과 같은 색. 막 안쪽 칸을 돌려준다.</summary>
        private static Rect Curtain(Rect box, float floorHeight, float s)
        {
            UiSkin.Section(box, s, null, null); // 칸 자리를 HudZones에 적는다
            var inner = new Rect(box.x + 6 * s, box.y + 6 * s, box.width - 12 * s, box.height - 12 * s);
            float fy = inner.yMax - floorHeight * s;
            UiSkin.Fill(inner, UiSkin.StageBack);
            float fold = 10 * s;
            for (float x = inner.x; x < inner.xMax - s; x += fold)
            {
                float w = Mathf.Min(fold / 2, inner.xMax - x);
                UiSkin.Fill(new Rect(x, inner.y, w, fy - inner.y), UiSkin.StageCurtain);
                if (x + w < inner.xMax) UiSkin.Fill(new Rect(x + w, inner.y, Mathf.Min(fold / 2, inner.xMax - x - w), fy - inner.y), UiSkin.StageCurtainHi);
            }
            UiSkin.Fill(new Rect(inner.x, inner.y, inner.width, 12 * s), UiSkin.StageCurtainHi);
            UiSkin.Fill(new Rect(inner.x, inner.y + 12 * s, inner.width, s), UiSkin.Outline);
            // 위에서 내리는 조명 한 줄기(가운데, 은은하게 넓어짐)
            float cx = inner.center.x, top = inner.y + 13 * s, span = fy - top;
            for (int i = 0; i < 6; i++)
            {
                float half = (14 + i * 7) * s;
                UiSkin.Fill(new Rect(Mathf.Round(cx - half), Mathf.Round(top + i * span / 6f), Mathf.Round(half * 2), Mathf.Ceil(span / 6f)), UiSkin.StageLight);
            }
            UiSkin.Fill(new Rect(inner.x, fy, inner.width, floorHeight * s), UiSkin.StageFloor);
            UiSkin.Fill(new Rect(inner.x, fy, inner.width, s), UiSkin.WoodLight);
            for (float x = inner.x + 24 * s; x < inner.xMax; x += 24 * s) UiSkin.Fill(new Rect(x, fy, s, floorHeight * s), UiSkin.WoodDark);
            return inner;
        }

        internal static void StageTitle(Rect box, string text, float s)
        {
            var st = Hud.Style(12, TextAnchor.MiddleCenter, true);
            UiSkin.OutlinedLabel(new Rect(box.x + 8 * s, box.y + 8 * s, box.width - 16 * s, 16 * s), text, st, UiSkin.AccentOnDark, s);
        }

        /// <summary>발밑 빛: 파트 색 납작한 타원(세 겹 네모로 흉내). alpha는 1에서 0으로 옅어진다.</summary>
        private static void Glow(float cx, float feet, float halfW, Color col, float alpha, float s)
        {
            for (int k = 0; k < 3; k++)
            {
                float hw = halfW * (1f - k * 0.22f);
                float hh = (5 - k) * s;
                col.a = 0.22f * alpha;
                UiSkin.Fill(new Rect(Mathf.Round(cx - hw), Mathf.Round(feet - hh), Mathf.Round(hw * 2), Mathf.Round(hh * 2)), col);
            }
        }

        /// <summary>작은 음표(♪)를 네모로 그린다(글꼴에 기호가 없어도 보이게). k = 0→1 나이: 위로 떠오르며 옅어진다.</summary>
        internal static void NoteMark(Vector2 at, float k, Color col, float s)
        {
            float rise = 10 * s * k;
            float a = 1f - k * k;
            var outline = new Color(UiSkin.Outline.r, UiSkin.Outline.g, UiSkin.Outline.b, a);
            col.a = a;
            float x = Mathf.Round(at.x), y = Mathf.Round(at.y - rise);
            // 테두리 먼저(한 칸 크게), 그 위에 색
            UiSkin.Fill(new Rect(x - 1 * s, y + 6 * s, 6 * s, 5 * s), outline);   // 머리
            UiSkin.Fill(new Rect(x + 3 * s, y - 1 * s, 3 * s, 9 * s), outline);   // 기둥
            UiSkin.Fill(new Rect(x + 4 * s, y - 1 * s, 5 * s, 4 * s), outline);   // 꼬리
            UiSkin.Fill(new Rect(x, y + 7 * s, 4 * s, 3 * s), col);
            UiSkin.Fill(new Rect(x + 4 * s, y, s, 8 * s), col);
            UiSkin.Fill(new Rect(x + 5 * s, y, 3 * s, 2 * s), col);
        }

        /// <summary>발밑을 feet에 맞춰 그림을 그린다(maxW×maxH 안, 1배·2배 그림이 같은 크기). 그린 높이를 돌려준다.</summary>
        internal static float SpriteFeet(Vector2 feet, float maxW, float maxH, Sprite sp)
        {
            if (Event.current.type != EventType.Repaint || sp == null || sp.texture == null) return 0f;
            var tr = sp.textureRect;
            float k = Units.FitScale(sp, maxW, maxH);
            float w = tr.width * k, h = tr.height * k;
            var dst = new Rect(Mathf.Round(feet.x - w / 2), Mathf.Round(feet.y - h), w, h);
            var tex = sp.texture;
            GUI.DrawTextureWithTexCoords(dst, tex, new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height));
            return h;
        }
    }
}
