// 역할: 옵션 "조작" 탭의 그림판. 왼쪽 노트 길 그림에서 줄을 눌러 그 줄의 키를 바꾸고, 오른쪽에서 나머지 키를 바꾼다.
// 붙이는 곳: 없음 (보통 C# 클래스). OptionsScreen이 하나 들고 조작 탭에서만 부른다. 창을 닫을 때 Release를 부른다.
// 왜 공연 그림을 그대로 쓰나: 길·노트 색·키 판이 공연창과 같아야 "저 줄의 키"라고 바로 알아본다(BandRoadArt·RhythmSkin 같이 씀).
// 성능: 길과 노트 그림은 키 수·창 크기가 바뀔 때만 만든다. 글자는 Refresh 때만 만든다.
using System.Collections.Generic;
using BrambleSong.Controls;
using BrambleSong.Localization;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.UI
{
    public sealed class KeyOptionsBoard
    {
        private const int GroupWalk = 0, GroupHabitat = 1, GroupOpen = 2;
        private static readonly string[] groupKeys = { "options.keys.group_walk", "options.keys.group_habitat", "options.keys.group_open" };
        private static readonly int[] counts = { 4, 6, 8 };
        private static readonly string[] fallbackCounts = { "4", "6", "8" };
        // 길에 떠 있는 보기 노트가 놓이는 진행(0 멀리 ~ 1 판정선). 줄마다 하나씩, 이웃끼리 높이가 달라 계단처럼 보이지 않게 섞는다.
        private static readonly float[] noteAt = { 0.62f, 0.8f, 0.5f, 0.72f, 0.56f, 0.84f, 0.44f, 0.7f };

        private readonly List<RebindSlot> rowSlots = new List<RebindSlot>();
        private readonly List<int> rowGroups = new List<int>();
        private readonly RebindSlot[] noteSlots = new RebindSlot[GameInput.RhythmKeyTotal];
        private readonly List<string> rowLabels = new List<string>(), rowKeys = new List<string>();
        private readonly string[] noteKeys = new string[GameInput.RhythmKeyTotal], countTexts = new string[3], groupTexts = new string[3];
        private readonly BandRoadArt road = new BandRoadArt();
        private readonly Texture2D[] notes = new Texture2D[4];
        private string title, resetText, waitText;
        private KeyOptionsLayout layout;
        private UiRect builtFor;
        private int keyCount = 4, builtKeys;

        public KeyOptionsBoard()
        {
            // 묶음 차례대로 모은다. RebindSlots 순서(저장·겹침 검사)는 건드리지 않는다.
            for (int g = GroupWalk; g <= GroupOpen; g++)
                foreach (var slot in GameInput.RebindSlots)
                    if (System.Array.IndexOf(GameInput.Rhythm, slot.Action) < 0 && GroupOf(slot) == g) { rowSlots.Add(slot); rowGroups.Add(g); }
            rowGroups.Add(GroupOpen); // 맨 끝 칸 = 키 설정 되돌리기
            foreach (var slot in GameInput.RebindSlots)
            {
                int n = System.Array.IndexOf(GameInput.Rhythm, slot.Action);
                if (n >= 0) noteSlots[n] = slot;
            }
        }

        private static int GroupOf(RebindSlot slot)
        {
            var a = slot.Action;
            if (a == GameInput.Move || a == GameInput.Sneak) return GroupWalk;
            if (a == GameInput.Interact || a == GameInput.Instrument || a == GameInput.Cheer || a == GameInput.CallSong || a == GameInput.SwitchInstrument
                || System.Array.IndexOf(GameInput.Play, a) >= 0) return GroupHabitat;
            return GroupOpen;
        }

        /// <summary>창 크기나 키 수가 바뀌었을 때만 자리를 다시 잡는다.</summary>
        public void Place(UiRect rows)
        {
            if (layout != null && builtKeys == keyCount && rows.X == builtFor.X && rows.Y == builtFor.Y && rows.W == builtFor.W && rows.H == builtFor.H) return;
            builtFor = rows;
            builtKeys = keyCount;
            layout = KeyOptionsLayout.Build(rows, keyCount, rowGroups, GroupOpen);
        }

        public int ItemCount { get { return 1 + keyCount + rowGroups.Count; } }
        public UiRect ItemRect(int i) { return layout.Items[i].Rect; }
        public int Next(int from, int dx, int dy) { return layout.Next(from, dx, dy); }

        public bool IsKeyCount(int i) { return i == 0; }
        public bool IsNote(int i) { return i > 0 && i <= keyCount; }
        public bool IsReset(int i) { return i == ItemCount - 1; }

        /// <summary>그 칸이 바꾸는 키. 키 수 단추와 되돌리기 칸은 null.</summary>
        public RebindSlot SlotOf(int i)
        {
            if (IsKeyCount(i) || IsReset(i)) return null;
            return IsNote(i) ? noteSlots[GestureCalmHud.ColumnsFor(keyCount)[i - 1]] : rowSlots[i - 1 - keyCount];
        }

        /// <summary>그림에 보여 줄 키 수를 옮긴다. 공연의 키 수(무대에서 고름)는 바뀌지 않는다.</summary>
        public void StepKeyCount(int d) { keyCount = counts[Mathf.Clamp(System.Array.IndexOf(counts, keyCount) + d, 0, counts.Length - 1)]; }

        /// <summary>키 수 단추를 눌렀으면 그 키 수로 바꾸고 true.</summary>
        public bool ClickKeyCount(Vector2 at)
        {
            for (int i = 0; i < counts.Length; i++)
                if (layout.CountButton(i).Contains(at.x, at.y)) { keyCount = counts[i]; return true; }
            return false;
        }

        public void Refresh()
        {
            title = Loc.Get("options.keys.notes");
            resetText = Loc.Get("options.keys.reset");
            waitText = Loc.Get("options.keys.rebind_prompt");
            for (int i = 0; i < counts.Length; i++) countTexts[i] = Loc.Format("options.keys.count", fallbackCounts[i]);
            for (int i = 0; i < groupKeys.Length; i++) groupTexts[i] = Loc.Get(groupKeys[i]);
            for (int i = 0; i < noteSlots.Length; i++) noteKeys[i] = noteSlots[i] != null ? KeyNames.Short(noteSlots[i].EffectivePath) : string.Empty;
            rowLabels.Clear();
            rowKeys.Clear();
            foreach (var slot in rowSlots)
            {
                rowLabels.Add(Loc.Get(slot.LabelKey));
                rowKeys.Add(KeyNames.Short(slot.EffectivePath));
            }
        }

        public void Release()
        {
            road.Release();
            for (int i = 0; i < notes.Length; i++)
            {
                if (notes[i] != null) Object.Destroy(notes[i]);
                notes[i] = null;
            }
        }

        public void Draw(int selected, bool waiting)
        {
            float s = MenuDraw.Scale;
            var left = MenuDraw.Style(1, TextAnchor.MiddleLeft);
            var middle = MenuDraw.Style(1, TextAnchor.MiddleCenter);
            MenuDraw.Text(layout.CountTitle, title, left, MenuDraw.AccentText);
            for (int i = 0; i < counts.Length; i++)
            {
                var b = layout.CountButton(i);
                bool on = counts[i] == keyCount;
                UiSkin.Round(MenuDraw.ToScreen(b), 5 * s, on ? UiSkin.RoleGold : UiSkin.RoleWood);
                UiSkin.RoundLine(MenuDraw.ToScreen(b), 5 * s, Mathf.Max(1, s), selected == 0 && on ? UiSkin.Accent : on ? UiSkin.RoleGoldLo : UiSkin.RoleWoodLo);
                MenuDraw.Text(b, countTexts[i], middle, UiSkin.RoleGoldInk);
            }
            DrawRoad(selected, waiting, s);

            foreach (var h in layout.Headings)
            {
                MenuDraw.Text(new UiRect(h.Rect.X + 4, h.Rect.Y, h.Rect.W - 4, h.Rect.H), groupTexts[h.Group], left, MenuDraw.AccentText);
                MenuDraw.Fill(new UiRect(h.Rect.X, h.Rect.Bottom, h.Rect.W, 1), UiSkin.Accent);
            }
            for (int i = 1 + keyCount; i < layout.Items.Count; i++)
            {
                var it = layout.Items[i];
                var row = it.Rect;
                bool on = i == selected;
                if (on) UiSkin.SelectBar(MenuDraw.ToScreen(row), s);
                else MenuDraw.Fill(new UiRect(row.X + 4, row.Bottom + 1, row.W - 8, 1), UiSkin.Line);
                bool reset = IsReset(i);
                MenuDraw.Text(new UiRect(row.X + 10, row.Y, row.W - 12 - (reset ? 0 : KeyOptionsLayout.CapWidth + 4), row.H), reset ? resetText : rowLabels[it.Index], left, MenuDraw.TextColor);
                if (reset) continue;
                var cap = new UiRect(row.Right - KeyOptionsLayout.CapWidth - 2, row.Y + 1, KeyOptionsLayout.CapWidth, row.H - 3);
                if (waiting && on) MenuDraw.Fill(cap, MenuDraw.HoverColor);
                else UiSkin.KeyFaceRect(MenuDraw.ToScreen(cap), s, false);
                MenuDraw.Text(cap, waiting && on ? "…" : rowKeys[it.Index], middle, waiting && on ? MenuDraw.AccentText : MenuDraw.KeyCapText);
            }
        }

        private void DrawRoad(int selected, bool waiting, float s)
        {
            if (Event.current.type != EventType.Repaint) return;
            var r = MenuDraw.ToScreen(layout.Picture);
            var root = GameRoot.Instance;
            var skin = RhythmSkin.Of(root != null && root.Save != null ? RhythmFrameRules.Worn(root.Save) : RhythmFrameRules.Default);
            int lanes = keyCount, picked = IsNote(selected) ? selected - 1 : -1;
            float u = layout.RoadScale * s, cx = r.center.x, top = r.yMax - RhythmRoad.DesignHeight * u;
            Hud.Fill(r, UiSkin.StageBack);
            PictureCache.DrawCover(r, PictureCache.Get(BandSceneRules.FileOf(BandScene.StarHill, false)), new Color(0.6f, 0.6f, 0.68f, 1));
            road.Build(skin, lanes, u, false);
            for (int side = 0; side < 2; side++) BandRoadArt.Draw(road.Road, cx, top, u, side == 0, RhythmRoad.TopY, RhythmRoad.DesignHeight, Color.white);

            float noteW = RhythmRoad.LaneWidth(lanes) * RhythmRoad.NoteFill;
            for (int lane = 0; lane < lanes; lane++)
            {
                int color = BandLaneLayout.ColorIndex(lanes, lane);
                var tint = RhythmSkin.LaneColors[color];
                bool on = lane == picked;
                float fade = waiting && picked >= 0 && !on ? 0.35f : 1f; // 키를 기다리는 동안 바꾸는 줄만 또렷하게
                int half = lanes / 2, fromCenter = lane < half ? half - 1 - lane : lane - half;
                if (on)
                {
                    BandRoadArt.Draw(road.Ribbons[fromCenter], cx, top, u, lane < half, RhythmRoad.TopY, RhythmRoad.JudgeY, new Color(tint.r, tint.g, tint.b, 0.4f));
                    BandRoadArt.Draw(road.PressGlows[fromCenter], cx, top, u, lane < half, RhythmRoad.TopY, RhythmRoad.JudgeY, new Color(tint.r, tint.g, tint.b, 0.8f));
                }
                if (notes[color] == null) notes[color] = RhythmPaint.MakeNote(tint);
                float k = RhythmRoad.Scale(noteAt[lane]), nw = noteW * k * u, nh = RhythmRoad.NoteHeight * k * u;
                RhythmPaint.Tex(new Rect(cx + RhythmRoad.LaneOffset(lanes, lane) * k * u - nw / 2, top + RhythmRoad.YAt(noteAt[lane]) * u - nh / 2, nw, nh), notes[color], new Color(1, 1, 1, fade));
                float x = cx + RhythmRoad.LaneOffset(lanes, lane) * u;
                UiSkin.RoundLine(new Rect(x - noteW / 2 * u, top + (RhythmRoad.JudgeY - 20) * u, noteW * u, 41 * u), 17 * u, Mathf.Max(1, 3 * u), new Color(tint.r, tint.g, tint.b, fade));
            }
            var crown = PictureCache.Get(skin.CrownPath);
            if (crown != null)
            {
                var at = skin.CrownRect(crown, cx, top, u, 1);
                RhythmPaint.Tex(new Rect(at.x, at.y, at.width, at.height), crown, Color.white);
            }
            var middle = MenuDraw.Style(1, TextAnchor.MiddleCenter);
            for (int lane = 0; lane < lanes; lane++)
            {
                var tint = RhythmSkin.LaneColors[BandLaneLayout.ColorIndex(lanes, lane)];
                bool on = lane == picked;
                var cap = layout.LaneCap(lanes, lane);
                var c = MenuDraw.ToScreen(cap);
                UiSkin.Round(c, 4 * s, on ? UiSkin.RoleGold : skin.KeyFill);
                UiSkin.RoundLine(c, 4 * s, Mathf.Max(1, (on ? 2 : 1) * s), on ? UiSkin.RoleGoldHi : skin.Line);
                UiSkin.Round(new Rect(c.x + c.width * 0.24f, c.yMax - 5 * s, c.width * 0.52f, 2 * s), s, tint);
                string text = on && waiting ? "…" : noteKeys[GestureCalmHud.ColumnsFor(lanes)[lane]];
                GladeGui.Fit(new UiRect(cap.X, cap.Y - 1, cap.W, cap.H - 2), text, on ? UiSkin.RoleGoldInk : skin.KeyInk); // 8키 판은 좁아 "Space" 같은 긴 이름만 조금 작게
            }
            if (waiting && picked >= 0)
            {
                var b = new UiRect(layout.Picture.X + 40, layout.Picture.Y + 128, layout.Picture.W - 80, 26);
                UiSkin.NoticeBubble(MenuDraw.ToScreen(b), s, UiSkin.NoticeEdge);
                MenuDraw.Text(b, waitText, middle, UiSkin.NoticeText);
            }
            UiSkin.RoundLine(r, 0, Mathf.Max(1, s), UiSkin.Outline);
        }
    }
}
