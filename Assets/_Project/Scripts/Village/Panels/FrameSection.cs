// 역할: 무대 창의 "테두리" 탭. 왼쪽에 노트 길에 둘러 본 모습, 오른쪽에 테두리 여섯 가지(이름 + 두름/가짐/값/여는 방법), 아래에 사기 단추.
// 붙이는 곳: 없음 (일반 C# 클래스). StagePanel이 테두리 탭에서 그린다.
// 왜: 테두리는 옷처럼 갈아입는 꾸미기다(공연창과 테이밍창이 같은 것을 두른다). 안 가진 것도 눌러서 먼저 둘러 보고, 가진 것은 바로 두른다(오두막 옷장과 같은 방식).
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class FrameSection
    {
        // 논리 픽셀 배치(내용 칸 너비 592 기준)
        private const float HelpH = 20, RowH = 35, RowGap = 4, ListW = 232, ButtonW = 150, ButtonH = 26;
        private const float BodyH = RhythmFrameRules.Count * RowH + (RhythmFrameRules.Count - 1) * RowGap;
        /// <summary>탭 내용 높이(논리 픽셀).</summary>
        public const float Height = 4 + HelpH + 4 + BodyH + 8 + ButtonH + 4;

        private readonly BandRoadArt road = new BandRoadArt();
        private readonly Texture2D[] notes = new Texture2D[4];
        // 미리 보기 노트: 칸, 진행(0 멀리 ~ 1 판정선)
        private static readonly Vector2[] PreviewNotes = { new Vector2(2, 0.2f), new Vector2(0, 0.42f), new Vector2(3, 0.6f), new Vector2(1, 0.78f) };
        private static readonly string[] PreviewKeys = { "S", "D", "F", "J" }; // 실제 키로 바꾼다(RefreshTexts)

        private int trying = -1; // 둘러 보는 테두리. -1이면 지금 두른 것
        private int stamp = int.MinValue;
        private string helpText, messageText, buyText, wearing, ownedText;
        private readonly string[] names = new string[RhythmFrameRules.Count], notesText = new string[RhythmFrameRules.Count], keyTexts = new string[4];
        private readonly bool[] owned = new bool[RhythmFrameRules.Count];
        private bool canBuy;

        public void Open()
        {
            trying = -1;
            stamp = int.MinValue;
        }

        public void Close()
        {
            trying = -1;
            road.Release();
            for (int i = 0; i < notes.Length; i++)
            {
                if (notes[i] != null) Object.Destroy(notes[i]);
                notes[i] = null;
            }
        }

        private void Rebuild(SaveData save)
        {
            int now = (save.Coins * 31 + (int)RhythmFrameRules.Worn(save)) * 31 + trying;
            for (int i = 0; i < RhythmFrameRules.Count; i++) now = now * 2 + (RhythmFrameRules.IsOwned(save, (RhythmFrame)i) ? 1 : 0);
            if (now == stamp) return;
            stamp = now;
            helpText = VillageText.Get("frame.help", "공연창과 테이밍창에 두르는 테두리예요. 노트와 판정은 그대로예요");
            wearing = VillageText.Get("frame.wearing", "두르는 중");
            ownedText = VillageText.Get("wardrobe.owned", "가짐");
            for (int i = 0; i < RhythmFrameRules.Count; i++)
            {
                var f = (RhythmFrame)i;
                names[i] = VillageText.Get(RhythmFrameRules.NameKey(f), f.ToString());
                owned[i] = RhythmFrameRules.IsOwned(save, f);
                notesText[i] = RhythmFrameRules.Worn(save) == f ? wearing
                    : owned[i] ? ownedText
                    : RhythmFrameRules.SourceOf(f) == FrameSource.Shop ? RhythmFrameRules.PriceOf(f).ToString()
                    : VillageText.Get(RhythmFrameRules.QuestKey(f), "퀘스트");
            }
            for (int i = 0; i < keyTexts.Length; i++) keyTexts[i] = CalmHud.RhythmKeyLabel(i) ?? PreviewKeys[i];
            canBuy = false;
            buyText = null;
            if (trying < 0) messageText = VillageText.Get("frame.msg.pick", "눌러서 둘러 봐요. 가진 테두리는 바로 바뀌어요");
            else
            {
                var f = (RhythmFrame)trying;
                if (RhythmFrameRules.SourceOf(f) == FrameSource.Quest) messageText = VillageText.Get("frame.msg.quest", "둘러 보는 중이에요. 퀘스트를 마치면 받아요");
                else
                {
                    canBuy = RhythmFrameRules.CanBuy(save, f);
                    buyText = VillageText.Format("frame.buy", "{0}멜로 사기", RhythmFrameRules.PriceOf(f));
                    messageText = canBuy ? VillageText.Get("frame.msg.try", "둘러 보는 중이에요. 마음에 들면 사요") : VillageText.Get("frame.msg.short", "멜이 모자라요");
                }
            }
        }

        public void Draw(Rect r, VillageContext ctx)
        {
            var save = ctx.Save;
            Rebuild(save);
            float s = VillageGui.S, x = r.x + 4 * s, w = r.width - 8 * s, y = r.y + 4 * s;
            VillageGui.Label(new Rect(x, y, w, HelpH * s), helpText, VillageGui.BodySize, TextAnchor.MiddleLeft, false, VillageGui.Dim);
            y += (HelpH + 4) * s;

            // 왼쪽: 16:9 미리 보기를 칸 가운데에
            float lw = w - (ListW + 8) * s;
            var card = new Rect(x, y, lw, BodyH * s);
            VillageGui.Card(card);
            float pw = Mathf.Min(card.width - 12 * s, (card.height - 12 * s) * 16f / 9f), ph = pw * 9 / 16;
            DrawPreview(new Rect(Mathf.Round(card.center.x - pw / 2), Mathf.Round(card.center.y - ph / 2), Mathf.Round(pw), Mathf.Round(ph)), RhythmSkin.Of(trying >= 0 ? (RhythmFrame)trying : RhythmFrameRules.Worn(save)));

            // 오른쪽: 여섯 줄
            float lx = card.xMax + 8 * s;
            for (int i = 0; i < RhythmFrameRules.Order.Length; i++)
            {
                var row = new Rect(lx, y + i * (RowH + RowGap) * s, ListW * s, RowH * s);
                if (DrawRow(row, save, RhythmFrameRules.Order[i], s)) Pick(ctx, RhythmFrameRules.Order[i]);
            }
            y += (BodyH + 8) * s;

            var btn = new Rect(x + w - ButtonW * s, y, ButtonW * s, ButtonH * s);
            VillageGui.Label(new Rect(x + 2 * s, y, w - (ButtonW + 10) * s, ButtonH * s), messageText, VillageGui.BodySize, TextAnchor.MiddleLeft, false, buyText != null && !canBuy ? VillageGui.Short : VillageGui.Dim);
            if (buyText != null && VillageGui.Button(btn, buyText, canBuy, false, VillageGui.CoinIcon)) Buy(ctx);
        }

        private bool DrawRow(Rect row, SaveData save, RhythmFrame f, float s)
        {
            int i = (int)f;
            bool shown = trying >= 0 ? trying == i : RhythmFrameRules.Worn(save) == f;
            VillageGui.Card(row, shown);
            // 색 견본: 바닥색 칸에 난간색 테, 가운데 보석색
            var skin = RhythmSkin.Of(f);
            var sw = new Rect(row.x + 7 * s, row.y + 8 * s, 26 * s, 19 * s);
            UiSkin.Round(sw, 4 * s, skin.Line);
            UiSkin.Round(new Rect(sw.x + 2 * s, sw.y + 2 * s, sw.width - 4 * s, sw.height - 4 * s), 3 * s, skin.KeyFill);
            UiSkin.Round(new Rect(sw.center.x - 4 * s, sw.center.y - 4 * s, 8 * s, 8 * s), 4 * s, skin.Gem);
            float tx = sw.xMax + 8 * s, tw = row.xMax - tx - 6 * s;
            VillageGui.Label(new Rect(tx, row.y + 2 * s, tw, 16 * s), names[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            var note = new Rect(tx, row.y + 17 * s, tw, 16 * s);
            if (!owned[i] && RhythmFrameRules.SourceOf(f) == FrameSource.Shop) VillageGui.Chip(tx, note, VillageGui.CoinIcon, notesText[i], save.Coins >= RhythmFrameRules.PriceOf(f));
            else VillageGui.Label(note, notesText[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, RhythmFrameRules.Worn(save) == f ? VillageGui.Good : VillageGui.Dim);
            return GUI.Button(row, GUIContent.none, GUIStyle.none);
        }

        private void Pick(VillageContext ctx, RhythmFrame f)
        {
            AudioService.PlaySfx(SoundKeys.UiTab);
            stamp = int.MinValue;
            if (!RhythmFrameRules.IsOwned(ctx.Save, f)) { trying = (int)f; return; } // 안 가진 것은 둘러 보기만
            trying = -1;
            if (RhythmFrameRules.Worn(ctx.Save) != f && RhythmFrameRules.Wear(ctx.Save, f)) ctx.Commit();
        }

        private void Buy(VillageContext ctx)
        {
            var f = (RhythmFrame)trying;
            if (!RhythmFrameRules.Buy(ctx.Save, f)) return;
            AudioService.PlaySfx(SoundKeys.Coin);
            ctx.Toast(VillageText.Format("frame.toast.bought", "새 테두리를 둘렀어요: {0} (-{1}멜)", names[(int)f], RhythmFrameRules.PriceOf(f)));
            trying = -1;
            stamp = int.MinValue;
            ctx.Commit();
        }

        /// <summary>공연창을 작게 줄인 모습. 실제 공연창과 같은 그림(BandRoadArt·RhythmSkin)을 써서 산 뒤에 다르게 보이지 않는다.</summary>
        private void DrawPreview(Rect r, RhythmSkin skin)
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
                float cw = RhythmRoad.CrownHalf * 2 * u, ch = cw * crown.height / crown.width, bottom = r.y + RhythmRoad.CrownBottom * u;
                RhythmPaint.Glow(cx, bottom - ch * (1 - skin.GemY), 200 * u, skin.Gem, 0.4f);
                RhythmPaint.Tex(new Rect(cx - cw / 2, bottom - ch, cw, ch), crown, Color.white);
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
