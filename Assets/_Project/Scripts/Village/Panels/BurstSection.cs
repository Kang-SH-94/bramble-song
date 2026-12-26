// 역할: 무대 창 "테두리·이펙트" 탭의 노트 이펙트 칸. 왼쪽에 이펙트가 솟는 미리 보기, 오른쪽에 일곱 가지(이름 + 쓰는 중/가짐/값/여는 방법), 아래에 사기 단추.
// 붙이는 곳: 없음 (일반 C# 클래스). LookSection이 그린다.
// 왜: 테두리처럼 고른다. 안 가진 것도 눌러서 먼저 보고, 가진 것은 바로 바뀐다(FrameSection과 같은 방식).
// 성능: 미리 보기 조각은 정한 수만 돌려 쓰고(RhythmBits), 창이 열린 동안 Repaint 때만 움직인다.
using BrambleSong.Audio;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class BurstSection
    {
        // 논리 픽셀 배치(내용 칸 너비 592 기준)
        private const float HelpH = 20, RowH = 31, RowGap = 2, ListW = 252, ButtonW = 150, ButtonH = 26;
        private const float BodyH = RhythmBurstRules.Count * RowH + (RhythmBurstRules.Count - 1) * RowGap;
        /// <summary>탭 내용 높이(논리 픽셀). 위 단추 줄까지 더해 330을 넘기지 않는다: 가장 낮은 화면에서도 굴리지 않고 일곱 줄이 다 보이게.</summary>
        public const float Height = 4 + HelpH + 4 + BodyH + 8 + ButtonH + 4;

        private readonly RoadPreview preview = new RoadPreview();

        // 미리 보기: 짧은 노트 셋을 치고, 긴 노트를 하나 끝까지 누르는 짧은 장면을 되풀이한다(초).
        private const float LoopSeconds = 2.9f, HitGap = 0.4f, HoldFrom = 1.3f, HoldTo = 2.1f;
        private readonly RhythmBits bits = new RhythmBits();
        private readonly Texture2D[] pictures = new Texture2D[5];
        private readonly RhythmBurstPictures[] painted = new RhythmBurstPictures[RhythmBurstRules.Count];
        private const int StarBit = 4;
        private const string StarPath = "RhythmFx/star4";
        private float clock, lastTime;

        private int trying = -1; // 미리 보는 이펙트. -1이면 지금 쓰는 것
        private int stamp = int.MinValue;
        private string helpText, messageText, buyText, wearing, ownedText;
        private readonly string[] names = new string[RhythmBurstRules.Count], notesText = new string[RhythmBurstRules.Count];
        private readonly bool[] owned = new bool[RhythmBurstRules.Count];
        private bool canBuy;

        public void Open()
        {
            trying = -1;
            stamp = int.MinValue;
            clock = 0;
            lastTime = Time.unscaledTime;
            bits.Clear();
        }

        public void Close()
        {
            trying = -1;
            preview.Release();
            for (int i = 0; i < painted.Length; i++) if (painted[i] != null) painted[i].Release();
        }

        private void Rebuild(SaveData save)
        {
            int now = (save.Coins * 31 + (int)RhythmBurstRules.Worn(save)) * 31 + trying;
            for (int i = 0; i < RhythmBurstRules.Count; i++) now = now * 2 + (RhythmBurstRules.IsOwned(save, (RhythmBurst)i) ? 1 : 0);
            if (now == stamp) return;
            stamp = now;
            helpText = VillageText.Get("burst.help", "공연에서 노트를 치면 솟는 이펙트예요. 노트와 판정은 그대로예요");
            wearing = VillageText.Get("burst.wearing", "쓰는 중");
            ownedText = VillageText.Get("wardrobe.owned", "가짐");
            for (int i = 0; i < RhythmBurstRules.Count; i++)
            {
                var f = (RhythmBurst)i;
                names[i] = VillageText.Get(RhythmBurstRules.NameKey(f), f.ToString());
                owned[i] = RhythmBurstRules.IsOwned(save, f);
                notesText[i] = RhythmBurstRules.Worn(save) == f ? wearing
                    : owned[i] ? ownedText
                    : RhythmBurstRules.SourceOf(f) == FrameSource.Shop ? RhythmBurstRules.PriceOf(f).ToString()
                    : VillageText.Get(RhythmBurstRules.QuestKey(f), "퀘스트");
            }
            preview.RefreshKeys();
            canBuy = false;
            buyText = null;
            if (trying < 0) messageText = VillageText.Get("burst.msg.pick", "눌러서 미리 봐요. 가진 이펙트는 바로 바뀌어요");
            else
            {
                var f = (RhythmBurst)trying;
                if (RhythmBurstRules.SourceOf(f) == FrameSource.Quest) messageText = VillageText.Get("burst.msg.quest", "미리 보는 중이에요. 퀘스트를 마치면 받아요");
                else
                {
                    canBuy = RhythmBurstRules.CanBuy(save, f);
                    buyText = VillageText.Format("frame.buy", "{0}멜로 사기", RhythmBurstRules.PriceOf(f));
                    messageText = canBuy ? VillageText.Get("burst.msg.try", "미리 보는 중이에요. 마음에 들면 사요") : VillageText.Get("frame.msg.short", "멜이 모자라요");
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
            var shot = new Rect(Mathf.Round(card.center.x - pw / 2), Mathf.Round(card.center.y - ph / 2), Mathf.Round(pw), Mathf.Round(ph));
            preview.Draw(shot, RhythmSkin.Of(RhythmFrameRules.Worn(save))); // 지금 두른 테두리 위에서 본다
            if (Event.current.type == EventType.Repaint) Play(shot, trying >= 0 ? (RhythmBurst)trying : RhythmBurstRules.Worn(save));

            // 오른쪽: 일곱 줄
            float lx = card.xMax + 8 * s;
            for (int i = 0; i < RhythmBurstRules.Order.Length; i++)
            {
                var row = new Rect(lx, y + i * (RowH + RowGap) * s, ListW * s, RowH * s);
                if (DrawRow(row, save, RhythmBurstRules.Order[i], s)) Pick(ctx, RhythmBurstRules.Order[i]);
            }
            y += (BodyH + 8) * s;

            var btn = new Rect(x + w - ButtonW * s, y, ButtonW * s, ButtonH * s);
            VillageGui.Label(new Rect(x + 2 * s, y, w - (ButtonW + 10) * s, ButtonH * s), messageText, VillageGui.BodySize, TextAnchor.MiddleLeft, false, buyText != null && !canBuy ? VillageGui.Short : VillageGui.Dim);
            if (buyText != null && VillageGui.Button(btn, buyText, canBuy, false, VillageGui.CoinIcon)) Buy(ctx);
        }

        private bool DrawRow(Rect row, SaveData save, RhythmBurst f, float s)
        {
            int i = (int)f;
            bool shown = trying >= 0 ? trying == i : RhythmBurstRules.Worn(save) == f;
            VillageGui.Card(row, shown);
            // 견본: 밝은 조각도 보이게 어두운 칸 위에
            var sw = new Rect(row.x + 7 * s, row.y + 3 * s, 25 * s, 25 * s);
            UiSkin.Round(sw, 4 * s, UiSkin.StageBack);
            var icon = PicturesOf(f)[0];
            if (icon != null && Event.current.type == EventType.Repaint)
            {
                float iw = 20 * s, ih = iw * icon.height / icon.width;
                RhythmPaint.Tex(new Rect(sw.center.x - iw / 2, sw.center.y - ih / 2, iw, ih), icon, Color.white);
            }
            float tx = sw.xMax + 8 * s, tw = row.xMax - tx - 6 * s;
            VillageGui.Label(new Rect(tx, row.y, tw, 16 * s), names[i], VillageGui.BodySize, TextAnchor.MiddleLeft, true);
            var note = new Rect(tx, row.y + 14 * s, tw, 16 * s);
            if (!owned[i] && RhythmBurstRules.SourceOf(f) == FrameSource.Shop) VillageGui.Chip(tx, note, VillageGui.CoinIcon, notesText[i], save.Coins >= RhythmBurstRules.PriceOf(f));
            else VillageGui.Label(note, notesText[i], VillageGui.BodySize, TextAnchor.MiddleLeft, false, RhythmBurstRules.Worn(save) == f ? VillageGui.Good : VillageGui.Dim);
            return GUI.Button(row, GUIContent.none, GUIStyle.none);
        }

        private void Pick(VillageContext ctx, RhythmBurst f)
        {
            AudioService.PlaySfx(SoundKeys.UiTab);
            stamp = int.MinValue;
            clock = 0; // 누르면 바로 처음부터 보여 준다
            bits.Clear();
            if (!RhythmBurstRules.IsOwned(ctx.Save, f)) { trying = (int)f; return; } // 안 가진 것은 미리 보기만
            trying = -1;
            if (RhythmBurstRules.Worn(ctx.Save) != f && RhythmBurstRules.Wear(ctx.Save, f)) ctx.Commit();
        }

        private void Buy(VillageContext ctx)
        {
            var f = (RhythmBurst)trying;
            if (!RhythmBurstRules.Buy(ctx.Save, f)) return;
            AudioService.PlaySfx(SoundKeys.Coin);
            ctx.Toast(VillageText.Format("burst.toast.bought", "새 이펙트로 바꿨어요: {0} (-{1}멜)", names[(int)f], RhythmBurstRules.PriceOf(f)));
            trying = -1;
            stamp = int.MinValue;
            ctx.Commit();
        }

        /// <summary>그 이펙트의 그림 넷. 처음 볼 때 한 번 만들고 창을 닫으면 지운다.</summary>
        private RhythmBurstPictures PicturesOf(RhythmBurst b)
        {
            var p = painted[(int)b] ?? (painted[(int)b] = new RhythmBurstPictures());
            p.Build(b);
            return p;
        }

        /// <summary>공연창과 같은 세기로 조각을 뿜는다(BandSceneHud.Step의 숫자).</summary>
        private void Play(Rect r, RhythmBurst burst)
        {
            const int keys = 4;
            float now = Time.unscaledTime, dt = Mathf.Clamp(now - lastTime, 0f, 0.05f), before = clock;
            lastTime = now;
            clock += dt;
            var look = RhythmBurstLook.Of(burst);
            bits.SetLook(look);
            for (int i = 0; i < RhythmBurstPictures.Count; i++) pictures[i] = PicturesOf(burst)[i];
            pictures[StarBit] = PictureCache.Get(StarPath);
            for (int lane = 0; lane < 3; lane++)
            {
                float at = 0.15f + lane * HitGap;
                if (before < at && clock >= at) Burst(burst, keys, lane, 6, 760, 0.85f, 34, 0.85f, 900);
            }
            if (clock >= HoldFrom && clock < HoldTo && bits.Next01() < dt * BandHoldFx.SpraysPerSecond) Burst(burst, keys, 3, BandHoldFx.SprayBits, 820, 0.55f, 32, 0.8f, 1000);
            if (before < HoldTo && clock >= HoldTo) Burst(burst, keys, 3, BandHoldFx.FinishBits, 1150, 0.7f, 40, 1.1f, 1000);
            if (clock >= LoopSeconds) clock = 0;
            bits.Step(dt);
            bits.Draw(new Vector2(r.center.x, r.y), r.height / RhythmRoad.DesignHeight, pictures);
        }

        private void Burst(RhythmBurst burst, int keys, int lane, int n, float speed, float spread, float size, float life, float gravity)
        {
            int second = burst == RhythmBurst.Flower ? StarBit : RhythmBurstLook.SecondFor(lane);
            bits.Spray(RhythmRoad.LaneOffset(keys, lane), RhythmRoad.JudgeY - 6, n, lane, second, Color.white, speed, spread, size, life, gravity);
        }
    }
}
