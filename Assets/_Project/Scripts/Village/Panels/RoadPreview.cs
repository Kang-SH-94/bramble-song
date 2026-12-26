// 역할: 무대 창 "테두리·이펙트" 탭의 미리 보기. 공연창을 작게 줄인 모습을 그린다.
// 붙이는 곳: 없음 (일반 C# 클래스). FrameSection(테두리)과 BurstSection(이펙트)이 같이 쓴다.
// 성능: 그리기는 Repaint 때만. 길과 노트 그림은 한 번 만들어 두고, 창을 닫으면 Release로 지운다.
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class RoadPreview
    {
        private readonly BandRoadArt road = new BandRoadArt();
        private readonly Texture2D[] notes = new Texture2D[4];
        // 미리 보기 노트: 길, 진행(0 멀리 ~ 1 판정선)
        private static readonly Vector2[] PreviewNotes = { new Vector2(2, 0.2f), new Vector2(0, 0.42f), new Vector2(3, 0.6f), new Vector2(1, 0.78f) };
        private static readonly string[] PreviewKeys = { "S", "D", "F", "J" }; // 실제 키로 바꾼다(RefreshKeys)
        private readonly string[] keyTexts = new string[4];

        public void RefreshKeys()
        {
            for (int i = 0; i < keyTexts.Length; i++) keyTexts[i] = CalmHud.RhythmKeyLabel(i) ?? PreviewKeys[i];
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

        /// <summary>공연창을 작게 줄인 모습. 실제 공연창과 같은 그림(BandRoadArt·RhythmSkin)을 써서 산 뒤에 다르게 보이지 않는다.</summary>
        public void Draw(Rect r, RhythmSkin skin)
        {
            if (Event.current.type != EventType.Repaint) return;
            const int keys = 4;
            float u = r.height / RhythmRoad.DesignHeight, cx = r.center.x;
            Hud.Fill(r, UiSkin.StageBack);
            PictureCache.DrawCover(r, PictureCache.Get(BandSceneRules.FileOf(BandScene.StarHill, false)), new Color(0.72f, 0.72f, 0.78f, 1));
            road.Build(skin, keys, u, true);
            for (int side = 0; side < 2; side++) BandRoadArt.Draw(road.Road, cx, r.y, u, side == 0, RhythmRoad.TopY, RhythmRoad.DesignHeight, Color.white);
            var crown = PictureCache.Get(skin.CrownPath);
            if (crown != null)
            {
                var at = skin.CrownRect(crown, cx, r.y, u, 1);
                RhythmPaint.Glow(cx, at.y + at.height * skin.GemY, 200 * u, skin.Gem, 0.4f);
                RhythmPaint.Tex(at, crown, Color.white);
            }
            float noteW = RhythmRoad.LaneWidth(keys) * RhythmRoad.NoteFill;
            var style = Hud.Style(11, TextAnchor.MiddleCenter, true);
            float keyScale = RhythmRoad.ScaleAtY(RhythmRoad.KeyY);
            for (int lane = 0; lane < keys; lane++)
            {
                float x = cx + RhythmRoad.LaneOffset(keys, lane) * u;
                UiSkin.RoundLine(new Rect(x - noteW / 2 * u, r.y + (RhythmRoad.JudgeY - 20) * u, noteW * u, 41 * u), 17 * u, Mathf.Max(1, 3 * u), RhythmSkin.LaneColors[lane]);
                float kx = cx + RhythmRoad.LaneOffset(keys, lane) * keyScale * u;
                var key = new Rect(kx - 48 * u, r.y + (RhythmRoad.KeyY - 36) * u, 96 * u, 76 * u); // 줄인 그림이라 글자가 들어가게 실제보다 조금 크게
                UiSkin.Round(key, 9 * u, skin.KeyFill);
                UiSkin.RoundLine(key, 9 * u, Mathf.Max(1, 3 * u), skin.Line);
                HudZones.BeginAllowEdge();
                UiSkin.Label(new Rect(key.center.x - 20 * VillageGui.S, key.center.y - 8 * VillageGui.S, 40 * VillageGui.S, 16 * VillageGui.S), keyTexts[lane], style, skin.KeyInk);
                HudZones.EndAllowEdge();
            }
            for (int i = 0; i < PreviewNotes.Length; i++)
            {
                int lane = (int)PreviewNotes[i].x;
                if (notes[lane] == null) notes[lane] = RhythmPaint.MakeNote(RhythmSkin.LaneColors[lane]);
                float k = RhythmRoad.Scale(PreviewNotes[i].y), ny = r.y + RhythmRoad.YAt(PreviewNotes[i].y) * u, nw = noteW * k * u, nh = RhythmRoad.NoteHeight * k * u;
                RhythmPaint.Tex(new Rect(cx + RhythmRoad.LaneOffset(keys, lane) * k * u - nw / 2, ny - nh / 2, nw, nh), notes[lane], Color.white);
            }
            VillageGui.Outline(r, UiSkin.Outline);
        }
    }
}
