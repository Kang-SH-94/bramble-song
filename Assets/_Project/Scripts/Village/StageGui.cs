// 역할: 무대 창(StagePanel)이 쓰는 역할별 그리기 도구. 제목 붙은 칸, 역할마다 색이 다른 버튼(보통·고름·잠김·도전 켬·난이도 색),
//       주홍 둥근 "공연 시작" 버튼, 테두리만 있는 보조 버튼, 색 이름표(파트·난이도), 켜고 끄는 스위치.
// 붙이는 곳: 없음 (정적 도구). OnGUI 안에서만 부른다. 색은 UiSkin의 Role* 한곳에서 가져온다.
// 왜 따로 두나: 한 창의 버튼이 모두 같은 초록이라 고른 것·잠긴 것·켠 것이 안 읽히고 구역 구분이 안 된다는 지적(12-17).
// 시안: /mnt/project-files/mockups/stage-panel/ (mock.py). 모든 칸은 논리 픽셀 × 화면 배율(S)로 잡는다.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public static class StageGui
    {
        public enum Look { Normal, Selected, Locked }

        private static float S { get { return VillageGui.S; } }

        private static bool Repaint { get { return Event.current.type == EventType.Repaint; } }

        /// <summary>보이지 않는 클릭 칸. enabled가 false면 눌리지 않는다.</summary>
        private static bool Click(Rect r, bool enabled)
        {
            if (!enabled) return false;
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        private static bool Hover(Rect r, bool enabled) { return enabled && r.Contains(Event.current.mousePosition); }

        // ---------- 칸 ----------

        /// <summary>
        /// 제목 붙은 칸: 판보다 어두운 바탕 + 선, 위에 그 구역 색 띠, 제목은 위 선에 걸친 이름표(구역 색 글 + 왼쪽 색 막대).
        /// step이 1 이상이면 제목 앞에 번호 칸(차례대로 하는 일, 연습 탭)을 단다.
        /// </summary>
        public static void Section(Rect r, string title, Color accent, string iconKey = null, int step = 0, string stepText = null)
        {
            float s = S;
            HudZones.Mark(r);
            if (Repaint)
            {
                Hud.Fill(r, UiSkin.Line);
                Hud.Fill(new Rect(r.x + s, r.y + s, r.width - 2 * s, r.height - 2 * s), UiSkin.SectionFill);
                Hud.Fill(new Rect(r.x + s, r.y + s, r.width - 2 * s, 2 * s), UiSkin.Lighten(accent, 0.35f));
            }
            if (string.IsNullOrEmpty(title)) return;
            float th = 14 * s;
            float tw = VillageGui.TextWidth(title) + (iconKey != null ? 14 * s : 0) + (step > 0 ? 14 * s : 0);
            var plate = new Rect(r.x + 8 * s, r.y - th / 2, tw + 12 * s, th);
            HudZones.BeginAllowEdge(); // 칸 제목은 일부러 윗테에 걸쳐 그린다
            if (Repaint)
            {
                Hud.Fill(plate, new Color(UiSkin.PanelFill.r, UiSkin.PanelFill.g, UiSkin.PanelFill.b, 1f));
                Hud.Fill(new Rect(plate.x, plate.y, 2 * s, plate.height), accent);
            }
            float x = plate.x + 6 * s;
            if (step > 0)
            {
                var b = new Rect(x, plate.y + s, 12 * s, 12 * s);
                if (Repaint) Hud.Fill(b, accent);
                VillageGui.Label(b, stepText, VillageGui.BodySize, TextAnchor.MiddleCenter, true, UiSkin.RoleGoldInk);
                x += 14 * s;
            }
            if (iconKey != null)
            {
                VillageGui.Icon(new Rect(x, plate.y + s, 12 * s, 12 * s), iconKey, 1);
                x += 14 * s;
            }
            VillageGui.Label(new Rect(x, plate.y, plate.xMax - x, th), title, VillageGui.BodySize, TextAnchor.MiddleLeft, false, UiSkin.Deep(accent));
            HudZones.EndAllowEdge();
        }

        /// <summary>얇은 선 카드(목록 한 장). edge가 테두리 색.</summary>
        public static void Card(Rect r, Color fill, Color edge)
        {
            if (!Repaint) return;
            float s = S;
            Hud.Fill(r, edge);
            Hud.Fill(new Rect(r.x + s, r.y + s, r.width - 2 * s, r.height - 2 * s), fill);
        }

        /// <summary>빈 자리 칸: 점선 테 + 가운데 "+"(아래 목록에서 골라 넣는 자리라는 뜻).</summary>
        public static void EmptySlot(Rect r)
        {
            if (!Repaint) return;
            float s = S;
            Hud.Fill(r, UiSkin.SectionFill);
            for (float k = 0; k < r.width - s; k += 6 * s)
            {
                Hud.Fill(new Rect(r.x + k, r.y, Mathf.Min(3 * s, r.width - k), s), UiSkin.Line);
                Hud.Fill(new Rect(r.x + k, r.yMax - s, Mathf.Min(3 * s, r.width - k), s), UiSkin.Line);
            }
            for (float k = 0; k < r.height - s; k += 6 * s)
            {
                Hud.Fill(new Rect(r.x, r.y + k, s, Mathf.Min(3 * s, r.height - k)), UiSkin.Line);
                Hud.Fill(new Rect(r.xMax - s, r.y + k, s, Mathf.Min(3 * s, r.height - k)), UiSkin.Line);
            }
            float cx = Mathf.Round(r.center.x), cy = r.y + 22 * s;
            Hud.Fill(new Rect(cx - 6 * s, cy - s, 12 * s, 2 * s), UiSkin.Line);
            Hud.Fill(new Rect(cx - s, cy - 6 * s, 2 * s, 12 * s), UiSkin.Line);
        }

        /// <summary>
        /// 연습 구간 칸(곡을 마디로 나눈 한 칸): 고른 구간 안이면 파랑, 밖이면 나무색. 칸 안에 작은 음표 무늬 + 오른쪽 위 번호.
        /// 눌리면 true.
        /// </summary>
        public static bool BarCell(Rect r, string number, bool inRange)
        {
            HudZones.CheckInside(r, number);
            if (Repaint)
            {
                float s = S;
                if (inRange) Bevel(r, Hover(r, true) ? UiSkin.Lighten(UiSkin.RoleRange, 0.1f) : UiSkin.RoleRange, UiSkin.Lighten(UiSkin.RoleRange, 0.25f), UiSkin.Darken(UiSkin.RoleRange, 0.4f));
                else Bevel(r, Hover(r, true) ? UiSkin.RoleWoodHover : UiSkin.RoleWood, UiSkin.RoleWoodHi, UiSkin.RoleWoodLo);
                Color note = inRange ? UiSkin.Lighten(UiSkin.RoleRange, 0.5f) : UiSkin.Darken(UiSkin.RoleWood, 0.25f);
                // 음표 셋(머리 3×3 + 꼬리 1×11), 칸이 좁으면 들어가는 만큼만
                for (int k = 0; k < 3; k++)
                {
                    float nx = r.x + (6 + k * 10) * s;
                    if (nx + 4 * s > r.xMax - 12 * s) break;
                    float ny = r.y + (18 - (k % 2) * 4) * s;
                    Hud.Fill(new Rect(nx, ny, 3 * s, 3 * s), note);
                    Hud.Fill(new Rect(nx + 2 * s, ny - 10 * s, s, 11 * s), note);
                }
                VillageGui.Label(new Rect(r.x, r.y + 2 * s, r.width - 4 * s, 12 * s), number, VillageGui.BodySize, TextAnchor.MiddleRight, false, UiSkin.InkOn(inRange ? UiSkin.RoleRange : UiSkin.RoleWood));
            }
            return Click(r, true);
        }

        /// <summary>가로 구분선(칸 안 묶음 사이).</summary>
        public static void Divider(float x, float y, float w)
        {
            if (Repaint) Hud.Fill(new Rect(x, y, w, S), UiSkin.Line);
        }

        // ---------- 버튼 ----------

        private static void Bevel(Rect r, Color fill, Color hi, Color lo)
        {
            float s = S;
            Hud.Fill(r, UiSkin.Outline);
            Hud.Fill(new Rect(r.x + s, r.y + s, r.width - 2 * s, r.height - 2 * s), fill);
            Hud.Fill(new Rect(r.x + s, r.y + s, r.width - 2 * s, s), hi);
            Hud.Fill(new Rect(r.x + s, r.yMax - 2 * s, r.width - 2 * s, s), lo);
        }

        /// <summary>
        /// 역할 버튼. Normal = 나무색(고를 수 있음), Selected = 금빛 + 어두운 글씨(고른 것), Locked = 짙은 회색 + 자물쇠(못 고름).
        /// sub가 있으면 두 줄(위 이름, 아래 작은 설명). enabled가 false면(공연 중 등) 흐리게. 눌리면 true.
        /// </summary>
        public static bool Button(Rect r, string label, Look look, bool enabled = true, string sub = null)
        {
            HudZones.CheckInside(r, label);
            bool on = enabled && look != Look.Locked;
            if (Repaint)
            {
                float s = S;
                Color tc, sc;
                if (look == Look.Locked)
                {
                    if (!UiSkin.Plank(r, s, UiPart.ButtonLock))
                    {
                        Hud.Fill(r, UiSkin.RoleLockEdge);
                        Hud.Fill(new Rect(r.x + s, r.y + s, r.width - 2 * s, r.height - 2 * s), UiSkin.RoleLock);
                    }
                    tc = sc = UiSkin.RoleLockText;
                }
                else if (look == Look.Selected)
                {
                    if (!UiSkin.Plank(r, s, UiPart.ButtonOn)) Bevel(r, UiSkin.RoleGold, UiSkin.RoleGoldHi, UiSkin.RoleGoldLo);
                    tc = UiSkin.RoleGoldInk; sc = UiSkin.RoleGoldInk;
                }
                else
                {
                    if (!UiSkin.Plank(r, s, Hover(r, on) ? UiPart.ButtonHover : UiPart.Button)) Bevel(r, Hover(r, on) ? UiSkin.RoleWoodHover : UiSkin.RoleWood, UiSkin.RoleWoodHi, UiSkin.RoleWoodLo);
                    tc = sc = enabled ? UiSkin.RoleGoldInk : UiSkin.RoleLockText;
                }
                if (look == Look.Locked)
                {
                    // 자물쇠 + 글을 가운데에
                    float w = VillageGui.TextWidth(label) + 9 * s;
                    float x = Mathf.Round(r.center.x - w / 2);
                    Lock(x, Mathf.Round(r.center.y - 4 * s), 1, tc);
                    VillageGui.Label(new Rect(x + 9 * s, r.y, w, r.height), label, VillageGui.BodySize, TextAnchor.MiddleLeft, false, tc);
                }
                else TwoLines(r, label, sub, tc, sc);
            }
            return Click(r, on);
        }

        private static void TwoLines(Rect r, string label, string sub, Color tc, Color sc)
        {
            float s = S;
            if (string.IsNullOrEmpty(sub))
            {
                VillageGui.Label(r, label, VillageGui.BodySize, TextAnchor.MiddleCenter, false, tc);
                return;
            }
            VillageGui.Label(new Rect(r.x, r.center.y - 14 * s, r.width, 14 * s), label, VillageGui.BodySize, TextAnchor.MiddleCenter, false, tc);
            VillageGui.Label(new Rect(r.x, r.center.y, r.width, 14 * s), sub, VillageGui.BodySize, TextAnchor.MiddleCenter, false, sc);
        }

        /// <summary>색 버튼(난이도처럼 항목마다 고유색). 고르지 않았으면 어두운 바탕 + 왼쪽 색 막대, 고르면 색으로 채우고 금빛 테.</summary>
        public static bool Colored(Rect r, string label, string sub, Color col, bool selected, bool enabled)
        {
            HudZones.CheckInside(r, label);
            if (Repaint)
            {
                float s = S;
                if (selected)
                {
                    Hud.Fill(new Rect(r.x - s, r.y - s, r.width + 2 * s, r.height + 2 * s), UiSkin.Accent);
                    Bevel(r, col, UiSkin.Lighten(col, 0.3f), UiSkin.Darken(col, 0.35f));
                    TwoLines(r, label, sub, UiSkin.InkOn(col), UiSkin.InkOn(col));
                }
                else
                {
                    Hud.Fill(r, UiSkin.Deep(col));
                    var inner = new Rect(r.x + s, r.y + s, r.width - 2 * s, r.height - 2 * s);
                    Hud.Fill(inner, Hover(r, enabled) ? UiSkin.Lighten(UiSkin.Soft(col), 0.4f) : UiSkin.Soft(col));
                    Hud.Fill(new Rect(inner.x, inner.y, 3 * s, inner.height), col);
                    TwoLines(new Rect(r.x + 2 * s, r.y, r.width - 2 * s, r.height), label, sub, UiSkin.Deep(col), UiSkin.Dim);
                }
            }
            return Click(r, enabled);
        }

        /// <summary>
        /// 켜고 끄는 버튼(도전). 켜면 자줏빛 + 체크, 끄면 어두운 자줏빛 + 빈 네모. 윗줄 이름은 칸 너비 전체를 쓰고(긴 이름이 안 잘리게),
        /// 체크 네모는 아랫줄 값(+30%) 앞에 둔다.
        /// </summary>
        public static bool Toggle(Rect r, string label, string sub, bool on, bool enabled)
        {
            HudZones.CheckInside(r, label);
            if (Repaint)
            {
                float s = S;
                if (on) Bevel(r, UiSkin.RolePlum, UiSkin.RolePlumHi, UiSkin.RolePlumLo);
                else
                {
                    Hud.Fill(r, UiSkin.RolePlumHi);
                    Hud.Fill(new Rect(r.x + s, r.y + s, r.width - 2 * s, r.height - 2 * s), Hover(r, enabled) ? UiSkin.Lighten(UiSkin.RolePlumOff, 0.5f) : UiSkin.RolePlumOff);
                }
                float cy = Mathf.Round(r.center.y);
                VillageGui.Label(new Rect(r.x + s, cy - 14 * s, r.width - 2 * s, 14 * s), label, VillageGui.BodySize, TextAnchor.MiddleCenter, false, on ? UiSkin.TextOnDark : UiSkin.Text);
                float tw = VillageGui.TextWidth(sub);
                float w = 13 * s + tw;
                float bx = Mathf.Round(r.center.x - w / 2);
                var box = new Rect(bx, cy + 2 * s, 10 * s, 10 * s);
                Hud.Fill(box, UiSkin.Outline);
                Hud.Fill(new Rect(box.x + s, box.y + s, box.width - 2 * s, box.height - 2 * s), on ? UiSkin.Lighten(UiSkin.RolePlum, 0.15f) : UiSkin.RolePlumOff);
                if (on) Check(box.x + s, box.y + 2 * s, UiSkin.TextOnDark);
                VillageGui.Label(new Rect(box.xMax + 3 * s, cy, tw + 2 * s, 14 * s), sub, VillageGui.BodySize, TextAnchor.MiddleLeft, false,
                    on ? UiSkin.Lighten(UiSkin.RolePlumText, 0.45f) : UiSkin.RolePlum);
            }
            return Click(r, enabled);
        }

        /// <summary>
        /// 창에 하나뿐인 큰 실행 버튼(공연 시작·연습 시작): 둥근 모서리 주홍 + 금빛 테 + 아래 그림자(튀어나온 모양) + ▶ 표시.
        /// 다른 버튼과 색·모양이 모두 달라 한눈에 찾게 한다. 못 누르면 회색.
        /// </summary>
        public static bool Go(Rect r, string label, bool enabled)
        {
            HudZones.CheckInside(r, label);
            if (Repaint)
            {
                float s = S;
                bool hover = Hover(r, enabled);
                Color rim = enabled ? UiSkin.RoleGoRim : UiSkin.RoleLockText;
                Color fill = enabled ? (hover ? UiSkin.RoleGoHover : UiSkin.RoleGo) : UiSkin.RoleLock;
                Color hi = enabled ? UiSkin.RoleGoHi : UiSkin.RoleLock;
                Color lo = enabled ? UiSkin.RoleGoLo : UiSkin.RoleLockEdge;
                if (!UiSkin.Plank(r, s, enabled ? UiPart.ButtonGo : UiPart.ButtonLock))
                {
                    Hud.Fill(new Rect(r.x + 3 * s, r.yMax, r.width - 6 * s, 3 * s), UiSkin.RoleGoShadow);
                    // 모서리를 3칸 깎아 둥글게(네모 버튼과 모양이 다르게)
                    Hud.Fill(new Rect(r.x + 3 * s, r.y, r.width - 6 * s, r.height), UiSkin.Outline);
                    Hud.Fill(new Rect(r.x + 1 * s, r.y + 2 * s, r.width - 2 * s, r.height - 4 * s), UiSkin.Outline);
                    Hud.Fill(new Rect(r.x, r.y + 3 * s, r.width, r.height - 6 * s), UiSkin.Outline);
                    Hud.Fill(new Rect(r.x + 3 * s, r.y + s, r.width - 6 * s, r.height - 2 * s), rim);
                    Hud.Fill(new Rect(r.x + s, r.y + 3 * s, r.width - 2 * s, r.height - 6 * s), rim);
                    Hud.Fill(new Rect(r.x + 4 * s, r.y + 2 * s, r.width - 8 * s, r.height - 4 * s), fill);
                    Hud.Fill(new Rect(r.x + 2 * s, r.y + 4 * s, r.width - 4 * s, r.height - 8 * s), fill);
                    Hud.Fill(new Rect(r.x + 4 * s, r.y + 2 * s, r.width - 8 * s, 2 * s), hi);
                    Hud.Fill(new Rect(r.x + 4 * s, r.yMax - 4 * s, r.width - 8 * s, 2 * s), lo);
                }
                float tw = VillageGui.TextWidth(label) + 13 * s;
                float tx = Mathf.Round(r.center.x - tw / 2);
                float cy = Mathf.Round(r.center.y);
                Color tc = enabled ? UiSkin.TextOnDark : UiSkin.RoleLockText;
                for (int i = 0; i < 6; i++) Hud.Fill(new Rect(tx + i * s, cy - (6 - i) * s, s, (12 - 2 * i) * s), tc); // ▶
                VillageGui.Label(new Rect(tx + 12 * s, r.y, tw, r.height), label, VillageGui.BodySize, TextAnchor.MiddleLeft, true, tc);
            }
            return Click(r, enabled);
        }

        /// <summary>테두리만 있는 보조 버튼(미리 듣기·박자 맞추기). 앞에 작은 스피커 그림. 실행 버튼보다 덜 눈에 띄게.</summary>
        public static bool Outline(Rect r, string label, Color col, bool enabled)
        {
            HudZones.CheckInside(r, label);
            if (Repaint)
            {
                float s = S;
                Color c = enabled ? col : UiSkin.RoleLockText;
                Hud.Fill(r, c);
                Hud.Fill(new Rect(r.x + s, r.y + s, r.width - 2 * s, r.height - 2 * s), Hover(r, enabled) ? UiSkin.Soft(col) : UiSkin.NoteFill);
                float tw = VillageGui.TextWidth(label) + 12 * s;
                float tx = Mathf.Round(r.center.x - tw / 2);
                float cy = Mathf.Round(r.center.y);
                Hud.Fill(new Rect(tx, cy - 2 * s, 2 * s, 4 * s), c);
                Hud.Fill(new Rect(tx + 2 * s, cy - 3 * s, s, 6 * s), c);
                Hud.Fill(new Rect(tx + 3 * s, cy - 4 * s, s, 8 * s), c);
                Hud.Fill(new Rect(tx + 5 * s, cy - s, s, 2 * s), c);
                Hud.Fill(new Rect(tx + 7 * s, cy - 3 * s, s, 6 * s), c);
                VillageGui.Label(new Rect(tx + 12 * s, r.y, tw, r.height), label, VillageGui.BodySize, TextAnchor.MiddleLeft, false,
                    enabled ? UiSkin.Deep(col) : UiSkin.RoleLockText);
            }
            return Click(r, enabled);
        }

        /// <summary>켜고 끄기 스위치(꾸미기 탭 반주). 켜면 초록에 손잡이가 오른쪽. 오른쪽에 글.</summary>
        public static bool Switch(Rect r, bool on, string label, bool enabled)
        {
            HudZones.CheckInside(r, label);
            if (Repaint)
            {
                float s = S;
                var track = new Rect(r.x, Mathf.Round(r.center.y - 9 * s), 34 * s, 18 * s);
                Hud.Fill(track, UiSkin.Outline);
                Hud.Fill(new Rect(track.x + s, track.y + s, track.width - 2 * s, track.height - 2 * s), on ? UiSkin.RoleSwitchOn : UiSkin.RoleSwitchOff);
                Hud.Fill(new Rect(track.x + (on ? 17 : 2) * s, track.y + 2 * s, 14 * s, 14 * s), enabled ? UiSkin.TextOnDark : UiSkin.RoleLockText);
                VillageGui.Label(new Rect(track.xMax + 8 * s, r.y, r.xMax - track.xMax - 8 * s, r.height), label, VillageGui.BodySize, TextAnchor.MiddleLeft, false,
                    on ? UiSkin.Good : UiSkin.Dim);
            }
            return Click(r, enabled);
        }

        // ---------- 작은 표시 ----------

        /// <summary>색 이름표(파트·난이도·도전): 어두운 그 색 바탕 + 왼쪽 색 막대 + 밝은 그 색 글. 너비를 돌려준다.</summary>
        public static float Pill(float x, float y, string text, Color col)
        {
            float s = S;
            float w = PillWidth(text);
            if (Repaint)
            {
                Hud.Fill(new Rect(x, y, w, 13 * s), UiSkin.Soft(col));
                Hud.Fill(new Rect(x, y, 2 * s, 13 * s), col);
            }
            VillageGui.Label(new Rect(x + 5 * s, y, w - 5 * s, 13 * s), text, VillageGui.BodySize, TextAnchor.MiddleLeft, false, UiSkin.Deep(col));
            return w;
        }

        public static float PillWidth(string text) { return VillageGui.TextWidth(text) + 9 * S; }

        /// <summary>꽉 찬 표(무대·지금 켜짐 같은 상태 표). 밝은 바탕이면 어두운 글씨.</summary>
        public static void Badge(Rect r, string text, Color fill, Color ink)
        {
            if (Repaint) Hud.Fill(r, fill);
            VillageGui.Label(r, text, VillageGui.BodySize, TextAnchor.MiddleCenter, false, ink);
        }

        public static float BadgeWidth(string text) { return VillageGui.TextWidth(text) + 8 * S; }

        /// <summary>자물쇠 그림(6×7 논리 칸, k배). 글꼴에 없는 기호 대신 칸으로 그린다.</summary>
        public static void Lock(float x, float y, int k, Color c)
        {
            if (!Repaint) return;
            float u = S * k;
            Hud.Fill(new Rect(x + u, y, 4 * u, u), c);
            Hud.Fill(new Rect(x, y + u, u, 2 * u), c);
            Hud.Fill(new Rect(x + 5 * u, y + u, u, 2 * u), c);
            Hud.Fill(new Rect(x, y + 3 * u, 6 * u, 4 * u), c);
            Hud.Fill(new Rect(x + 2 * u, y + 4 * u, 2 * u, 2 * u), UiSkin.RoleLock);
        }

        // 체크 표 각 열의 높이(매 프레임 배열을 새로 만들지 않게 한 번만)
        private static readonly int[] CheckRows = { 3, 4, 5, 4, 3, 2, 1, 0 };

        /// <summary>체크 표(8×7 논리 칸).</summary>
        public static void Check(float x, float y, Color c)
        {
            if (!Repaint) return;
            float s = S;
            for (int i = 0; i < CheckRows.Length; i++) Hud.Fill(new Rect(x + i * s, y + CheckRows[i] * s, s, 2 * s), c);
        }
    }
}
